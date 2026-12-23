import type { ConfigContext, ExpoConfig } from 'expo/config';

// Everything is in app.json; this only adds what is not in git:
// - the Firebase file of Android push (google-services.json): locally the file next to app.json, and in EAS Build the
//   file environment variable GOOGLE_SERVICES_JSON (docs/04-integraciones.md, Notificaciones push);
// - the Maps SDK for Android key (react-native-maps draws Google Maps on Android): GOOGLE_MAPS_ANDROID_API_KEY in .env
//   locally and in EAS Build (docs/04-integraciones.md, Google Maps Platform). Without it the installed Android app
//   shows a blank map; Expo Go and iPhone (Apple Maps) do not need it.
const mapsKey = process.env.GOOGLE_MAPS_ANDROID_API_KEY;

export default ({ config }: ConfigContext): ExpoConfig => ({
  ...(config as ExpoConfig),
  android: {
    ...config.android,
    googleServicesFile: process.env.GOOGLE_SERVICES_JSON ?? './google-services.json',
    ...(mapsKey ? { config: { ...config.android?.config, googleMaps: { apiKey: mapsKey } } } : {}),
  },
});
