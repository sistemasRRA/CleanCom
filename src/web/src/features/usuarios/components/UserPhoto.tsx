import { useRef, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import type { User } from '../types/users';
import { keys } from '../../../shared/api/queryKeys';
import { useSave } from '../../../shared/hooks/useSave';
import { initials } from '../../../shared/components/UserAvatar';
import { squarePhoto } from '../../../shared/utils/photo';
import { usuariosApi } from '../services/usuariosApi';

/**
 * The photo of a user, put or removed by the office. The chofer's photo is the one the invitado sees when the chofer
 * goes on the way; the chofer can also change it from the app.
 */
export function UserPhoto({ user }: { user: User }) {
  const input = useRef<HTMLInputElement>(null);
  // The dialog keeps the user it opened with, so the version follows the answers of upload and remove.
  const [version, setVersion] = useState(user.photoVersion ?? null);
  const [preparing, setPreparing] = useState(false);
  const [prepareError, setPrepareError] = useState<string | null>(null);
  const photo = useQuery({
    queryKey: keys.userPhoto(user.id, version),
    queryFn: async () => URL.createObjectURL(await usuariosApi.photo(user.id)),
    enabled: !!version,
    staleTime: Infinity,
  });
  const upload = useSave((data: FormData) => usuariosApi.setPhoto(user.id, data), {
    refetch: [keys.users],
    message: 'Foto actualizada.',
    onDone: (saved) => setVersion(saved.photoVersion ?? null),
  });
  const remove = useSave(() => usuariosApi.removePhoto(user.id), {
    refetch: [keys.users],
    message: 'Foto quitada.',
    onDone: () => setVersion(null),
  });
  const busy = preparing || upload.isPending || remove.isPending;
  const error = prepareError ?? upload.error?.message ?? remove.error?.message;
  const url = version ? photo.data : undefined;

  async function choose(file: File | undefined) {
    if (!file) return;
    setPrepareError(null);
    setPreparing(true);
    try {
      const data = new FormData();
      data.append('file', await squarePhoto(file), 'foto.jpg');
      upload.mutate(data);
    } catch (e) {
      setPrepareError((e as Error).message);
    } finally {
      setPreparing(false);
      if (input.current) input.current.value = '';
    }
  }

  return (
    <div className="user-photo">
      <span className="avatar" style={{ width: 72, height: 72, fontSize: 27 }} aria-hidden="true">
        {url ? <img src={url} alt="" /> : initials(user.fullName)}
      </span>
      <div className="user-photo__text">
        <div className="actions">
          <button type="button" className="small" disabled={busy} onClick={() => input.current?.click()}>
            {preparing || upload.isPending ? 'Subiendo…' : version ? 'Cambiar foto' : 'Subir foto'}
          </button>
          {version && (
            <button type="button" className="small link danger-link" disabled={busy} onClick={() => remove.mutate(undefined)}>
              Quitar foto
            </button>
          )}
        </div>
        <small className="muted">
          {user.role === 'Chofer'
            ? 'El invitado la ve cuando el chofer va en camino. El chofer también la puede cambiar desde su app.'
            : 'JPG, PNG o WebP. Se recorta cuadrada al centro.'}
        </small>
        {error && <div className="alert error">{error}</div>}
      </div>
      <input ref={input} type="file" accept="image/jpeg,image/png,image/webp" hidden onChange={(e) => void choose(e.target.files?.[0])} />
    </div>
  );
}
