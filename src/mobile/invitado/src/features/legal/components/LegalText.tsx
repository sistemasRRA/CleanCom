import { Body, space, Title } from '@cleancom/mobile-shared';
import { View } from 'react-native';

/** The body of a legal document: "# " title, "## " section, "- " bullet and an empty line between paragraphs. */
export function LegalText({ body }: { body: string }) {
  const lines = body.split(/\r?\n/).map((l) => l.trim());
  return (
    <View style={{ gap: space.sm }}>
      {lines.map((line, i) => {
        if (!line) return null;
        if (line.startsWith('## ')) {
          return (
            <View key={i} style={{ marginTop: space.md }}>
              <Title size="lg">{line.slice(3)}</Title>
            </View>
          );
        }
        if (line.startsWith('# ')) {
          return (
            <Title key={i} size="xl">
              {line.slice(2)}
            </Title>
          );
        }
        if (line.startsWith('- ')) {
          return (
            <View key={i} style={{ flexDirection: 'row', gap: space.sm, paddingLeft: space.sm }}>
              <Body muted>•</Body>
              <View style={{ flex: 1 }}>
                <Body>{line.slice(2)}</Body>
              </View>
            </View>
          );
        }
        return <Body key={i}>{line}</Body>;
      })}
    </View>
  );
}
