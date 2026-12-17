import { api, unwrap } from '../../../shared/api/client';
import type { Body } from '../../../shared/api/types';

/** Calls to the API of "¿Olvidaste tu contraseña?": the screens never call `api` directly. */
export const passwordResetApi = {
  /** POST /auth/olvide-contrasena: always answers the same, whether the user exists or not. */
  request: (body: Body<'/auth/olvide-contrasena', 'post'>) => unwrap(api.POST('/auth/olvide-contrasena', { body })),
  /** POST /auth/restablecer-contrasena: the new password with the token of the email link. */
  reset: (body: Body<'/auth/restablecer-contrasena', 'post'>) => unwrap(api.POST('/auth/restablecer-contrasena', { body })),
};
