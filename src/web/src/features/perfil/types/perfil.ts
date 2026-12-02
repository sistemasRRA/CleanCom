import type { Schemas } from '../../../shared/api/client';

export type Profile = Schemas['ProfileDto'];

/** Side of the square photo that is uploaded: enough for the menu and the profile, and light. */
export const PHOTO_SIZE = 512;
