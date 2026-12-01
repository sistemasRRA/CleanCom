import { Button, space, useTheme } from '@cleancom/mobile-shared';
import { useState } from 'react';
import { Modal, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { Firma, type Signature } from './Firma';

/**
 * Phone: the invitado signs on the whole screen, which can be turned to landscape for more room
 * (docs/pantallas/apps/chofer.md, Diseño responsivo). On a tablet the pad stays in the form.
 */
export function FirmaPantallaCompleta({ name, onDone, onCancel }: { name: string; onDone: (s: Signature) => void; onCancel: () => void }) {
  const { colors } = useTheme();
  const [signature, setSignature] = useState<Signature | null>(null);
  return (
    <Modal visible animationType="slide" presentationStyle="fullScreen" supportedOrientations={['portrait', 'landscape']} onRequestClose={onCancel}>
      <SafeAreaView style={{ flex: 1, backgroundColor: colors.bg, padding: space.lg, gap: space.md }}>
        <View style={{ gap: 2 }}>
          <Text style={{ color: colors.text, fontSize: 20, fontWeight: '700' }}>Firma de {name}</Text>
          <Text style={{ color: colors.textMuted }}>Gira el teléfono para tener más espacio.</Text>
        </View>
        <Firma fill onChange={setSignature} />
        <View style={{ flexDirection: 'row', gap: space.sm }}>
          <View style={{ flex: 1 }}>
            <Button title="Cancelar" variant="ghost" onPress={onCancel} />
          </View>
          <View style={{ flex: 1 }}>
            <Button title="Listo" disabled={!signature} onPress={() => signature && onDone(signature)} />
          </View>
        </View>
      </SafeAreaView>
    </Modal>
  );
}
