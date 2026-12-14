import { Logo, radius, type Schemas, space, useLayout, useSession, useTheme } from '@cleancom/mobile-shared';
import { useState } from 'react';
import { SafeAreaView } from 'react-native-safe-area-context';
import { StatusBar } from 'expo-status-bar';
import { ScrollView, Text, View } from 'react-native';
import { stopTracking, useShiftTracking } from '../../../offline/locationTracking';
import { MapaRuta, RutaDelDia } from '../../ruta';
import { Panel } from '../components/Panel';
import { HeaderButton } from '../components/HeaderButton';
import { ShiftCard } from '../components/ShiftCard';
import { SucursalCard } from '../components/Sucursal';
import { TrackingNotice } from '../components/TrackingNotice';
import { Segmented } from '../components/Segmented';
import { MiFoto } from '../components/MiFoto';

/**
 * Driver's day (docs/pantallas/apps/chofer.md, Diseño responsivo). Tablet in landscape: the list (40 %, its own
 * scroll) and the map side by side. Phone or portrait: Lista / Mapa tabs. "Ver en el mapa" in a parada centers it on
 * the map; tapping a pin highlights its parada in the list. Stops come from GET /chofer/ruta; the map shows the same day.
 */
export function Turno() {
  const { user, logout } = useSession();
  const { colors, scheme, toggleScheme } = useTheme();
  const { gutter, isTablet, landscape } = useLayout();
  const sideBySide = isTablet && landscape;
  const [ruta, setRuta] = useState<Schemas['ChoferRutaDto'] | null>(null);
  const tracking = useShiftTracking(ruta);
  // Phone or portrait: one tab at a time.
  const [tab, setTab] = useState<'lista' | 'mapa'>('lista');
  const [photoOpen, setPhotoOpen] = useState(false);
  // The parada tapped on the map (highlighted in the list) and the one asked from the list (centered on the map).
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [focus, setFocus] = useState<{ id: number; seq: number } | null>(null);

  function showOnMap(id: number) {
    setSelectedId(id);
    setFocus((f) => ({ id, seq: (f?.seq ?? 0) + 1 }));
    if (!sideBySide) setTab('mapa');
  }

  // Always mounted: it loads the day and works offline; the map shows what it shows.
  const stops = <RutaDelDia onShown={setRuta} selectedId={selectedId} onShowOnMap={showOnMap} />;

  const map = (
    <Panel title="Mapa" icon="map" grow>
      <MapaRuta ruta={ruta} focus={focus} onSelect={setSelectedId} />
    </Panel>
  );

  const top = (
    <>
      <ShiftCard ruta={ruta} />
      <SucursalCard ruta={ruta} />
      <TrackingNotice state={tracking} />
    </>
  );

  return (
    <SafeAreaView style={{ flex: 1, backgroundColor: colors.navy }} edges={['top', 'left', 'right']}>
      <StatusBar style="light" />
      {/* Navy bar, like the office web menu. */}
      <View style={{ flexDirection: 'row', alignItems: 'center', gap: space.md, paddingHorizontal: gutter, paddingVertical: space.md }}>
        <View style={{ backgroundColor: '#fff', borderRadius: radius.md, paddingHorizontal: space.md, paddingVertical: space.sm }}>
          <Logo height={isTablet ? 26 : 20} variant={isTablet ? 'full' : 'mark'} background="light" />
        </View>
        <View style={{ flex: 1 }}>
          <Text style={{ color: '#fff', fontSize: 17, fontWeight: '700' }} numberOfLines={1}>
            {user?.fullName}
          </Text>
          <Text style={{ color: 'rgba(255,255,255,0.7)', fontSize: 13 }} numberOfLines={1}>
            {user?.roleName} ·{' '}
            {new Date().toLocaleDateString('es-MX', { weekday: 'long', day: 'numeric', month: 'long', timeZone: 'America/Mexico_City' })}
          </Text>
        </View>
        <HeaderButton icon="person-circle-outline" label="Mi foto" onPress={() => setPhotoOpen(true)} />
        <HeaderButton icon={scheme === 'dark' ? 'sunny' : 'moon'} label={scheme === 'dark' ? 'Modo claro' : 'Modo oscuro'} onPress={toggleScheme} />
        <HeaderButton icon="log-out-outline" label="Cerrar sesión" onPress={() => void stopTracking().finally(() => void logout())} />
      </View>

      <View style={{ flex: 1, backgroundColor: colors.bg }}>
        {sideBySide ? (
          // Tablet in landscape: the list scrolls on its own (40 %) and the map stays in view.
          <View style={{ flex: 1, flexDirection: 'row', gap: space.lg, padding: gutter }}>
            <ScrollView style={{ width: '40%', flexGrow: 0 }} contentContainerStyle={{ gap: space.lg, paddingBottom: space.lg }}>
              {top}
              {stops}
            </ScrollView>
            <View style={{ flex: 1 }}>{map}</View>
          </View>
        ) : (
          <View style={{ flex: 1, padding: gutter, paddingBottom: 0, gap: space.md }}>
            <Segmented
              options={[
                { key: 'lista', label: 'Lista', icon: 'list' },
                { key: 'mapa', label: 'Mapa', icon: 'map' },
              ]}
              value={tab}
              onChange={setTab}
            />
            {/* The list stays mounted (hidden) so the day, its offline copy and the queue are not lost. */}
            <ScrollView
              style={{ display: tab === 'lista' ? 'flex' : 'none' }}
              contentContainerStyle={{ gap: space.lg, paddingBottom: gutter }}
            >
              {top}
              {stops}
            </ScrollView>
            {tab === 'mapa' && <View style={{ flex: 1, paddingBottom: gutter }}>{map}</View>}
          </View>
        )}
      </View>
      {photoOpen && <MiFoto onClose={() => setPhotoOpen(false)} />}
    </SafeAreaView>
  );
}
