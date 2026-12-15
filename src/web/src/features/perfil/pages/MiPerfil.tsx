import { type FormEvent, useRef, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { keys } from '../../../shared/api/queryKeys';
import { useSave } from '../../../shared/hooks/useSave';
import { Field } from '../../../shared/components/Form';
import { PageHeader, QueryState } from '../../../shared/components/Page';
import { UserAvatar } from '../../../shared/components/UserAvatar';
import { PasswordForm } from '../../auth';
import { perfilApi } from '../services/perfilApi';
import { squarePhoto } from '../../../shared/utils/photo';
import type { Profile } from '../types/perfil';

// The menu (session) shows the name and the photo, so it is refreshed with the profile.
const refetch = [keys.profile, keys.me];

/** Mi perfil: the signed-in user's photo, data and password. The role and the user name are changed in Usuarios. */
export function MiPerfil() {
  const profile = useQuery({ queryKey: keys.profile, queryFn: perfilApi.get });

  return (
    <>
      <PageHeader title="Mi perfil" description="Tu foto y tus datos de contacto, y tu contraseña." />
      <QueryState loading={profile.isLoading} error={profile.error}>
        {profile.data && (
          <div className="perfil">
            <section className="card">
              <div className="card__header">
                <h2>Tus datos</h2>
              </div>
              <div className="card__body perfil__datos">
                <Photo profile={profile.data} />
                <DataForm key={profile.data.id} profile={profile.data} />
              </div>
            </section>
            <section className="card" id="contrasena">
              <div className="card__header">
                <h2>Contraseña</h2>
              </div>
              <div className="card__body">
                <PasswordForm />
              </div>
            </section>
          </div>
        )}
      </QueryState>
    </>
  );
}

function Photo({ profile }: { profile: Profile }) {
  const input = useRef<HTMLInputElement>(null);
  const [preparing, setPreparing] = useState(false);
  const [prepareError, setPrepareError] = useState<string | null>(null);
  const upload = useSave((data: FormData) => perfilApi.setPhoto(data), { refetch, message: 'Foto actualizada.' });
  const remove = useSave(() => perfilApi.removePhoto(), { refetch, message: 'Foto quitada.' });
  const busy = preparing || upload.isPending || remove.isPending;
  const error = prepareError ?? upload.error?.message ?? remove.error?.message;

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
      // The same file can be chosen again.
      if (input.current) input.current.value = '';
    }
  }

  return (
    <div className="perfil__foto">
      <UserAvatar size={112} />
      <div className="perfil__foto-text">
        <strong>{profile.fullName}</strong>
        <span className="muted">
          {profile.roleName} · {profile.userName}
        </span>
        <div className="actions">
          <button type="button" className="small" disabled={busy} onClick={() => input.current?.click()}>
            {preparing || upload.isPending ? 'Subiendo…' : profile.photoVersion ? 'Cambiar foto' : 'Subir foto'}
          </button>
          {profile.photoVersion && (
            <button type="button" className="small link danger-link" disabled={busy} onClick={() => remove.mutate(undefined)}>
              Quitar foto
            </button>
          )}
        </div>
        <small className="muted">JPG, PNG o WebP. Se recorta cuadrada al centro.</small>
        {error && <div className="alert error">{error}</div>}
      </div>
      <input ref={input} type="file" accept="image/jpeg,image/png,image/webp" hidden onChange={(e) => void choose(e.target.files?.[0])} />
    </div>
  );
}

function DataForm({ profile }: { profile: Profile }) {
  const [fullName, setFullName] = useState(profile.fullName);
  const [email, setEmail] = useState(profile.email ?? '');
  const [phone, setPhone] = useState(profile.phone ?? '');
  const save = useSave(perfilApi.update, { refetch, message: 'Datos guardados.' });
  const changed = fullName.trim() !== profile.fullName || email.trim() !== (profile.email ?? '') || phone.trim() !== (profile.phone ?? '');

  function submit(e: FormEvent) {
    e.preventDefault();
    save.mutate({ fullName, email: email.trim() || null, phone: phone.trim() || null });
  }

  return (
    <form onSubmit={submit} className="form-grid perfil__form">
      <Field label="Nombre completo" wide>
        <input value={fullName} onChange={(e) => setFullName(e.target.value)} maxLength={150} required autoComplete="name" />
      </Field>
      <Field label="Correo">
        <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} maxLength={256} autoComplete="email" />
      </Field>
      <Field label="Teléfono">
        <input type="tel" value={phone} onChange={(e) => setPhone(e.target.value)} maxLength={20} autoComplete="tel" />
      </Field>
      <Field label="Usuario" hint="Lo cambia Administración en Usuarios.">
        <input value={profile.userName} disabled />
      </Field>
      <Field label="Rol" hint="Lo cambia Administración en Usuarios.">
        <input value={profile.roleName} disabled />
      </Field>
      {save.error && <div className="alert error wide">{save.error.message}</div>}
      <div className="actions wide">
        <button className="primary" disabled={!changed || save.isPending}>
          {save.isPending ? 'Guardando…' : 'Guardar cambios'}
        </button>
      </div>
    </form>
  );
}
