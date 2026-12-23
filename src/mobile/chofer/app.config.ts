import type { ConfigContext, ExpoConfig } from 'expo/config';

// Everything is in app.json; this only adds the Maps SDK for Android key (react-native-maps draws Google Maps on
// Android). It is not in git: locally it is GOOGLE_MAPS_ANDROID_API_KEY in .env, and in EAS Build the environment
// variable of the same name (docs/04-integraciones.md, Google Maps Platform). Without it the installed Android app
// shows a blank map; Expo Go and iPhone (Apple Maps) do not need it.
const mapsKey = process.env.GOOGLE_MAPS_ANDROID_API_KEY;

export default ({ config }: ConfigContext): ExpoConfig => ({
  ...(config as ExpoConfig),
  android: {
    ...config.android,
    ...(mapsKey ? { config: { ...config.android?.config, googleMaps: { apiKey: mapsKey } } } : {}),
  },
});
