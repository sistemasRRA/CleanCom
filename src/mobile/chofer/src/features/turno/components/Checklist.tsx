import { Button, radius, type Schemas, space, useTheme } from '@cleancom/mobile-shared';
import { useRef, useState } from 'react';
import * as ImagePicker from 'expo-image-picker';
import { Image, Text, View } from 'react-native';
import Ionicons from '@expo/vector-icons/Ionicons';
import { newLocalId, submit } from '../../../offline/cola';
import { Choice, Input, Section } from '../../../common/FormParts';

type Item = Schemas['ChecklistItemDto'];
type Moment = Schemas['ShiftMoment'];

type Answer = { result: Schemas['ChecklistResult'] | null; comment: string; photoUri: string | null };

/**
 * The checklist of the start or the end of the shift (docs/03-reglas-de-negocio.md, Checklist del turno): each point
 * marked Bien or Con problemas (with what), with its photo from the camera (the selfie with the front one). The answers
 * go with "Iniciar turno" or "Cerrar turno"; the photos follow in the same queue, so without signal they wait.
 */
export function useChecklist(items: Item[], moment: Moment, onError: (message: string) => void) {
  const points = items.filter((i) => (moment === 'Inicio' ? i.atStart : i.atEnd));
  const [answers, setAnswers] = useState<Record<number, Answer>>({});
  // One local id per photo, kept across retries, so a resend is not saved twice.
  const photoIds = useRef<Record<number, string>>({});

  const answer = (id: number): Answer => answers[id] ?? { result: null, comment: '', photoUri: null };
  const update = (id: number, change: Partial<Answer>) => setAnswers((a) => ({ ...a, [id]: { ...answer(id), ...change } }));

  /** What is still missing, by point name; empty when it can be sent. */
  const missing = points
    .filter((i) => {
      const a = answer(i.id);
      return a.result == null || (a.result === 'ConProblemas' && !a.comment.trim()) || (i.requiresPhoto && !a.photoUri);
    })
    .map((i) => i.name);

  async function takePhoto(item: Item) {
    const permission = await ImagePicker.requestCameraPermissionsAsync();
    if (!permission.granted) {
      onError('Da permiso de cámara a CleanCom Chofer para tomar las fotos del checklist.');
      return;
    }
    // Only from the camera, never the gallery: the photo is of now. Compressed on the phone before uploading.
    const shot = await ImagePicker.launchCameraAsync({
      mediaTypes: ['images'],
      quality: 0.5,
      exif: false,
      cameraType: item.camera === 'Frontal' ? ImagePicker.CameraType.front : ImagePicker.CameraType.back,
    });
    if (!shot.canceled && shot.assets[0]) update(item.id, { photoUri: shot.assets[0].uri });
  }

  /** The answers for StartShiftRequest / EndShiftRequest. */
  function request(): Schemas['ChecklistAnswerRequest'][] {
    return points.map((i) => {
      const a = answer(i.id);
      return { itemId: i.id, result: a.result ?? 'Bien', comment: a.comment.trim() || null };
    });
  }

  /** After the shift action went out (or was queued): one queued upload per photo. */
  async function sendPhotos() {
    for (const i of points) {
      const uri = answer(i.id).photoUri;
      if (!uri) continue;
      photoIds.current[i.id] ??= newLocalId();
      try {
        await submit({
          kind: 'turno-checklist-foto',
          paradaId: 0,
          body: { localId: photoIds.current[i.id], at: new Date().toISOString(), moment, itemId: i.id },
          fileUri: uri,
        });
      } catch {
        // The shift is already saved; a rejected photo shows in the queue's errors and the office sees it missing.
      }
    }
  }

  return { points, answer, update, takePhoto, missing, request, sendPhotos };
}

export type ChecklistState = ReturnType<typeof useChecklist>;

export function ChecklistSection({ checklist, title }: { checklist: ChecklistState; title: string }) {
  const { colors } = useTheme();
  const done = checklist.points.length - checklist.missing.length;
  return (
    <Section title={`${title} (${done} de ${checklist.points.length})`}>
      {checklist.points.map((item) => (
        <Point key={item.id} item={item} checklist={checklist} />
      ))}
      {checklist.points.length === 0 && <Text style={{ color: colors.textMuted }}>Oficina no ha definido puntos para este momento.</Text>}
    </Section>
  );
}

function Point({ item, checklist }: { item: Item; checklist: ChecklistState }) {
  const { colors } = useTheme();
  const a = checklist.answer(item.id);
  const complete = a.result != null && (a.result === 'Bien' || a.comment.trim()) && (!item.requiresPhoto || a.photoUri);
  return (
    <View
      style={{
        gap: space.sm,
        padding: space.md,
        borderRadius: radius.md,
        borderWidth: 1,
        borderColor: complete ? colors.success : colors.border,
        backgroundColor: colors.surface,
      }}
    >
      <View style={{ flexDirection: 'row', alignItems: 'center', gap: space.sm }}>
        <Ionicons name={complete ? 'checkmark-circle' : 'ellipse-outline'} size={22} color={complete ? colors.success : colors.textMuted} />
        <View style={{ flex: 1 }}>
          <Text style={{ color: colors.text, fontWeight: '700' }}>{item.name}</Text>
          {item.hint && <Text style={{ color: colors.textMuted, fontSize: 13 }}>{item.hint}</Text>}
        </View>
      </View>
      <View style={{ flexDirection: 'row', gap: space.sm }}>
        <Choice selected={a.result === 'Bien'} label="Bien" icon="checkmark" onPress={() => checklist.update(item.id, { result: 'Bien' })} />
        <Choice
          selected={a.result === 'ConProblemas'}
          label="Con problemas"
          icon="warning"
          tone="danger"
          onPress={() => checklist.update(item.id, { result: 'ConProblemas' })}
        />
      </View>
      <Input
        value={a.comment}
        onChangeText={(t) => checklist.update(item.id, { comment: t })}
        placeholder={a.result === 'ConProblemas' ? '¿Qué problema tiene? (obligatorio)' : 'Comentario (opcional)'}
        multiline
        maxLength={500}
      />
      {item.requiresPhoto && (
        <View style={{ flexDirection: 'row', alignItems: 'center', gap: space.sm }}>
          {a.photoUri && <Image source={{ uri: a.photoUri }} style={{ width: 96, height: 72, borderRadius: radius.sm }} />}
          <View style={{ flex: 1 }}>
            <Button
              title={a.photoUri ? 'Tomar otra' : item.camera === 'Frontal' ? 'Tomar selfie' : 'Tomar foto'}
              variant="secondary"
              icon={<Ionicons name={item.camera === 'Frontal' ? 'person-circle' : 'camera'} size={20} color={colors.brand} />}
              onPress={() => void checklist.takePhoto(item)}
            />
          </View>
        </View>
      )}
    </View>
  );
}
