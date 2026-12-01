import { Button, radius, type Schemas, useTheme } from '@cleancom/mobile-shared';
import { useRef, useState } from 'react';
import * as ImagePicker from 'expo-image-picker';
import { Image } from 'react-native';
import Ionicons from '@expo/vector-icons/Ionicons';
import { newLocalId, submit } from '../../../offline/cola';
import { Section } from '../../../common/FormParts';

/**
 * The optional photo of the dashboard when starting or ending the shift. Taken here; sent after the shift action, in
 * the same queue (without signal it waits), so the API files it with the reading. Office sees it in Unidades.
 */
export function useFotoTablero(moment: Schemas['ShiftMoment'], onError: (message: string) => void) {
  const [uri, setUri] = useState<string | null>(null);
  const localId = useRef(newLocalId());

  async function take() {
    const permission = await ImagePicker.requestCameraPermissionsAsync();
    if (!permission.granted) {
      onError('Da permiso de cámara a CleanCom Chofer para tomar la foto.');
      return;
    }
    // Compressed on the phone before uploading.
    const shot = await ImagePicker.launchCameraAsync({ mediaTypes: ['images'], quality: 0.5, exif: false });
    if (!shot.canceled && shot.assets[0]) setUri(shot.assets[0].uri);
  }

  /** After the shift action went out (or was queued). A photo the API rejects shows in the queue's errors. */
  async function send() {
    if (!uri) return;
    try {
      await submit({ kind: 'turno-foto', paradaId: 0, body: { localId: localId.current, at: new Date().toISOString(), moment }, fileUri: uri });
    } catch {
      // The shift is already saved; the photo is optional.
    }
  }

  return { uri, take, send };
}

export function FotoTableroSection({ uri, onTake }: { uri: string | null; onTake: () => void }) {
  const { colors } = useTheme();
  return (
    <Section title="Foto del tablero (opcional)">
      {uri && <Image source={{ uri }} style={{ width: 160, height: 120, borderRadius: radius.sm }} />}
      <Button
        title={uri ? 'Tomar otra foto' : 'Tomar foto del tablero'}
        variant="secondary"
        icon={<Ionicons name="camera" size={20} color={colors.brand} />}
        onPress={onTake}
      />
    </Section>
  );
}
