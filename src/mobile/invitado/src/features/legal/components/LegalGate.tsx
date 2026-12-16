import { Alert, Body, Button, Card, Screen, space, Title, useTheme, type Schemas, type SessionStatus } from '@cleancom/mobile-shared';
import { useCallback, useEffect, useState } from 'react';
import { AppState, Pressable, StyleSheet, View } from 'react-native';
import Ionicons from '@expo/vector-icons/Ionicons';
import { LegalText } from './LegalText';
import { legalApi } from '../services/legalApi';

type Doc = Schemas['LegalDocumentDto'];

/**
 * Before using the app, the invitado accepts the current aviso de privacidad and términos y condiciones: the first time
 * and again when the office publishes a version that asks for it. It covers the app (the screens underneath keep their
 * place) until each one is checked and "Continuar"; each document can be read right here.
 */
export function LegalGate({ status }: { status: SessionStatus }) {
  const { colors } = useTheme();
  const [pending, setPending] = useState<Doc[]>([]);
  const [open, setOpen] = useState<number | null>(null);
  const [checked, setChecked] = useState<number[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Without connection the app goes on; it asks again next time it comes to the front.
  const check = useCallback(() => legalApi.pending().then(setPending, () => undefined), []);

  // When the session opens and each time the app comes back to the front.
  useEffect(() => {
    if (status !== 'signedIn') return;
    void check();
    const sub = AppState.addEventListener('change', (state) => state === 'active' && void check());
    return () => sub.remove();
  }, [status, check]);

  if (status !== 'signedIn' || pending.length === 0) return null;

  async function accept() {
    setBusy(true);
    setError(null);
    try {
      setPending(await legalApi.accept({ documentIds: pending.map((d) => d.id) }));
      setOpen(null);
      setChecked([]);
    } catch (e) {
      setError((e as Error).message);
      // A version changed meanwhile: read the current ones.
      await check();
    } finally {
      setBusy(false);
    }
  }

  const updated = pending.some((d) => d.version > 1);
  return (
    <View style={[StyleSheet.absoluteFill, { backgroundColor: colors.bg }]}>
      <Screen maxWidth={720}>
        <Title size="xl">{updated ? 'Actualizamos nuestros documentos' : 'Antes de empezar'}</Title>
        <Body muted>
          {updated
            ? 'Para seguir usando CleanCom lee y acepta la versión nueva.'
            : 'Para usar CleanCom lee y acepta cómo cuidamos tus datos y las condiciones del servicio.'}
        </Body>
        {pending.map((d) => {
          const isChecked = checked.includes(d.id);
          return (
            <Card key={d.id}>
              {/* One box per document: each one is accepted on its own. */}
              <Pressable
                accessibilityRole="checkbox"
                accessibilityState={{ checked: isChecked }}
                onPress={() => setChecked(isChecked ? checked.filter((id) => id !== d.id) : [...checked, d.id])}
                style={{ flexDirection: 'row', alignItems: 'center', gap: space.md }}
              >
                <Ionicons name={isChecked ? 'checkbox' : 'square-outline'} size={26} color={isChecked ? colors.brand : colors.textMuted} />
                <View style={{ flex: 1 }}>
                  <Body>
                    He leído y acepto {d.title.startsWith('Aviso') ? 'el' : 'los'} {d.title}
                  </Body>
                </View>
              </Pressable>
              <Pressable
                accessibilityRole="button"
                onPress={() => setOpen(open === d.id ? null : d.id)}
                style={{ flexDirection: 'row', alignItems: 'center', gap: space.xs, alignSelf: 'flex-start' }}
              >
                <Body muted>{open === d.id ? 'Ocultar' : `Leer ${d.title.toLowerCase()}`}</Body>
                <Ionicons name={open === d.id ? 'chevron-up' : 'chevron-down'} size={18} color={colors.textMuted} />
              </Pressable>
              {open === d.id && <LegalText body={d.body} />}
            </Card>
          );
        })}
        {error && <Alert>{error}</Alert>}
        <Button title="Continuar" busy={busy} disabled={!pending.every((d) => checked.includes(d.id))} onPress={() => void accept()} />
      </Screen>
    </View>
  );
}
