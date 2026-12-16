import Ionicons from '@expo/vector-icons/Ionicons';
import { Body, radius, space, useTheme } from '@cleancom/mobile-shared';
import { Pressable, Text, View } from 'react-native';
import { price, stepOf, UNIT, type Precio } from '../prendas';

/** A price of the list with − and + (Nuestros servicios and Pedir servicio). */
export function PrendaRow({ precio: p, quantity: q, onAdd }: { precio: Precio; quantity: number; onAdd: (p: Precio, by: number) => void }) {
  const { colors } = useTheme();
  const round = (name: 'remove' | 'add', by: number, disabled: boolean, label: string) => (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={label}
      disabled={disabled}
      onPress={() => onAdd(p, by)}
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
    <View
      style={{ flexDirection: 'row', alignItems: 'center', gap: space.sm, paddingVertical: space.sm, borderTopWidth: 1, borderColor: colors.border }}
    >
      <View style={{ flex: 1 }}>
        <Body>{p.name}</Body>
        <Body muted>{`${price(p.amount)} / ${UNIT[p.unit]}`}</Body>
      </View>
      {round('remove', -stepOf(p), q === 0, `Quitar ${p.name}`)}
      <Text style={{ minWidth: 40, textAlign: 'center', color: colors.text, fontVariant: ['tabular-nums'] }}>
        {p.unit === 'Kg' ? `${q} kg` : String(q)}
      </Text>
      {round('add', stepOf(p), false, `Agregar ${p.name}`)}
    </View>
  );
}
