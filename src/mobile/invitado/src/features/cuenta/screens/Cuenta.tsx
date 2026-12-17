import { Alert, authApi, Body, Button, Screen, space, Title, useSession, useTheme } from '@cleancom/mobile-shared';
import { router } from 'expo-router';
import { Alert as NativeAlert, Pressable, View } from 'react-native';
import Ionicons from '@expo/vector-icons/Ionicons';
import { useLoad } from '../../../common/hooks/useLoad';
import { Row } from '../../../common/components/Row';
import { addressLine, phone } from '../../../common/format';
import { cuentaApi } from '../services/cuentaApi';
import { PreferenceSwitch } from '../components/PreferenceSwitch';
import { biometricKind, biometricsEnabled, disableBiometrics, forgetAccount } from '../../acceso';
import { unregisterPush } from '../../avisos';

/** Mi cuenta: my data (GET /yo), my addresses (/yo/direcciones), security, privacy, theme, sign out and delete my account. */
export function Cuenta() {
  const { logout } = useSession();
  const { colors, scheme, toggleScheme } = useTheme();
  const me = useLoad(() => cuentaApi.me(), [], { reloadOnFocus: true });
  // PIN and fingerprint or Face ID of this phone; read again when coming back from the PIN screen.
  const security = useLoad(
    async () => {
      const [status, kind, enabled] = await Promise.all([authApi.pinStatus(), biometricKind(), biometricsEnabled()]);
      return { hasPin: status.hasPin, kind, enabled };
    },
    [],
    { reloadOnFocus: true },
  );
  const s = security.data;

  /**
   * Eliminar mi cuenta (POST /yo/eliminar-cuenta): the stores ask for it inside the app. Name, phones, email,
   * addresses and PIN are erased; the phone forgets this account and the session closes.
   */
  function askDelete() {
    NativeAlert.alert(
      '¿Eliminar tu cuenta?',
      'Borraremos tu nombre, teléfonos, correo, direcciones y PIN, y perderás tus beneficios. Tus pedidos se conservan sin tus datos por obligaciones fiscales. No se puede deshacer.',
      [
        { text: 'Cancelar', style: 'cancel' },
        {
          text: 'Eliminar mi cuenta',
          style: 'destructive',
          onPress: () =>
            void cuentaApi
              .deleteAccount()
              .then(async () => {
                await Promise.all([forgetAccount(), unregisterPush()]);
                await logout();
              })
              .catch((e: Error) => NativeAlert.alert('No se pudo eliminar tu cuenta', e.message)),
        },
      ],
    );
  }

  function remove(addressId: number, name: string) {
    NativeAlert.alert('¿Quitar esta dirección?', name, [
      { text: 'Cancelar', style: 'cancel' },
      {
        text: 'Quitar',
        style: 'destructive',
        onPress: () =>
          void cuentaApi
            .removeDireccion(addressId)
            .then(() => me.reload())
            .catch((e: Error) => NativeAlert.alert('No se pudo quitar', e.message)),
      },
    ]);
  }

  const d = me.data;
  return (
    <Screen>
      <Title size="xxl">Mi cuenta</Title>
      {me.error && <Alert>{me.error}</Alert>}
      {d && (
        <>
          <Row
            icon="person-outline"
            title={d.name}
            details={[
              { icon: 'call-outline' as const, text: phone(d.whatsAppPhone) },
              ...(d.email ? [{ icon: 'mail-outline' as const, text: d.email }] : []),
            ]}
            onPress={() => router.push('/perfil')}
          />

          <View style={{ gap: space.sm }}>
            <Title size="lg">Mis direcciones</Title>
            {d.addresses.length === 0 && <Body muted>Agrega la dirección donde pasamos por tus prendas.</Body>}
            {d.addresses.map((a) => (
              <Row
                key={a.id}
                icon="location-outline"
                title={a.label || addressLine(a)}
                text={a.label ? addressLine(a) : (a.borough ?? undefined)}
                onPress={() => router.push({ pathname: '/direccion', params: { id: String(a.id) } })}
                right={
                  <View style={{ flexDirection: 'row', gap: space.lg }}>
                    <Pressable
                      accessibilityRole="button"
                      accessibilityLabel="Editar dirección"
                      hitSlop={8}
                      onPress={() => router.push({ pathname: '/direccion', params: { id: String(a.id) } })}
                    >
                      <Ionicons name="create-outline" size={20} color={colors.brand} />
                    </Pressable>
                    <Pressable
                      accessibilityRole="button"
                      accessibilityLabel="Quitar dirección"
                      hitSlop={8}
                      onPress={() => remove(a.id, a.label || addressLine(a))}
                    >
                      <Ionicons name="trash-outline" size={20} color={colors.danger} />
                    </Pressable>
                  </View>
                }
              />
            ))}
            <Button
              title="Agregar dirección"
              variant="secondary"
              onPress={() => router.push('/direccion')}
              icon={<Ionicons name="add" size={20} color={colors.text} />}
            />
          </View>
        </>
      )}
      {s && (
        <View style={{ gap: space.sm }}>
          <Title size="lg">Seguridad</Title>
          <Row
            icon="keypad-outline"
            title={s.hasPin ? 'Cambiar mi PIN' : 'Crea tu PIN'}
            text={s.hasPin ? 'Con tu PIN entras sin esperar un código.' : 'Para entrar sin esperar un código cuando cierres sesión.'}
            onPress={() => router.push('/pin')}
          />
          {s.hasPin && s.kind && (
            <PreferenceSwitch
              label={`Entrar con ${s.kind}`}
              hint="En este celular, sin escribir tu PIN."
              value={s.enabled}
              onChange={(on) =>
                on ? router.push({ pathname: '/pin', params: { modo: 'huella' } }) : void disableBiometrics().then(() => security.reload())
              }
            />
          )}
        </View>
      )}
      <Button
        title={scheme === 'dark' ? 'Modo claro' : 'Modo oscuro'}
        variant="secondary"
        onPress={toggleScheme}
        icon={<Ionicons name={scheme === 'dark' ? 'sunny-outline' : 'moon-outline'} size={20} color={colors.text} />}
      />
      <View style={{ gap: space.sm }}>
        <Title size="lg">Privacidad</Title>
        <Row
          icon="shield-checkmark-outline"
          title="Aviso de privacidad"
          onPress={() => router.push({ pathname: '/legal/[slug]', params: { slug: 'aviso-de-privacidad' } })}
        />
        <Row
          icon="document-text-outline"
          title="Términos y condiciones"
          onPress={() => router.push({ pathname: '/legal/[slug]', params: { slug: 'terminos-y-condiciones' } })}
        />
      </View>
      <Button title="Cerrar sesión" variant="danger" onPress={() => void unregisterPush().then(logout)} />
      <Button title="Eliminar mi cuenta" variant="ghost" onPress={askDelete} />
    </Screen>
  );
}
