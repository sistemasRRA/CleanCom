import { authImage, Body, type Schemas, space, Title, useTheme } from '@cleancom/mobile-shared';
import { useState } from 'react';
import Ionicons from '@expo/vector-icons/Ionicons';
import { Image, Text, View } from 'react-native';

const SIDE = 64;

/**
 * Who is coming, as ride apps show it: the chofer's photo, name and the plate of the unidad, so the invitado knows
 * whom to open the door to. Without photo, a person icon.
 */
export function ChoferCard({ pedidoId, chofer, title }: { pedidoId: number; chofer: Schemas['MyChoferDto']; title: string }) {
  const { colors } = useTheme();
  const [broken, setBroken] = useState(false);
  const photo = chofer.photoVersion && !broken ? authImage(`/yo/pedidos/${pedidoId}/chofer/foto`, chofer.photoVersion) : null;

  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', gap: space.md }}>
      <View
        style={{
          width: SIDE,
          height: SIDE,
          borderRadius: SIDE / 2,
          overflow: 'hidden',
          alignItems: 'center',
          justifyContent: 'center',
          backgroundColor: colors.brandSoft,
        }}
      >
        {photo ? (
          <Image source={photo} style={{ width: SIDE, height: SIDE }} onError={() => setBroken(true)} accessibilityLabel={`Foto de ${chofer.name ?? 'tu chofer'}`} />
        ) : (
          <Ionicons name="person" size={32} color={colors.brand} />
        )}
      </View>
      <View style={{ flex: 1, gap: 2 }}>
        <Title size="lg">{title}</Title>
        {chofer.plate && (
          <Body>
            Unidad con placas <Text style={{ fontWeight: '700', letterSpacing: 1 }}>{chofer.plate}</Text>
          </Body>
        )}
      </View>
    </View>
  );
}
