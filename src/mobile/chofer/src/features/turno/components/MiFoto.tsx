import { Alert, authImage, Body, Button, space, useSession, useTheme } from '@cleancom/mobile-shared';
import { useState } from 'react';
import * as ImagePicker from 'expo-image-picker';
import { Image, Text, View } from 'react-native';
import Ionicons from '@expo/vector-icons/Ionicons';
import { choferApi } from '../../../common/api/choferApi';
import { Sheet } from './Sheet';

const SIDE = 160;

/** "Juan Pérez" → "JP". */
function initials(name?: string | null) {
  const words = (name ?? '').trim().split(/\s+/).filter(Boolean);
  return ((words[0]?.[0] ?? '') + (words.length > 1 ? words[1][0] : '')).toUpperCase() || '?';
}

/**
 * Mi foto (docs/pantallas/apps/chofer.md, Otras funciones): the photo the invitado sees with the chofer's name and
 * the plate when the chofer goes on the way. Taken with the front camera or chosen from the gallery, square.
 * The office can also put it in Usuarios. It needs the network (it is not queued).
 */
export function MiFoto({ onClose }: { onClose: () => void }) {
  const { colors } = useTheme();
  const { user, refreshUser } = useSession();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [broken, setBroken] = useState(false);
  const version = user?.photoVersion ?? null;

  async function pick(from: 'camera' | 'gallery') {
    setError(null);
    const permission =
      from === 'camera' ? await ImagePicker.requestCameraPermissionsAsync() : await ImagePicker.requestMediaLibraryPermissionsAsync();
    if (!permission.granted) {
      setError(from === 'camera' ? 'Da permiso de cámara a CleanCom Chofer para tomar tu foto.' : 'Da permiso de fotos a CleanCom Chofer para elegir tu foto.');
      return;
    }
    // Square and compressed on the phone before uploading.
    const options: ImagePicker.ImagePickerOptions = { mediaTypes: ['images'], allowsEditing: true, aspect: [1, 1], quality: 0.6, exif: false };
    const result =
      from === 'camera'
        ? await ImagePicker.launchCameraAsync({ ...options, cameraType: ImagePicker.CameraType.front })
        : await ImagePicker.launchImageLibraryAsync(options);
    const asset = result.canceled ? null : result.assets[0];
    if (!asset) return;
    await save(async () => {
      const form = new FormData();
      // React Native's FormData takes the file as { uri, name, type }.
      form.append('file', { uri: asset.uri, name: 'foto.jpg', type: asset.mimeType ?? 'image/jpeg' } as unknown as Blob);
      await choferApi.miFoto(form);
    });
  }

  async function save(action: () => Promise<unknown>) {
    setBusy(true);
    try {
      await action();
      setBroken(false);
      await refreshUser();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <Sheet title="Mi foto" subtitle={user?.fullName} onClose={onClose}>
      <View style={{ alignItems: 'center', gap: space.md }}>
        <View
          style={{
            width: SIDE,
            height: SIDE,
            borderRadius: SIDE / 2,
            overflow: 'hidden',
            alignItems: 'center',
            justifyContent: 'center',
            backgroundColor: colors.brandSoft,
          }}
        >
          {version && !broken ? (
            <Image source={authImage('/perfil/foto', version)} style={{ width: SIDE, height: SIDE }} onError={() => setBroken(true)} />
          ) : (
            <Text style={{ color: colors.brand, fontSize: 56, fontWeight: '700' }}>{initials(user?.fullName)}</Text>
          )}
        </View>
        <Body muted>El invitado ve tu foto, tu nombre y la placa de la unidad cuando vas en camino. Que se vea bien tu cara.</Body>
      </View>
      {error && <Alert>{error}</Alert>}
      <Button title="Tomar foto" icon={<Ionicons name="camera" size={18} color={colors.onBrand} />} busy={busy} onPress={() => void pick('camera')} />
      <Button title="Elegir de la galería" icon={<Ionicons name="images" size={18} color={colors.text} />} variant="secondary" disabled={busy} onPress={() => void pick('gallery')} />
      {version && <Button title="Quitar foto" variant="danger" disabled={busy} onPress={() => void save(() => choferApi.quitarMiFoto())} />}
    </Sheet>
  );
}
