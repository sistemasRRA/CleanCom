import { Alert, Body, Button, Card, space, Title, useLayout, useTheme } from '@cleancom/mobile-shared';
import { useState } from 'react';
import { Alert as RNAlert, View } from 'react-native';
import Ionicons from '@expo/vector-icons/Ionicons';
import { km, METHODS, money } from '../../../common/pagos';
import { type Ruta, time } from '../types/turno';
import { CerrarTurno } from './CerrarTurno';
import { IniciarTurno } from './IniciarTurno';
import { ReportarFalla } from './ReportarFalla';
import { newLocalId, submit } from '../../../offline/cola';

type Open = 'iniciar' | 'cerrar' | 'falla' | null;

/**
 * Inicio and fin de turno of today's ruta, and "Reportar falla" while there is a unidad. The answers of the API reach
 * the day's list through the offline queue, so this card only opens the forms and says how it went.
 */
export function ShiftCard({ ruta }: { ruta: Ruta | null }) {
  const { colors } = useTheme();
  const { isTablet } = useLayout();
  const [open, setOpen] = useState<Open>(null);
  const [lunchBusy, setLunchBusy] = useState(false);
  const shift = ruta?.shift;
  if (!ruta?.isToday || !ruta.ruta || !shift) return null;

  /** "Salir a comer" / "Regresé de comer": through the queue, so it works without signal. */
  async function lunch(kind: 'comida-iniciar' | 'comida-terminar') {
    setLunchBusy(true);
    try {
      const result = await submit({ kind, paradaId: 0, body: { localId: newLocalId(), at: new Date().toISOString() } });
      if (!result.queued && result.ruta?.message) RNAlert.alert(kind === 'comida-iniciar' ? 'Comida' : 'De regreso', result.ruta.message);
    } catch (e) {
      RNAlert.alert('No se guardó', (e as Error).message);
    } finally {
      setLunchBusy(false);
    }
  }

  const done = (title: string) => (next: Ruta | null, queued: boolean) => {
    setOpen(null);
    RNAlert.alert(title, queued ? 'Sin señal: quedó guardado en el teléfono y se envía solo al volver la señal.' : (next?.message ?? title));
  };

  /** What was collected today is left at a sucursal before closing (the API checks it too). */
  function closeShift() {
    const pending = ruta?.sucursal?.entregar.filter((p) => p.mustLeave) ?? [];
    if (pending.length > 0) {
      RNAlert.alert(
        'Antes de cerrar tu turno',
        `Registra en Sucursal que dejaste lo que recolectaste: ${pending.map((p) => `pedido ${p.pedidoId} (${p.invitadoName})`).join(', ')}.`,
      );
      return;
    }
    setOpen('cerrar');
  }

  const unidad = shift.unidad;
  const falla = unidad && !shift.endedAt && (
    <Button
      title="Reportar falla"
      variant="secondary"
      icon={<Ionicons name="construct" size={18} color={colors.brand} />}
      onPress={() => setOpen('falla')}
    />
  );

  let title: string;
  let detail: string;
  let action: React.ReactNode = null;
  if (!shift.startedAt) {
    title = 'Inicio de turno';
    detail = unidad
      ? `Unidad ${unidad.plate} · ${unidad.name}. Antes de salir a tus paradas haz el checklist de la unidad con sus fotos y anota el kilometraje.`
      : 'Oficina no te ha asignado unidad hoy. Pide a Logística que te la asigne en Rutas para iniciar tu turno.';
    action = (
      <Button
        title="Iniciar turno"
        disabled={!unidad}
        icon={<Ionicons name="play" size={18} color={colors.onBrand} />}
        onPress={() => setOpen('iniciar')}
      />
    );
  } else if (!shift.endedAt) {
    const eating = !!shift.lunchStartedAt && !shift.lunchEndedAt;
    title = eating ? 'En comida' : 'Turno en curso';
    detail = eating
      ? `Comiendo desde las ${time(shift.lunchStartedAt!)}. Al regresar, tus horas estimadas se calculan de nuevo.`
      : `Desde las ${time(shift.startedAt)}${unidad ? ` · ${unidad.plate}` : ''} · ${km(shift.startKm ?? 0)} al salir.` +
        (shift.lunchStartedAt && shift.lunchEndedAt ? ` Comida de ${time(shift.lunchStartedAt)} a ${time(shift.lunchEndedAt)}.` : '');
    // Lunch is between visits: not with a parada en camino or en sitio (the API checks it too).
    const visitInProgress = ruta.paradas.some((p) => p.state === 'EnCamino' || p.state === 'EnSitio');
    action = (
      <>
        {eating ? (
          <Button
            title="Regresé de comer"
            busy={lunchBusy}
            icon={<Ionicons name="arrow-undo" size={18} color={colors.onBrand} />}
            onPress={() => void lunch('comida-terminar')}
          />
        ) : (
          !shift.lunchStartedAt && (
            <Button
              title="Salir a comer"
              variant="secondary"
              busy={lunchBusy}
              disabled={visitInProgress}
              icon={<Ionicons name="restaurant" size={18} color={colors.brand} />}
              onPress={() => void lunch('comida-iniciar')}
            />
          )
        )}
        <Button title="Cerrar turno" variant="danger" icon={<Ionicons name="stop-circle" size={18} color="#fff" />} onPress={closeShift} />
      </>
    );
  } else {
    const declared = shift.declared.filter((d) => d.amount > 0);
    title = 'Turno cerrado';
    detail =
      `De ${time(shift.startedAt)} a ${time(shift.endedAt)} · ${km((shift.endKm ?? 0) - (shift.startKm ?? 0))} recorridos. ` +
      (declared.length > 0
        ? `Declaraste ${declared.map((d) => `${money(d.amount)} en ${METHODS.find((m) => m.key === d.method)?.label.toLowerCase()}`).join(', ')}.`
        : 'Declaraste $0 en cobros.');
  }

  return (
    <Card>
      <View style={{ flexDirection: isTablet ? 'row' : 'column', alignItems: isTablet ? 'center' : 'stretch', gap: space.md }}>
        <View style={{ flex: isTablet ? 1 : undefined, gap: space.xs }}>
          <Title size="lg">{title}</Title>
          <Body muted>{detail}</Body>
        </View>
        <View style={{ flexDirection: isTablet ? 'row' : 'column', gap: space.sm }}>
          {falla}
          {action}
        </View>
      </View>
      {unidad && unidad.issues.length > 0 && !shift.endedAt && <Alert tone="warning">{unidad.issues.join(' ')}</Alert>}

      {open === 'iniciar' && unidad && <IniciarTurno unidad={unidad} items={shift.checklistItems} onClose={() => setOpen(null)} onDone={done('Turno iniciado')} />}
      {open === 'cerrar' && <CerrarTurno shift={shift} onClose={() => setOpen(null)} onDone={done('Turno cerrado')} />}
      {open === 'falla' && unidad && <ReportarFalla unidad={unidad} onClose={() => setOpen(null)} onDone={done('Falla reportada')} />}
    </Card>
  );
}
