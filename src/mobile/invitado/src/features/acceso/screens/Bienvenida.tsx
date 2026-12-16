import Ionicons from '@expo/vector-icons/Ionicons';
import { Body, Button, Logo, Screen, space, Title, useLayout, useTheme } from '@cleancom/mobile-shared';
import { useEffect } from 'react';
import { View } from 'react-native';
import { router } from 'expo-router';
import { rememberedAccount } from '../services/device';

const FEATURES: { icon: keyof typeof Ionicons.glyphMap; title: string; text: string }[] = [
  { icon: 'calendar-outline', title: 'Pide tu recolección', text: 'Elige el día disponible para tu zona en segundos.' },
  { icon: 'navigate-outline', title: 'Sigue a tu chofer', text: 'Mira en el mapa cuándo llega a tu puerta.' },
  { icon: 'gift-outline', title: 'Tus beneficios', text: 'Sellos y cupones siempre a la mano.' },
];

export function Bienvenida() {
  const { colors } = useTheme();
  const { isTablet } = useLayout();

  // A phone that already signed in here goes straight to its PIN.
  useEffect(() => {
    void rememberedAccount().then((account) => account && router.push('/acceso'));
  }, []);

  return (
    <Screen center maxWidth={isTablet ? 760 : 480}>
      <View style={{ alignItems: 'center', gap: space.md }}>
        <Logo height={isTablet ? 56 : 44} />
        <Title size="xxl">Tu tintorería a domicilio</Title>
        <Body muted center>
          Recogemos y entregamos tus prendas en CDMX.
        </Body>
      </View>

      <View style={{ flexDirection: isTablet ? 'row' : 'column', gap: space.md, marginVertical: space.lg }}>
        {FEATURES.map((f) => (
          <View
            key={f.title}
            style={{
              flex: isTablet ? 1 : undefined,
              flexDirection: isTablet ? 'column' : 'row',
              alignItems: isTablet ? 'center' : 'flex-start',
              gap: space.md,
              padding: space.lg,
              borderRadius: 16,
              backgroundColor: colors.surface,
              borderWidth: 1,
              borderColor: colors.border,
            }}
          >
            <Ionicons name={f.icon} size={28} color={colors.brand} />
            <View style={{ flex: isTablet ? undefined : 1, gap: 2, alignItems: isTablet ? 'center' : 'flex-start' }}>
              <Body>{f.title}</Body>
              <Body muted center={isTablet}>
                {f.text}
              </Body>
            </View>
          </View>
        ))}
      </View>

      <Button title="Entrar con mi celular" onPress={() => router.push('/acceso')} />
      {/* Before signing in, as the stores ask: how the data is used and the conditions of the service. */}
      <View style={{ flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'center', gap: space.md }}>
        <Button
          title="Aviso de privacidad"
          variant="ghost"
          onPress={() => router.push({ pathname: '/legal/[slug]', params: { slug: 'aviso-de-privacidad' } })}
        />
        <Button
          title="Términos y condiciones"
          variant="ghost"
          onPress={() => router.push({ pathname: '/legal/[slug]', params: { slug: 'terminos-y-condiciones' } })}
        />
      </View>
    </Screen>
  );
}
