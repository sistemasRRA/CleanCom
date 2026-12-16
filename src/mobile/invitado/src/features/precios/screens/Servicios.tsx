import Ionicons from '@expo/vector-icons/Ionicons';
import { Alert, Body, Button, Card, Screen, space, Title, useTheme } from '@cleancom/mobile-shared';
import { router } from 'expo-router';
import { useState } from 'react';
import { Pressable, Text, View } from 'react-native';
import { useLoad } from '../../../common/hooks/useLoad';
import { PrendaRow } from '../components/PrendaRow';
import { addQuantity, itemsParam, price, useEstimate, type Quantities } from '../prendas';
import { preciosApi } from '../services/preciosApi';

/**
 * Nuestros servicios (docs/pantallas/apps/invitado.md): the office's price list by service. The invitado adds garments
 * with + and the API adds up the estimate (POST /precios/cotizar); "Pedir servicio" opens Pedir with those prendas.
 */
export function Servicios() {
  const { colors } = useTheme();
  const precios = useLoad(() => preciosApi.list(), [], { reloadOnFocus: true });
  const [quantities, setQuantities] = useState<Quantities>({});
  const [open, setOpen] = useState<number | null>(null);
  const { cotizacion, error } = useEstimate(quantities);
  const groups = precios.data?.groups ?? [];

  return (
    <Screen>
      <Title size="xxl">Nuestros servicios</Title>
      <Body muted>Conoce nuestros precios y suma tus prendas para saber cuánto cuesta. El precio final se confirma al recibir tu pedido.</Body>
      {precios.error && <Alert>{precios.error}</Alert>}
      {precios.data && groups.length === 0 && <Alert tone="info">Pronto verás aquí nuestros servicios.</Alert>}

      {groups.map((g) => {
        const expanded = open === g.lineaServicioId;
        const chosen = g.items.filter((p) => (quantities[p.id] ?? 0) > 0).length;
        const from = Math.min(...g.items.map((p) => p.amount));
        return (
          <Card key={g.lineaServicioId}>
            <Pressable
              accessibilityRole="button"
              accessibilityState={{ expanded }}
              onPress={() => setOpen(expanded ? null : g.lineaServicioId)}
              style={{ flexDirection: 'row', alignItems: 'center', gap: space.md, minHeight: 44 }}
            >
              {g.icon ? <Text style={{ fontSize: 26 }}>{g.icon}</Text> : null}
              <View style={{ flex: 1 }}>
                <Title size="lg">{g.name}</Title>
                <Body muted>{chosen > 0 ? `${chosen} en tu cuenta` : `Desde ${price(from)}`}</Body>
              </View>
              <Ionicons name={expanded ? 'chevron-up' : 'chevron-down'} size={20} color={colors.textMuted} />
            </Pressable>
            {expanded &&
              g.items.map((p) => (
                <PrendaRow key={p.id} precio={p} quantity={quantities[p.id] ?? 0} onAdd={(x, by) => setQuantities((q) => addQuantity(q, x, by))} />
              ))}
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
            <Title size="lg">Total estimado</Title>
            <Title size="lg">{price(cotizacion.total)}</Title>
          </View>
          {precios.data?.note ? <Body muted>{precios.data.note}</Body> : null}
          <Button title="Pedir servicio" onPress={() => router.push({ pathname: '/pedir', params: { prendas: itemsParam(quantities) } })} />
          <Button title="Empezar de nuevo" variant="ghost" onPress={() => setQuantities({})} />
        </Card>
      )}
    </Screen>
  );
}
