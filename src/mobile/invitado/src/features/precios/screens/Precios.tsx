import Ionicons from '@expo/vector-icons/Ionicons';
import { Alert, Body, Button, Card, type Schemas, Screen, radius, space, Title, useTheme } from '@cleancom/mobile-shared';
import { router } from 'expo-router';
import { useEffect, useState } from 'react';
import { Pressable, Text, View } from 'react-native';
import { useLoad } from '../../../common/hooks/useLoad';
import { preciosApi } from '../services/preciosApi';

type Precio = Schemas['PrecioDto'];
type Cotizacion = Schemas['CotizacionDto'];

const UNIT: Record<Schemas['PrecioUnit'], string> = { Pieza: 'pieza', Kg: 'kg' };
const step = (p: Precio) => (p.unit === 'Kg' ? 0.5 : 1);
const price = (n: number) =>
  n.toLocaleString('es-MX', { style: 'currency', currency: 'MXN', minimumFractionDigits: Number.isInteger(n) ? 0 : 2, maximumFractionDigits: 2 });

/**
 * Precios (docs/pantallas/apps/invitado.md): the office's price list by group. The invitado adds garments with + and the
 * API adds up the total (POST /precios/cotizar); "Pedir servicio" opens Pedir with those líneas and prendas.
 */
export function Precios() {
  const { colors } = useTheme();
  const precios = useLoad(() => preciosApi.list(), [], { reloadOnFocus: true });
  const [quantities, setQuantities] = useState<Record<number, number>>({});
  const [open, setOpen] = useState<number | null>(null);
  const [quoted, setCotizacion] = useState<Cotizacion | null>(null);
  const [error, setError] = useState<string | null>(null);

  const items = Object.entries(quantities)
    .filter(([, q]) => q > 0)
    .map(([id, quantity]) => ({ precioId: Number(id), quantity }));
  const itemsKey = JSON.stringify(items);
  // With nothing added there is no cotización, even if the last answer is still kept.
  const cotizacion = items.length > 0 ? quoted : null;

  // The API adds up every change (same rules as the office's cotizador).
  useEffect(() => {
    const list = JSON.parse(itemsKey) as { precioId: number; quantity: number }[];
    if (list.length === 0) return;
    let cancelled = false;
    preciosApi
      .quote({ items: list, promocionId: null, discountPercent: null, discountAmount: null })
      .then((c) => {
        if (cancelled) return;
        setCotizacion(c);
        setError(null);
      })
      .catch((e: Error) => !cancelled && setError(e.message));
    return () => {
      cancelled = true;
    };
  }, [itemsKey]);

  function add(p: Precio, by: number) {
    setQuantities((q) => ({ ...q, [p.id]: Math.max(0, Math.round(((q[p.id] ?? 0) + by) * 100) / 100) }));
  }

  function pedir() {
    if (!cotizacion) return;
    router.push({
      pathname: '/pedir',
      params: { lineas: cotizacion.lineaServicioIds.join(','), prendas: cotizacion.garments > 0 ? String(Math.round(cotizacion.garments)) : '' },
    });
  }

  const groups = precios.data?.groups ?? [];

  return (
    <Screen>
      <Title size="xxl">Precios</Title>
      <Body muted>Suma tus prendas para saber cuánto cuesta. El precio final se confirma al recibir tu pedido.</Body>
      {precios.error && <Alert>{precios.error}</Alert>}
      {precios.data && groups.length === 0 && <Alert tone="info">Pronto verás aquí nuestros precios.</Alert>}

      {groups.map((g) => {
        const expanded = open === g.lineaServicioId;
        const chosen = g.items.filter((p) => (quantities[p.id] ?? 0) > 0).length;
        return (
          <Card key={g.lineaServicioId}>
            <Pressable
              accessibilityRole="button"
              accessibilityState={{ expanded }}
              onPress={() => setOpen(expanded ? null : g.lineaServicioId)}
              style={{ flexDirection: 'row', alignItems: 'center', gap: space.md, minHeight: 44 }}
            >
              {g.icon ? <Text style={{ fontSize: 22 }}>{g.icon}</Text> : null}
              <View style={{ flex: 1 }}>
                <Title size="lg">{g.name}</Title>
                <Body muted>{chosen > 0 ? `${chosen} en tu cuenta` : `${g.items.length} precios`}</Body>
              </View>
              <Ionicons name={expanded ? 'chevron-up' : 'chevron-down'} size={20} color={colors.textMuted} />
            </Pressable>
            {expanded &&
              g.items.map((p) => {
                const q = quantities[p.id] ?? 0;
                return (
                  <View
                    key={p.id}
                    style={{
                      flexDirection: 'row',
                      alignItems: 'center',
                      gap: space.sm,
                      paddingVertical: space.sm,
                      borderTopWidth: 1,
                      borderColor: colors.border,
                    }}
                  >
                    <View style={{ flex: 1 }}>
                      <Body>{p.name}</Body>
                      <Body muted>{`${price(p.amount)} / ${UNIT[p.unit]}`}</Body>
                    </View>
                    <Stepper
                      label={p.name}
                      value={p.unit === 'Kg' ? `${q} kg` : String(q)}
                      canRemove={q > 0}
                      onRemove={() => add(p, -step(p))}
                      onAdd={() => add(p, step(p))}
                    />
                  </View>
                );
              })}
          </Card>
        );
      })}

      {error && <Alert>{error}</Alert>}
      {cotizacion && (
        <Card>
          {cotizacion.lines.map((l) => (
            <View key={l.precioId} style={{ flexDirection: 'row', justifyContent: 'space-between', gap: space.md }}>
              <Body>{l.unit === 'Kg' ? `${l.quantity} kg de ${l.name}` : `${l.quantity} × ${l.name}`}</Body>
              <Body>{price(l.total)}</Body>
            </View>
          ))}
          <View
            style={{ flexDirection: 'row', justifyContent: 'space-between', borderTopWidth: 1, borderColor: colors.border, paddingTop: space.sm }}
          >
            <Title size="lg">Total</Title>
            <Title size="lg">{price(cotizacion.total)}</Title>
          </View>
          {precios.data?.note ? <Body muted>{precios.data.note}</Body> : null}
          <Button title="Pedir servicio" onPress={pedir} />
          <Button title="Empezar de nuevo" variant="ghost" onPress={() => setQuantities({})} />
        </Card>
      )}
    </Screen>
  );
}

function Stepper({
  label,
  value,
  canRemove,
  onRemove,
  onAdd,
}: {
  label: string;
  value: string;
  canRemove: boolean;
  onRemove: () => void;
  onAdd: () => void;
}) {
  const { colors } = useTheme();
  const round = (name: 'remove' | 'add', onPress: () => void, disabled: boolean, a11y: string) => (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={a11y}
      disabled={disabled}
      onPress={onPress}
      hitSlop={6}
      style={{
        width: 36,
        height: 36,
        borderRadius: radius.pill,
        borderWidth: 1.5,
        borderColor: disabled ? colors.border : colors.brand,
        alignItems: 'center',
        justifyContent: 'center',
      }}
    >
      <Ionicons name={name} size={20} color={disabled ? colors.textMuted : colors.brand} />
    </Pressable>
  );
  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', gap: space.sm }}>
      {round('remove', onRemove, !canRemove, `Quitar ${label}`)}
      <Text style={{ minWidth: 40, textAlign: 'center', color: colors.text, fontVariant: ['tabular-nums'] }}>{value}</Text>
      {round('add', onAdd, false, `Agregar ${label}`)}
    </View>
  );
}
