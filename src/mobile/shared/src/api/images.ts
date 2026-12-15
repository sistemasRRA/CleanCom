import type { ImageURISource } from 'react-native';
import { getSession } from './client';
import { apiUrl } from '../config';

/**
 * An image of the API that needs the session (a profile photo, the chofer's photo): React Native's <Image> sends
 * the token in its headers. The version only changes the URL, so a new photo is not taken from the cache.
 */
export function authImage(path: string, version?: string | null): ImageURISource {
  const token = getSession()?.accessToken;
  return {
    uri: `${apiUrl()}${path}${version ? `?v=${encodeURIComponent(version)}` : ''}`,
    headers: token ? { Authorization: `Bearer ${token}` } : undefined,
  };
}
