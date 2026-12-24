import { Alert, Button, radius, space, useLayout, useTheme } from '@cleancom/mobile-shared';
import { useRef, useState } from 'react';
import * as ImagePicker from 'expo-image-picker';
import { Image, KeyboardAvoidingView, Modal, Platform, Pressable, ScrollView, Text, View } from 'react-native';
import Ionicons from '@expo/vector-icons/Ionicons';
import { type Parada, type Ruta } from '../types/visita';
import { type FormaPago, money, parseAmount } from '../../../common/pagos';
import { Firma, type Signature } from './Firma';
import { FirmaPantallaCompleta } from './FirmaPantallaCompleta';
import { newLocalId, submit as submitAction } from '../../../offline/cola';
import { currentPosition } from '../../../common/ubicacion';
import { Choice, Input, Section, Stepper } from '../../../common/FormParts';

/**
 * Cerrar la visita (docs/pantallas/apps/chofer.md, step 5): done or not done, with what each kind needs. The API
 * checks the rules (photo, prendas, payment, motivo) and moves the pedido; the app only captures.
 */
export function CerrarVisita({
  parada: p,
  photoRequired,
  notReceived = false,
  formasPago,
  onClose,
  onDone,
}: {
  parada: Parada;
  photoRequired: boolean;
  /** An entrega whose pedido the chofer has not registered taking from a sucursal: it cannot be closed as done. */
  notReceived?: boolean;
  /** The active formas de pago, from the ruta (offline). */
  formasPago: FormaPago[];
  onClose: () => void;
  /** The API's answer, or null with queued = true when it waits for signal. */
  onDone: (ruta: Ruta | null, queued: boolean) => void;
}) {
  const { colors } = useTheme();
  // Phone: the signature opens on the whole screen; tablet: it stays in the form.
  const { isPhone } = useLayout();
  const [signing, setSigning] = useState(false);
  const [done, setDone] = useState(true);
  const [photos, setPhotos] = useState<string[]>([]);
  const [uploading, setUploading] = useState(false);
  const [garments, setGarments] = useState(p.garmentsApprox != null ? String(p.garmentsApprox) : '');
  // The prendas the invitado chose (recolección): starts as chosen; the chofer marks what they really received.
  const chosen = p.kind === 'Recoleccion' ? (p.prendas ?? []) : [];
  const [received, setReceived] = useState<Record<number, string>>(() =>
    Object.fromEntries(chosen.map((x) => [x.id, String(x.received ?? x.quantity)])),
  );
  const [notes, setNotes] = useState('');
  const [queuedPhotos, setQueuedPhotos] = useState(false);
  const [signature, setSignature] = useState<Signature | null>(null);
  // The payment, split by forma de pago: the formas chosen in order and the amount typed in each.
  const [paid, setPaid] = useState<{ formaPagoId: number; amount: string }[]>([]);
  const [reasonId, setReasonId] = useState<number | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  // The same ids on every retry of this closing.
  const ids = useRef({ close: newLocalId(), notDone: newLocalId(), signature: newLocalId() });

  const isEntrega = p.kind === 'Entrega' || p.kind === 'RecoleccionYEntrega';
  // The API says whether this visit charges: required (entrega of a pedido), optional or none (traspasos, insumos…).
  const paymentRequired = p.payment === 'Required';
  const total = p.chargeTotal ?? null;
  const paidSum = paid.reduce((sum, x) => sum + (parseAmount(x.amount) ?? 0), 0);
  const missingPayment = done && paymentRequired && !paid.some((x) => (parseAmount(x.amount) ?? 0) > 0);
  const asksGarments = p.kind === 'Recoleccion' || p.kind === 'RecoleccionYEntrega';
  const name = p.invitadoName ?? 'la parada';
  const existingPhotos = p.photos + photos.length;

  /** Choose or drop a forma de pago; a new one starts with what is left of the total. */
  function toggleForma(id: number) {
    if (paid.some((x) => x.formaPagoId === id)) {
      setPaid(paid.filter((x) => x.formaPagoId !== id));
      return;
    }
    const left = total != null ? Math.max(Math.round((total - paidSum) * 100) / 100, 0) : 0;
    setPaid([...paid, { formaPagoId: id, amount: left > 0 ? String(left) : '' }]);
  }

  /** A piece count changed: the prendas recogidas are at least the pieces checked (the API rejects fewer). */
  function setPieces(id: number, value: string) {
    const next = { ...received, [id]: value };
    setReceived(next);
    const pieces = chosen.filter((x) => x.unit === 'Pieza').reduce((sum, x) => sum + (Number(next[x.id]) || 0), 0);
    if ((Number(garments) || 0) < pieces) setGarments(String(pieces));
  }
  // The API sends the motivos of this kind of visit inside the ruta, so they are there without signal.
  const reasons = p.motivos ?? [];

  async function takePhoto() {
    setError(null);
    const permission = await ImagePicker.requestCameraPermissionsAsync();
    if (!permission.granted) {
      setError('Da permiso de cámara a CleanCom Chofer para tomar la foto de evidencia.');
      return;
    }
    // Compressed on the phone before uploading.
    const shot = await ImagePicker.launchCameraAsync({ mediaTypes: ['images'], quality: 0.5, exif: false });
    if (shot.canceled || !shot.assets[0]) return;
    const asset = shot.assets[0];
    setUploading(true);
    try {
      const position = await currentPosition();
      const result = await submitAction({
        kind: 'foto',
        paradaId: p.id,
        body: { localId: newLocalId(), at: new Date().toISOString(), lat: position?.lat ?? null, lng: position?.lng ?? null },
        fileUri: asset.uri,
      });
      if (result.queued) setQueuedPhotos(true);
      setPhotos((list) => [...list, asset.uri]);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setUploading(false);
    }
  }

  async function submit() {
    setBusy(true);
    setError(null);
    try {
      const position = await currentPosition();
      const lat = position?.lat ?? null;
      const lng = position?.lng ?? null;
      const at = new Date().toISOString();
      let result;
      if (done) {
        if (signature) {
          await submitAction({ kind: 'firma', paradaId: p.id, body: { paradaId: p.id, localId: ids.current.signature, ...signature, takenAt: at } });
          // Not sent twice if the closing below fails and the chofer tries again.
          ids.current.signature = newLocalId();
          setSignature(null);
        }
        result = await submitAction({
          kind: 'cerrar',
          paradaId: p.id,
          body: {
            localId: ids.current.close,
            garments: asksGarments && garments.trim() ? Number(garments) : null,
            prendas: chosen.length > 0 ? chosen.map((x) => ({ id: x.id, quantity: Number(received[x.id]) || 0 })) : null,
            notes: notes.trim() || null,
            payments: paid.map((x) => ({ formaPagoId: x.formaPagoId, amount: parseAmount(x.amount) ?? 0 })),
            lat,
            lng,
            at,
          },
        });
      } else {
        result = await submitAction({
          kind: 'no-realizada',
          paradaId: p.id,
          body: { localId: ids.current.notDone, reasonId, note: notes.trim() || null, lat, lng, at },
        });
      }
      onDone(result.queued ? null : result.ruta, result.queued);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <Modal visible animationType="slide" presentationStyle="pageSheet" onRequestClose={onClose}>
      <KeyboardAvoidingView behavior={Platform.OS === 'ios' ? 'padding' : undefined} style={{ flex: 1, backgroundColor: colors.bg }}>
        <View
          style={{
            flexDirection: 'row',
            alignItems: 'center',
            gap: space.sm,
            padding: space.lg,
            borderBottomWidth: 1,
            borderBottomColor: colors.border,
          }}
        >
          <View style={{ flex: 1 }}>
            <Text style={{ color: colors.text, fontSize: 20, fontWeight: '700' }}>Cerrar visita</Text>
            <Text style={{ color: colors.textMuted }}>
              {p.order}. {name}
            </Text>
          </View>
          <Pressable onPress={onClose} accessibilityRole="button" accessibilityLabel="Cancelar" hitSlop={8} style={{ padding: space.sm }}>
            <Ionicons name="close" size={26} color={colors.text} />
          </Pressable>
        </View>

        <ScrollView contentContainerStyle={{ padding: space.lg, gap: space.lg }} keyboardShouldPersistTaps="handled">
          <View style={{ flexDirection: 'row', gap: space.sm }}>
            <Choice selected={done} label="Se realizó" icon="checkmark-circle" onPress={() => setDone(true)} />
            <Choice selected={!done} label="No se realizó" icon="close-circle" tone="danger" onPress={() => setDone(false)} />
          </View>
          {done && notReceived && (
            <Alert tone="warning">Primero registra en Sucursal que recibiste este pedido; sin eso no se puede cerrar la entrega.</Alert>
          )}

          <Section title={`Foto de evidencia${photoRequired ? '' : ' (opcional)'}`}>
            <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: space.sm }}>
              {photos.map((uri) => (
                <Image key={uri} source={{ uri }} style={{ width: 84, height: 84, borderRadius: radius.sm }} />
              ))}
            </View>
            {p.photos > 0 && <Text style={{ color: colors.textMuted }}>{p.photos} foto(s) ya guardadas.</Text>}
            {queuedPhotos && <Text style={{ color: colors.warning }}>Sin señal: las fotos se envían solas al volver la señal.</Text>}
            <Button
              title={existingPhotos > 0 ? 'Tomar otra foto' : done ? 'Tomar foto' : 'Tomar foto (por ejemplo, de la puerta)'}
              variant="secondary"
              busy={uploading}
              icon={<Ionicons name="camera" size={20} color={colors.brand} />}
              onPress={() => void takePhoto()}
            />
          </Section>

          {done && chosen.length > 0 && (
            <Section title="Lo que eligió el invitado">
              <Text style={{ color: colors.textMuted }}>Marca lo que de verdad recibiste. Si no coincide, oficina lo confirma con el invitado.</Text>
              {chosen.map((x) => (
                <View key={x.id} style={{ gap: space.xs }}>
                  <Text style={{ color: colors.text, fontWeight: '600' }}>{x.text}</Text>
                  {x.unit === 'Pieza' ? (
                    <Stepper value={received[x.id] ?? '0'} onChange={(v) => setPieces(x.id, v)} />
                  ) : (
                    // Kilos are not weighed at the door: received or not.
                    <View style={{ flexDirection: 'row', gap: space.sm }}>
                      <Choice
                        small
                        selected={Number(received[x.id]) > 0}
                        label="Recibido"
                        onPress={() => setReceived({ ...received, [x.id]: String(x.quantity) })}
                      />
                      <Choice
                        small
                        tone="danger"
                        selected={Number(received[x.id]) === 0}
                        label="No se recibió"
                        onPress={() => setReceived({ ...received, [x.id]: '0' })}
                      />
                    </View>
                  )}
                </View>
              ))}
            </Section>
          )}

          {done && asksGarments && (
            <Section title={p.kind === 'Recoleccion' ? 'Prendas recogidas' : 'Prendas recogidas (opcional)'}>
              {chosen.length > 0 && (
                <Text style={{ color: colors.textMuted }}>El total, con las que no estaban en la lista.</Text>
              )}
              <Stepper value={garments} onChange={setGarments} />
            </Section>
          )}

          {done && isEntrega && (
            <>
              <Section title="Firma del invitado">
                {isPhone ? (
                  <>
                    <Text style={{ color: signature ? colors.success : colors.textMuted, fontWeight: signature ? '700' : '400' }}>
                      {signature ? 'Firmado.' : 'Sin firma.'}
                    </Text>
                    <Button
                      title={signature ? 'Volver a firmar' : 'Firmar'}
                      variant="secondary"
                      icon={<Ionicons name="create-outline" size={20} color={colors.brand} />}
                      onPress={() => setSigning(true)}
                    />
                  </>
                ) : (
                  <Firma onChange={setSignature} />
                )}
              </Section>
            </>
          )}

          {done && p.payment && p.payment !== 'None' && (
            <>
              <Section title={paymentRequired ? 'Pago' : p.kind === 'Recoleccion' ? 'Cobro anticipado (opcional)' : 'Pago (opcional)'}>
                {p.paidBefore != null && (
                  <Text style={{ color: colors.textMuted }}>Ya pagó {money(p.paidBefore)} en la recolección.</Text>
                )}
                {total != null ? (
                  <Text style={{ color: colors.text, fontSize: 18, fontWeight: '700' }}>{p.paidBefore != null ? 'Falta por cobrar' : 'Total a cobrar'}: {money(total)}</Text>
                ) : (
                  paymentRequired && <Text style={{ color: colors.textMuted }}>Este pedido no trae prendas de la lista de precios: anota lo que cobraste.</Text>
                )}
                <Text style={{ color: colors.textMuted }}>Elige con qué te pagó; si fue con varias formas, elige todas y reparte el monto.</Text>
                <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: space.sm }}>
                  {formasPago.map((m) => (
                    <Choice key={m.id} small selected={paid.some((x) => x.formaPagoId === m.id)} label={m.name} onPress={() => toggleForma(m.id)} />
                  ))}
                </View>
                {paid.map((x) => (
                  <View key={x.formaPagoId} style={{ gap: space.xs }}>
                    <Text style={{ color: colors.text, fontWeight: '600' }}>{formasPago.find((m) => m.id === x.formaPagoId)?.name}</Text>
                    <Input
                      value={x.amount}
                      onChangeText={(v) => setPaid(paid.map((y) => (y.formaPagoId === x.formaPagoId ? { ...y, amount: v } : y)))}
                      placeholder="Monto recibido"
                      keyboardType="decimal-pad"
                    />
                  </View>
                ))}
                {paid.length > 1 && <Text style={{ color: colors.textMuted }}>Recibido en total: {money(paidSum)}</Text>}
                {total != null && paid.length > 0 && Math.abs(paidSum - total) >= 0.005 && (
                  <Text style={{ color: colors.warning }}>No coincide con el total a cobrar; oficina lo revisará.</Text>
                )}
              </Section>
            </>
          )}

          {!done && reasons.length > 0 && (
            <Section title="Motivo">
              <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: space.sm }}>
                {reasons.map((r) => (
                  <Choice key={r.id} small selected={reasonId === r.id} label={r.text} onPress={() => setReasonId(reasonId === r.id ? null : r.id)} />
                ))}
              </View>
            </Section>
          )}

          <Section title={done ? 'Notas (opcional)' : reasons.length > 0 ? 'Detalle' : 'Motivo'}>
            <Input value={notes} onChangeText={setNotes} placeholder={done ? 'Ej. dos sacos con mancha' : 'Ej. no había nadie'} multiline />
          </Section>

          {!done && (
            <Text style={{ color: colors.textMuted }}>
              {p.kind === 'Entrega' || p.kind === 'Recoleccion'
                ? 'Se reprograma solo al siguiente día con cupo y oficina lo verá.'
                : 'Oficina verá que no se realizó.'}
            </Text>
          )}
          {missingPayment && <Text style={{ color: colors.textMuted }}>Registra el pago para cerrar la entrega.</Text>}
          {error && <Alert>{error}</Alert>}
          <Button
            title={done ? 'Cerrar visita' : 'Registrar no realizada'}
            busy={busy}
            disabled={uploading || (done && notReceived) || missingPayment}
            icon={<Ionicons name={done ? 'checkmark' : 'alert-circle'} size={20} color={colors.onBrand} />}
            onPress={() => void submit()}
          />
        </ScrollView>
      </KeyboardAvoidingView>
      {signing && (
        <FirmaPantallaCompleta
          name={name}
          onCancel={() => setSigning(false)}
          onDone={(s) => {
            setSignature(s);
            setSigning(false);
          }}
        />
      )}
    </Modal>
  );
}
