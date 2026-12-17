import * as Notifications from 'expo-notifications';
import { router } from 'expo-router';
import { useEffect, useRef } from 'react';
import type { SessionStatus } from '@cleancom/mobile-shared';
import { pedidoOf, registerForPush, showNoticesInForeground } from '../services/push';

showNoticesInForeground();

/**
 * Push notices in the background of the app: with a session, registers this phone (on every start, as the API expects)
 * and opens the pedido of a tapped notice, also when the tap opened the app. Shows nothing.
 */
export function PushAvisos({ status }: { status: SessionStatus }) {
  const response = Notifications.useLastNotificationResponse();
  const opened = useRef<string | null>(null);

  useEffect(() => {
    if (status === 'signedIn') registerForPush().catch(() => undefined);
  }, [status]);

  useEffect(() => {
    if (status !== 'signedIn' || !response) return;
    const id = response.notification.request.identifier;
    if (opened.current === id) return;
    opened.current = id;
    const pedido = pedidoOf(response);
    if (pedido) router.push({ pathname: '/pedido/[id]', params: { id: pedido } });
  }, [status, response]);

  return null;
}
