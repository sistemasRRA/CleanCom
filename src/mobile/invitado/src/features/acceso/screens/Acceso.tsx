import { Alert, authApi, Body, Button, Card, Logo, Screen, space, TextField, Title, useSession, type Session } from '@cleancom/mobile-shared';
import { useEffect, useRef, useState } from 'react';
import { router } from 'expo-router';
import { View } from 'react-native';
import { PIN_LENGTH, PinField } from '../components/PinField';
import {
  biometricKind,
  biometricsEnabled,
  disableBiometrics,
  forgetAccount,
  pinWithBiometrics,
  rememberAccount,
  rememberedAccount,
} from '../services/device';

type Step = 'loading' | 'phone' | 'pin' | 'code';

const masked = (phone: string) => (phone.length === 10 ? `${phone.slice(0, 2)} **** ${phone.slice(6)}` : phone);

/**
 * Sign in. The first time, with the cell phone and a code by WhatsApp (POST /auth/codigo, POST /auth/verificar), then
 * the invitado creates a 4-digit PIN. After that the phone is remembered and only the PIN is asked (POST /auth/pin), or
 * the fingerprint or Face ID if the invitado turned it on. "¿Olvidaste tu PIN?" sends a code again to create a new one.
 */
export function Acceso() {
  const { signIn } = useSession();
  const [step, setStep] = useState<Step>('loading');
  const [phone, setPhone] = useState('');
  const [name, setName] = useState<string | null>(null);
  const [pin, setPin] = useState('');
  const [biometric, setBiometric] = useState<string | null>(null);
  const [forgotPin, setForgotPin] = useState(false);
  const [sent, setSent] = useState<{ to: string; minutes: number } | null>(null);
  const [code, setCode] = useState('');
  const [wait, setWait] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const asked = useRef(false);
  const digits = phone.replace(/\D/g, '');
  const validPhone = digits.length === 10;

  // A phone that already signed in here goes straight to its PIN (and offers the fingerprint or Face ID).
  useEffect(() => {
    void (async () => {
      const account = await rememberedAccount();
      if (!account) {
        setStep('phone');
        return;
      }
      setPhone(account.phone);
      setName(account.name);
      setBiometric((await biometricsEnabled()) ? await biometricKind() : null);
      setStep('pin');
    })();
  }, []);

  // The fingerprint or Face ID is asked once on its own when the screen opens.
  useEffect(() => {
    if (step === 'pin' && biometric && !asked.current) {
      asked.current = true;
      void withBiometrics();
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [step, biometric]);

  // Countdown until a new code can be asked for.
  useEffect(() => {
    if (wait <= 0) return;
    const timer = setTimeout(() => setWait((w) => w - 1), 1000);
    return () => clearTimeout(timer);
  }, [wait]);

  async function opened(session: Session) {
    await signIn(session);
    await rememberAccount(digits, session.user.fullName);
  }

  async function pinSignIn(value: string, fromBiometrics = false) {
    setBusy(true);
    setError(null);
    try {
      await opened(await authApi.pinSignIn({ phone: digits, pin: value }));
      router.replace('/');
    } catch (e) {
      setPin('');
      setBusy(false);
      if (fromBiometrics) {
        // The PIN kept in the phone no longer works (it was changed on another phone): it is typed again.
        await disableBiometrics();
        setBiometric(null);
        setError('Tu PIN cambió. Escríbelo para entrar.');
      } else {
        setError((e as Error).message);
      }
    }
  }

  async function withBiometrics() {
    const kept = await pinWithBiometrics();
    if (kept) await pinSignIn(kept, true);
  }

  async function sendCode(forgot = forgotPin) {
    setBusy(true);
    setError(null);
    try {
      const r = await authApi.requestCode({ phone: digits });
      setForgotPin(forgot);
      setSent({ to: r.sentTo, minutes: r.expiresInMinutes });
      setWait(r.resendInSeconds);
      setCode('');
      setStep('code');
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }

  async function verify(value = code) {
    setBusy(true);
    setError(null);
    try {
      const r = await authApi.verifyCode({ phone: digits, code: value, forgotPin });
      await opened(r.session);
      // Without a PIN (new, from before the PIN, or forgotten) it is created first; a new invitado then gives their name.
      if (r.needsPin) router.replace({ pathname: '/pin', params: { next: r.newInvitado ? 'perfil' : 'inicio' } });
      else router.replace(r.newInvitado ? '/perfil' : '/');
    } catch (e) {
      setError((e as Error).message);
      setBusy(false);
    }
  }

  function otherNumber() {
    void forgetAccount();
    setPhone('');
    setName(null);
    setBiometric(null);
    setPin('');
    setError(null);
    setStep('phone');
  }

  const firstName = name?.split(' ')[0];

  return (
    <Screen center maxWidth={480}>
      <View style={{ alignItems: 'center' }}>
        <Logo height={36} />
      </View>

      {step === 'phone' && (
        <Card>
          <Title size="lg">Entra con tu celular</Title>
          <Body muted>Te mandamos un código por WhatsApp. Si ya eres cliente, encontramos tus datos y direcciones.</Body>
          <TextField
            label="Celular"
            placeholder="55 1234 5678"
            keyboardType="phone-pad"
            textContentType="telephoneNumber"
            autoComplete="tel"
            maxLength={16}
            value={phone}
            onChangeText={(t) => {
              setPhone(t);
              setError(null);
            }}
            onSubmitEditing={() => validPhone && void sendCode(false)}
            hint="10 dígitos, sin el +52."
            error={digits.length > 10 ? 'Son 10 dígitos.' : undefined}
          />
          {error && <Alert>{error}</Alert>}
          <Button title="Enviarme el código" disabled={!validPhone} busy={busy} onPress={() => void sendCode(false)} />
          <Button
            title="Ya tengo PIN"
            variant="ghost"
            disabled={!validPhone || busy}
            onPress={() => {
              setError(null);
              setStep('pin');
            }}
          />
        </Card>
      )}

      {step === 'pin' && (
        <Card>
          <Title size="lg">{firstName && !firstName.startsWith('Invitado') ? `Hola de nuevo, ${firstName}` : 'Escribe tu PIN'}</Title>
          <Body muted>
            Entra con tu PIN de {PIN_LENGTH} números. Celular {masked(digits)}.
          </Body>
          <PinField
            label="PIN"
            value={pin}
            autoFocus={!biometric}
            onChange={(v) => {
              setPin(v);
              setError(null);
            }}
            onComplete={(v) => !busy && void pinSignIn(v)}
          />
          {error && <Alert>{error}</Alert>}
          <Button title="Entrar" disabled={pin.length !== PIN_LENGTH} busy={busy} onPress={() => void pinSignIn(pin)} />
          {biometric && <Button title={`Entrar con ${biometric}`} variant="secondary" disabled={busy} onPress={() => void withBiometrics()} />}
          <Button title="¿Olvidaste tu PIN?" variant="ghost" disabled={busy} onPress={() => void sendCode(true)} />
          <Button title="Entrar con otro número" variant="ghost" disabled={busy} onPress={otherNumber} />
        </Card>
      )}

      {step === 'code' && sent && (
        <Card>
          <Title size="lg">Escribe el código</Title>
          <Body muted>
            Te lo mandamos por WhatsApp al {sent.to}. Vale {sent.minutes} minutos.
            {forgotPin ? ' Después creas tu PIN nuevo.' : ''}
          </Body>
          <TextField
            autoFocus
            label="Código"
            placeholder="123456"
            keyboardType="number-pad"
            textContentType="oneTimeCode"
            autoComplete="sms-otp"
            maxLength={6}
            value={code}
            onChangeText={(t) => {
              const only = t.replace(/\D/g, '');
              setCode(only);
              setError(null);
              // Six digits: check right away, no need to press the button.
              if (only.length === 6 && !busy) void verify(only);
            }}
          />
          {error && <Alert>{error}</Alert>}
          <Button title="Entrar" disabled={code.length !== 6} busy={busy} onPress={() => void verify()} />
          <Button
            title={wait > 0 ? `Pedir otro código en ${wait} s` : 'Pedir otro código'}
            variant="ghost"
            disabled={wait > 0 || busy}
            onPress={() => void sendCode()}
          />
          <Button
            title={name ? 'Regresar a mi PIN' : 'Cambiar el número'}
            variant="ghost"
            onPress={() => {
              setSent(null);
              setError(null);
              setStep(name ? 'pin' : 'phone');
            }}
          />
        </Card>
      )}

      {step !== 'loading' && (
        <View style={{ gap: space.sm }}>
          <Button title="Regresar" variant="ghost" onPress={() => (router.canGoBack() ? router.back() : router.replace('/bienvenida'))} />
        </View>
      )}
    </Screen>
  );
}
