import { Alert, Body, Button, Card, radius, type Schemas, space, Title, useLayout, useTheme } from '@cleancom/mobile-shared';
import { useRef, useState } from 'react';
import * as ImagePicker from 'expo-image-picker';
import { Image, Alert as RNAlert, Text, View } from 'react-native';
import Ionicons from '@expo/vector-icons/Ionicons';
import { newLocalId, submit } from '../../../offline/cola';
import { currentPosition } from '../../../common/ubicacion';
import { Choice, Input, Section } from '../../../common/FormParts';
import { type Ruta } from '../types/turno';
import { Segmented } from './Segmented';
import { Sheet } from './Sheet';

type Kind = Schemas['HandoffKind'];
type Pedido = Schemas['ChoferHandoffPedidoDto'];
type SucursalDay = Schemas['ChoferSucursalDto'];

const VERB: Record<Kind, { tab: string; action: string; empty: string; photo: string }> = {
  EntregaEnSucursal: {
    tab: 'Entregar',
    action: 'Entregar en',
    empty: 'No traes pedidos por entregar en sucursal.',
    photo: 'Toma la foto de cómo entregas el pedido.',
  },
  RecibeDeSucursal: {
    tab: 'Recibir',
    action: 'Recibir de',
    empty: 'No hay pedidos por recibir para las entregas de hoy.',
    photo: 'Toma la foto de cómo recibes el pedido.',
  },
};

/**
 * Entregas en sucursal (docs/03-reglas-de-negocio.md#entregas-en-sucursal): while the shift is open, what the chofer
 * has to leave at a sucursal and to take from one, pedido by pedido with photos. Through the offline queue.
 */
export function SucursalCard({ ruta }: { ruta: Ruta | null }) {
  const { colors } = useTheme();
  const { isTablet } = useLayout();
  const [open, setOpen] = useState(false);
  const shift = ruta?.shift;
  const day = ruta?.sucursal;
  if (!ruta?.isToday || !day || !shift?.startedAt || shift.endedAt) return null;

  const parts = [
    `${day.entregar.length} por entregar`,
    `${day.recibir.length} por recibir`,
    day.hechas.length > 0 && `${day.hechas.length} registrado${day.hechas.length === 1 ? '' : 's'} hoy`,
  ].filter(Boolean);
  return (
    <Card>
      <View style={{ flexDirection: isTablet ? 'row' : 'column', alignItems: isTablet ? 'center' : 'stretch', gap: space.md }}>
        <View style={{ flex: isTablet ? 1 : undefined, gap: space.xs }}>
          <Title size="lg">Sucursal</Title>
          <Body muted>{`${parts.join(' · ')}. Deja en sucursal lo que recolectaste y recoge lo que vas a entregar, con foto de cada pedido.`}</Body>
        </View>
        <Button
          title="Entregar o recibir"
          variant="secondary"
          icon={<Ionicons name="storefront" size={18} color={colors.brand} />}
          onPress={() => setOpen(true)}
        />
      </View>
      {open && <SucursalSheet day={day} onClose={() => setOpen(false)} />}
    </Card>
  );
}

function SucursalSheet({ day, onClose }: { day: SucursalDay; onClose: () => void }) {
  const { colors } = useTheme();
  const [kind, setKind] = useState<Kind>(day.entregar.length === 0 && day.recibir.length > 0 ? 'RecibeDeSucursal' : 'EntregaEnSucursal');
  const [lugarId, setLugarId] = useState<number | null>(day.lugares[0]?.id ?? null);
  const lugar = day.lugares.find((l) => l.id === lugarId);
  const list = kind === 'EntregaEnSucursal' ? day.entregar : day.recibir;
  const done = day.hechas.filter((h) => h.kind === kind);

  return (
    <Sheet title="Sucursal" subtitle="Pedido por pedido, con foto de cómo lo entregas o lo recibes" onClose={onClose}>
      <Segmented
        options={[
          { key: 'EntregaEnSucursal', label: `${VERB.EntregaEnSucursal.tab} (${day.entregar.length})`, icon: 'arrow-down-circle' },
          { key: 'RecibeDeSucursal', label: `${VERB.RecibeDeSucursal.tab} (${day.recibir.length})`, icon: 'arrow-up-circle' },
        ]}
        value={kind}
        onChange={setKind}
      />
      <Section title="Sucursal">
        <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: space.sm }}>
          {day.lugares.map((l) => (
            <Choice key={l.id} small selected={l.id === lugarId} label={l.name} onPress={() => setLugarId(l.id)} />
          ))}
        </View>
        {day.lugares.length === 0 && <Alert tone="warning">Oficina no ha dado de alta sucursales en Operación.</Alert>}
      </Section>
      <Section title={kind === 'EntregaEnSucursal' ? 'Pedidos que traes' : 'Pedidos para tus entregas de hoy'}>
        {list.map((p) => (
          <PedidoRow key={`${kind}-${p.pedidoId}`} pedido={p} kind={kind} lugar={lugar ?? null} photoRequired={day.photoRequired} />
        ))}
        {list.length === 0 && <Text style={{ color: colors.textMuted }}>{VERB[kind].empty}</Text>}
      </Section>
      {done.length > 0 && (
        <Section title="Registrados hoy">
          {done.map((h) => (
            <Text key={`${h.kind}-${h.pedidoId}`} style={{ color: colors.text }}>
              {`Pedido ${h.pedidoId} · ${h.invitadoName} · ${h.lugarName} · ${h.photos} foto${h.photos === 1 ? '' : 's'}`}
            </Text>
          ))}
        </Section>
      )}
    </Sheet>
  );
}

function PedidoRow({ pedido, kind, lugar, photoRequired }: { pedido: Pedido; kind: Kind; lugar: Schemas['ChoferLugarDto'] | null; photoRequired: boolean }) {
  const { colors } = useTheme();
  const [photos, setPhotos] = useState<string[]>([]);
  const [notes, setNotes] = useState('');
  const [busy, setBusy] = useState(false);
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  // Kept across retries, so a resend is not saved twice.
  const handoffId = useRef(newLocalId());
  const missingPhoto = photoRequired && pedido.photos === 0;

  async function takePhoto() {
    setError(null);
    const permission = await ImagePicker.requestCameraPermissionsAsync();
    if (!permission.granted) {
      setError('Da permiso de cámara a CleanCom Chofer para tomar la foto.');
      return;
    }
    // Only from the camera, never the gallery: the photo is of now. Compressed on the phone before uploading.
    const shot = await ImagePicker.launchCameraAsync({ mediaTypes: ['images'], quality: 0.5, exif: false });
    if (shot.canceled || !shot.assets[0]) return;
    const uri = shot.assets[0].uri;
    setUploading(true);
    try {
      const position = await currentPosition();
      await submit({
        kind: 'sucursal-foto',
        paradaId: 0,
        body: { localId: newLocalId(), at: new Date().toISOString(), pedidoId: pedido.pedidoId, kind, lat: position?.lat ?? null, lng: position?.lng ?? null },
        fileUri: uri,
      });
      setPhotos((list) => [...list, uri]);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setUploading(false);
    }
  }

  async function handOff() {
    if (!lugar) return;
    setBusy(true);
    setError(null);
    try {
      const position = await currentPosition();
      const result = await submit({
        kind: 'sucursal',
        paradaId: 0,
        body: {
          pedidoId: pedido.pedidoId,
          kind,
          lugarId: lugar.id,
          notes: notes.trim() || null,
          localId: handoffId.current,
          at: new Date().toISOString(),
          lat: position?.lat ?? null,
          lng: position?.lng ?? null,
        },
      });
      RNAlert.alert(
        'Sucursal',
        result.queued
          ? 'Sin señal: quedó guardado en el teléfono y se envía solo al volver la señal.'
          : (result.ruta?.message ?? `Pedido ${pedido.pedidoId} registrado.`),
      );
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }

  const facts = [
    pedido.garmentsApprox != null && `${pedido.garmentsApprox} prendas`,
    pedido.lineasServicio.length > 0 && pedido.lineasServicio.join(', '),
    pedido.detail,
  ].filter(Boolean);
  return (
    <View style={{ gap: space.sm, padding: space.md, borderRadius: radius.md, borderWidth: 1, borderColor: colors.border, backgroundColor: colors.surface }}>
      <View style={{ gap: 2 }}>
        <Text style={{ color: colors.text, fontWeight: '700' }}>{`Pedido ${pedido.pedidoId} · ${pedido.invitadoName}`}</Text>
        {pedido.address && <Text style={{ color: colors.textMuted, fontSize: 13 }}>{pedido.address}</Text>}
        {facts.length > 0 && <Text style={{ color: colors.textMuted, fontSize: 13 }}>{facts.join(' · ')}</Text>}
      </View>
      <View style={{ flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: space.sm }}>
        {photos.map((uri) => (
          <Image key={uri} source={{ uri }} style={{ width: 72, height: 54, borderRadius: radius.sm }} />
        ))}
        <Text style={{ color: missingPhoto ? colors.danger : colors.textMuted, fontSize: 13 }}>
          {pedido.photos === 0 ? (photoRequired ? VERB[kind].photo : 'Sin foto') : `${pedido.photos} foto${pedido.photos === 1 ? '' : 's'}`}
        </Text>
      </View>
      <Input value={notes} onChangeText={setNotes} placeholder="Notas (opcional): bolsa abierta, falta una prenda…" maxLength={500} />
      {error && <Alert tone="danger">{error}</Alert>}
      <View style={{ flexDirection: 'row', gap: space.sm }}>
        <View style={{ flex: 1 }}>
          <Button
            title={pedido.photos > 0 ? 'Otra foto' : 'Tomar foto'}
            variant="secondary"
            busy={uploading}
            icon={<Ionicons name="camera" size={18} color={colors.brand} />}
            onPress={() => void takePhoto()}
          />
        </View>
        <View style={{ flex: 1 }}>
          <Button
            title={lugar ? `${VERB[kind].action} ${lugar.name}` : 'Elige la sucursal'}
            busy={busy}
            disabled={!lugar || missingPhoto || uploading}
            icon={<Ionicons name="checkmark" size={18} color={colors.onBrand} />}
            onPress={() => void handOff()}
          />
        </View>
      </View>
    </View>
  );
}
