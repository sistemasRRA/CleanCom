import { Alert, authApi, Body, Button, Card, Screen, space, Title } from '@cleancom/mobile-shared';
import { useEffect, useState } from 'react';
import { router, useLocalSearchParams } from 'expo-router';
import { View } from 'react-native';
import { PIN_LENGTH, PinField } from '../components/PinField';
import { biometricKind, biometricsEnabled, enableBiometrics, updateBiometricPin } from '../services/device';

type Mode = 'loading' | 'create' | 'change' | 'biometrics';
type Step = 'current' | 'new' | 'confirm' | 'offer';

/**
 * The invitado's PIN (GET|PUT /auth/pin). Right after the code it is created; from Mi cuenta it is changed giving the
 * current one. With `modo=huella` it only confirms the PIN (POST /auth/pin/comprobar) to keep it for the fingerprint or
 * Face ID sign-in. `next` says where to go after creating it on sign-in: perfil (new invitado) or inicio.
 */
export function Pin() {
  const { next, modo } = useLocalSearchParams<{ next?: 'perfil' | 'inicio'; modo?: 'huella' }>();
  const [mode, setMode] = useState<Mode>('loading');
  const [step, setStep] = useState<Step>('new');
  const [current, setCurrent] = useState('');
  const [pin, setPin] = useState('');
  const [confirm, setConfirm] = useState('');
  const [biometric, setBiometric] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    void (async () => {
      setBiometric(await biometricKind());
      if (modo === 'huella') {
        setMode('biometrics');
        setStep('current');
        return;
      }
      if (next) {
        setMode('create');
        return;
      }
      try {
        const status = await authApi.pinStatus();
        setMode(status.hasPin ? 'change' : 'create');
        setStep(status.hasPin ? 'current' : 'new');
      } catch (e) {
        setError((e as Error).message);
        setMode('create');
      }
    })();
  }, [next, modo]);

  function done() {
    if (next === 'perfil') router.replace('/perfil');
    else if (next === 'inicio') router.replace('/');
    else if (router.canGoBack()) router.back();
    else router.replace('/');
  }

  async function confirmBiometrics(value: string) {
    setBusy(true);
    setError(null);
    try {
      await authApi.checkPin({ pin: value });
      await enableBiometrics(value);
      done();
    } catch (e) {
      setCurrent('');
      setError((e as Error).message);
      setBusy(false);
    }
  }

  async function save(value: string) {
    if (value !== pin) {
      setConfirm('');
      setError('Los PIN no coinciden. Escríbelo otra vez.');
      return;
    }
    setBusy(true);
    setError(null);
    try {
      await authApi.savePin({ newPin: pin, currentPin: mode === 'change' ? current : null });
      await updateBiometricPin(pin);
      setBusy(false);
      // Offer the fingerprint or Face ID once, when the phone has it and it is not on yet.
      if (biometric && !(await biometricsEnabled())) setStep('offer');
      else done();
    } catch (e) {
      const message = (e as Error).message;
      setBusy(false);
      setConfirm('');
      // A wrong current PIN goes back to it; an obvious new PIN (1111, 1234) goes back to choosing.
      if (mode === 'change' && /actual|incorrecto|bloque/i.test(message)) {
        setCurrent('');
        setPin('');
        setStep('current');
      } else {
        setPin('');
        setStep('new');
      }
      setError(message);
    }
  }

  const title =
    mode === 'biometrics'
      ? `Entrar con ${biometric ?? 'huella o Face ID'}`
      : step === 'offer'
        ? '¡Listo! Tu PIN quedó guardado'
        : mode === 'change'
          ? 'Cambiar mi PIN'
          : 'Crea tu PIN';

  return (
    <Screen center maxWidth={480}>
      {mode !== 'loading' && (
        <Card>
          <Title size="lg">{title}</Title>

          {mode === 'biometrics' && (
            <>
              <Body muted>Confirma tu PIN y la próxima vez entras con {biometric ?? 'tu huella o Face ID'}, sin escribirlo.</Body>
              <PinField
                label="Tu PIN"
                value={current}
                onChange={(v) => {
                  setCurrent(v);
                  setError(null);
                }}
                onComplete={(v) => !busy && void confirmBiometrics(v)}
              />
            </>
          )}

          {mode === 'change' && step === 'current' && (
            <>
              <Body muted>Primero escribe tu PIN actual.</Body>
              <PinField
                key="current"
                label="PIN actual"
                value={current}
                onChange={(v) => {
                  setCurrent(v);
                  setError(null);
                }}
                onComplete={() => setStep('new')}
              />
            </>
          )}

          {step === 'new' && mode !== 'biometrics' && (
            <>
              <Body muted>
                {mode === 'create'
                  ? `Con tu PIN de ${PIN_LENGTH} números entras a la app sin esperar un código. Tu sesión queda abierta hasta que la cierres.`
                  : `Elige tu PIN nuevo de ${PIN_LENGTH} números.`}
              </Body>
              <PinField
                key="new"
                label="PIN nuevo"
                hint="Que no sea 1111 ni 1234."
                value={pin}
                onChange={(v) => {
                  setPin(v);
                  setError(null);
                }}
                onComplete={() => setStep('confirm')}
              />
            </>
          )}

          {step === 'confirm' && (
            <>
              <Body muted>Escríbelo otra vez para confirmarlo.</Body>
              <PinField
                key="confirm"
                label="Confirma tu PIN"
                value={confirm}
                onChange={(v) => {
                  setConfirm(v);
                  setError(null);
                }}
                onComplete={(v) => !busy && void save(v)}
              />
            </>
          )}

          {step === 'offer' && (
            <>
              <Body muted>¿Quieres entrar con {biometric} la próxima vez, sin escribir tu PIN? Lo puedes cambiar en Mi cuenta.</Body>
              <Button
                title={`Sí, usar ${biometric}`}
                onPress={() =>
                  void enableBiometrics(pin)
                    .catch(() => undefined)
                    .then(done)
                }
              />
              <Button title="Ahora no" variant="ghost" onPress={done} />
            </>
          )}

          {error && <Alert>{error}</Alert>}
          {busy && <Body muted>Guardando…</Body>}
        </Card>
      )}

      {/* Creating it on sign-in is required; from Mi cuenta it can be left. */}
      {!next && step !== 'offer' && mode !== 'loading' && (
        <View style={{ gap: space.sm }}>
          <Button title="Cancelar" variant="ghost" onPress={done} />
        </View>
      )}
    </Screen>
  );
}
