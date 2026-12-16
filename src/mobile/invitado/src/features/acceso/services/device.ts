import * as LocalAuthentication from 'expo-local-authentication';
import * as SecureStore from 'expo-secure-store';

// What this phone remembers to sign in again quickly. It stays after "Cerrar sesión" (like other apps, the next sign-in
// only asks the PIN) and goes away with "Entrar con otro número".

const ACCOUNT_KEY = 'cleancom.invitado.account';
const PIN_KEY = 'cleancom.invitado.pin';

export type RememberedAccount = { phone: string; name: string };

export async function rememberedAccount(): Promise<RememberedAccount | null> {
  try {
    const value = await SecureStore.getItemAsync(ACCOUNT_KEY);
    return value ? (JSON.parse(value) as RememberedAccount) : null;
  } catch {
    return null;
  }
}

export async function rememberAccount(phone: string, name: string) {
  await SecureStore.setItemAsync(ACCOUNT_KEY, JSON.stringify({ phone, name })).catch(() => undefined);
}

/** "Entrar con otro número": forgets the phone and the PIN kept for fingerprint or Face ID. */
export async function forgetAccount() {
  await Promise.all([SecureStore.deleteItemAsync(ACCOUNT_KEY), SecureStore.deleteItemAsync(PIN_KEY)]).catch(() => undefined);
}

/** The name of what the phone has: "Face ID", "huella" or null when it has neither or none is set up. */
export async function biometricKind(): Promise<string | null> {
  try {
    if (!(await LocalAuthentication.hasHardwareAsync()) || !(await LocalAuthentication.isEnrolledAsync())) return null;
    const types = await LocalAuthentication.supportedAuthenticationTypesAsync();
    if (types.includes(LocalAuthentication.AuthenticationType.FACIAL_RECOGNITION)) return 'Face ID';
    if (types.includes(LocalAuthentication.AuthenticationType.FINGERPRINT)) return 'huella';
    return 'reconocimiento';
  } catch {
    return null;
  }
}

export async function biometricsEnabled() {
  try {
    return (await SecureStore.getItemAsync(PIN_KEY)) !== null;
  } catch {
    return false;
  }
}

/** Keeps the PIN in the phone's secure storage; it is only read after the fingerprint or face is checked. */
export async function enableBiometrics(pin: string) {
  await SecureStore.setItemAsync(PIN_KEY, pin);
}

export async function disableBiometrics() {
  await SecureStore.deleteItemAsync(PIN_KEY).catch(() => undefined);
}

/** After a new PIN, the one kept for fingerprint or Face ID follows it. */
export async function updateBiometricPin(pin: string) {
  if (await biometricsEnabled()) await enableBiometrics(pin).catch(() => undefined);
}

/** Asks for the fingerprint or face; returns the kept PIN, or null if it was cancelled or failed. */
export async function pinWithBiometrics(): Promise<string | null> {
  const result = await LocalAuthentication.authenticateAsync({
    promptMessage: 'Entra a CleanCom',
    cancelLabel: 'Escribir mi PIN',
    disableDeviceFallback: true,
  }).catch(() => null);
  if (!result?.success) return null;
  return SecureStore.getItemAsync(PIN_KEY).catch(() => null);
}
