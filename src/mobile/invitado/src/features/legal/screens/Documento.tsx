import { Alert, Body, Button, Screen } from '@cleancom/mobile-shared';
import { router, useLocalSearchParams } from 'expo-router';
import { useLoad } from '../../../common/hooks/useLoad';
import { LegalText } from '../components/LegalText';
import { legalApi } from '../services/legalApi';

/**
 * Aviso de privacidad or términos y condiciones (GET /legal/{slug}), the current version. It opens with or without
 * session: from the welcome screen, from Mi cuenta and from the screen that asks to accept them.
 */
export function Documento() {
  const { slug } = useLocalSearchParams<{ slug: string }>();
  const doc = useLoad(() => legalApi.current(slug), [slug]);
  const back = () => (router.canGoBack() ? router.back() : router.replace('/'));

  return (
    <Screen maxWidth={720}>
      <Button title="Regresar" variant="ghost" onPress={back} />
      {doc.error && <Alert>{doc.error}</Alert>}
      {doc.data && (
        <>
          <LegalText body={doc.data.body} />
          <Body muted>
            Versión {doc.data.version} · {new Date(doc.data.publishedAt).toLocaleDateString('es-MX', { dateStyle: 'long' })}
          </Body>
          <Button title="Regresar" variant="secondary" onPress={back} />
        </>
      )}
    </Screen>
  );
}
