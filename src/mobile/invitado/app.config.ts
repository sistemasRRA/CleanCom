import type { ConfigContext, ExpoConfig } from 'expo/config';

// Everything is in app.json; this only adds the Firebase file of Android push (google-services.json). It is not in git:
// locally it is the file next to app.json, and in EAS Build the file environment variable GOOGLE_SERVICES_JSON
// (docs/04-integraciones.md, Notificaciones push).
export default ({ config }: ConfigContext): ExpoConfig => ({
  ...(config as ExpoConfig),
  android: {
    ...config.android,
    googleServicesFile: process.env.GOOGLE_SERVICES_JSON ?? './google-services.json',
  },
});
