import Constants from 'expo-constants';
import * as Notifications from 'expo-notifications';
import { AndroidImportance } from 'expo-notifications';
import * as SecureStore from 'expo-secure-store';
import { Platform } from 'react-native';
import { avisosApi } from './avisosApi';

// Push notices of my pedidos (docs/04-integraciones.md, Notificaciones push). The token of this phone is kept to take it
// off the account when signing out. In Expo Go for Android there is no push: the app works the same, without notices.

const TOKEN_KEY = 'cleancom.invitado.pushToken';

/** Android channel of the notices; the API sends to this one (ExpoPushSender.Channel). */
export const CHANNEL = 'avisos';

/** With the app open, the notice still shows as a banner. */
export function showNoticesInForeground() {
  Notifications.setNotificationHandler({
    handleNotification: () => Promise.resolve({ shouldShowBanner: true, shouldShowList: true, shouldPlaySound: true, shouldSetBadge: false }),
  });
}

/**
 * Asks permission (only the first time) and registers this phone's token with the API. Without permission, on the web or
 * without an EAS project it does nothing; the notices then go by WhatsApp.
 */
export async function registerForPush() {
  if (Platform.OS === 'web') return;
  if (Platform.OS === 'android') {
    await Notifications.setNotificationChannelAsync(CHANNEL, {
      name: 'Avisos de tus pedidos',
      importance: AndroidImportance.HIGH,
    });
  }
  let { status } = await Notifications.getPermissionsAsync();
  if (status !== 'granted') ({ status } = await Notifications.requestPermissionsAsync());
  if (status !== 'granted') return;

  const projectId = (Constants.expoConfig?.extra?.eas as { projectId?: string } | undefined)?.projectId ?? Constants.easConfig?.projectId;
  if (!projectId) return;
  const { data: token } = await Notifications.getExpoPushTokenAsync({ projectId });
  await avisosApi.registerDevice({ token, platform: Platform.OS });
  await SecureStore.setItemAsync(TOKEN_KEY, token).catch(() => undefined);
}

/** Signing out or deleting the account: this phone stops receiving the notices of that account. Never fails. */
export async function unregisterPush() {
  const token = await SecureStore.getItemAsync(TOKEN_KEY).catch(() => null);
  if (!token) return;
  await avisosApi.removeDevice({ token }).catch(() => undefined);
  await SecureStore.deleteItemAsync(TOKEN_KEY).catch(() => undefined);
}

/** The pedido a tapped notice is about, from the data the API puts in it. */
export function pedidoOf(response: Notifications.NotificationResponse): string | null {
  const data = response.notification.request.content.data as { pedidoId?: unknown } | undefined;
  return typeof data?.pedidoId === 'string' && /^\d+$/.test(data.pedidoId) ? data.pedidoId : null;
}
