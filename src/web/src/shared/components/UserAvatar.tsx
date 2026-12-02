import { useQuery } from '@tanstack/react-query';
import { authApi } from '../api/authApi';
import { keys } from '../api/queryKeys';
import { useSession } from '../session/Session';

/** "Iván Hernández" → "IH". */
export function initials(name?: string | null) {
  const words = (name ?? '').trim().split(/\s+/).filter(Boolean);
  return ((words[0]?.[0] ?? '') + (words.length > 1 ? words[1][0] : '')).toUpperCase() || '?';
}

/**
 * The signed-in user's photo, or their initials without one. The photo is loaded once per version (a new photo
 * changes `photoVersion` in the session), so the menu and Mi perfil share it.
 */
export function UserAvatar({ size = 34, className = '' }: { size?: number; className?: string }) {
  const { user } = useSession();
  const version = user?.photoVersion ?? null;
  const photo = useQuery({
    queryKey: keys.profilePhoto(version),
    queryFn: async () => URL.createObjectURL(await authApi.photo()),
    enabled: !!version,
    staleTime: Infinity,
  });
  const url = version ? photo.data : undefined;

  return (
    <span className={`avatar ${className}`} style={{ width: size, height: size, fontSize: Math.round(size * 0.38) }} aria-hidden="true">
      {url ? <img src={url} alt="" /> : initials(user?.fullName)}
    </span>
  );
}
