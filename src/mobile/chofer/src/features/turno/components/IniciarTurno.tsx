import { Alert, ApiError, Button, type Schemas, useTheme } from '@cleancom/mobile-shared';
import { useRef, useState } from 'react';
import { Alert as RNAlert, Text } from 'react-native';
import Ionicons from '@expo/vector-icons/Ionicons';
import { newLocalId, submit } from '../../../offline/cola';
import { Input, Section } from '../../../common/FormParts';
import { km } from '../../../common/pagos';
import { parseKm, type Ruta, type Unidad } from '../types/turno';
import { Sheet } from './Sheet';
import { ChecklistSection, useChecklist } from './Checklist';

/**
 * Inicio de turno (docs/pantallas/apps/chofer.md, step 1): the checklist of the unidad with its photos (no shift
 * without it, docs/03-reglas-de-negocio.md, Checklist del turno) and the odometer reading of the unidad the office
 * assigned. The API checks the km against the unidad and asks to confirm a reading that looks like a typo.
 */
export function IniciarTurno({
  unidad,
  items,
  onClose,
  onDone,
}: {
  unidad: Unidad;
  items: Schemas['ChecklistItemDto'][];
  onClose: () => void;
  onDone: (ruta: Ruta | null, queued: boolean) => void;
}) {
  const { colors } = useTheme();
  const [kmText, setKmText] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  // The same id on every retry, so a resend after losing signal is not saved twice.
  const localId = useRef(newLocalId());
  const reading = parseKm(kmText);
  const checklist = useChecklist(items, 'Inicio', setError);

  async function send(confirm = false) {
    if (checklist.missing.length > 0) {
      setError(`Completa el checklist: falta ${checklist.missing.join(', ')}.`);
      return;
    }
    if (reading == null) {
      setError('Anota el kilometraje del tablero.');
      return;
    }
    setBusy(true);
    setError(null);
    try {
      const result = await submit({
        kind: 'turno-iniciar',
        paradaId: 0,
        body: { km: reading, confirm, localId: localId.current, at: new Date().toISOString(), checklist: checklist.request() },
      });
      await checklist.sendPhotos();
      onDone(result.queued ? null : result.ruta, result.queued);
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) {
        RNAlert.alert('Revisa el kilometraje', e.message, [
          { text: 'Corregir', style: 'cancel' },
          { text: 'Sí, es correcto', onPress: () => void send(true) },
        ]);
      } else {
        setError((e as Error).message);
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <Sheet title="Iniciar turno" subtitle={`Unidad ${unidad.plate} · ${unidad.name}`} onClose={onClose}>
      {unidad.issues.length > 0 && <Alert tone="warning">{unidad.issues.join(' ')}</Alert>}
      <ChecklistSection checklist={checklist} title="Checklist de inicio" />
      <Section title="Kilometraje inicial">
        <Input
          value={kmText}
          onChangeText={setKmText}
          placeholder={unidad.km > 0 ? `Último registro: ${km(unidad.km)}` : 'Kilometraje del tablero'}
          keyboardType="number-pad"
          maxLength={10}
        />
        {unidad.km > 0 && <Text style={{ color: colors.textMuted }}>No puede ser menor que {km(unidad.km)}.</Text>}
      </Section>

      {checklist.missing.length > 0 && (
        <Text style={{ color: colors.textMuted }}>
          {checklist.missing.length === 1 ? 'Falta 1 punto del checklist.' : `Faltan ${checklist.missing.length} puntos del checklist.`} Sin
          checklist no se puede iniciar el turno.
        </Text>
      )}
      {error && <Alert>{error}</Alert>}
      <Button
        title="Iniciar turno"
        busy={busy}
        disabled={reading == null || checklist.missing.length > 0}
        icon={<Ionicons name="play" size={20} color={colors.onBrand} />}
        onPress={() => void send()}
      />
    </Sheet>
  );
}
