import { type FormEvent, useState } from 'react';
import { useSession } from '../../../shared/session/Session';
import { Logo } from '../../../shared/components/Brand';
import { Field } from '../../../shared/components/Form';

/** The password form: alone after an initial or temporary password, or inside Mi perfil. */
export function PasswordForm({ required = false }: { required?: boolean }) {
  const { user, changePassword, logout } = useSession();
  const [current, setCurrent] = useState('');
  const [next, setNext] = useState('');
  const [confirmation, setConfirmation] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [done, setDone] = useState(false);
  const [busy, setBusy] = useState(false);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setError(null);
    setDone(false);
    if (next !== confirmation) {
      setError('La confirmación no coincide con la contraseña nueva.');
      return;
    }
    setBusy(true);
    try {
      await changePassword(current, next);
      setDone(true);
      setCurrent('');
      setNext('');
      setConfirmation('');
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <form onSubmit={submit} className="auth-form">
      {required && (
        <div>
          <Logo className="auth__logo" />
          <p className="muted">Hola, {user?.fullName}. Antes de continuar, cambia tu contraseña inicial.</p>
        </div>
      )}
      <Field label="Contraseña actual">
        <input type="password" autoComplete="current-password" value={current} onChange={(e) => setCurrent(e.target.value)} required />
      </Field>
      <Field label="Contraseña nueva" hint="Mínimo 8 caracteres.">
        <input type="password" autoComplete="new-password" minLength={8} value={next} onChange={(e) => setNext(e.target.value)} required />
      </Field>
      <Field label="Confirma la contraseña nueva">
        <input type="password" autoComplete="new-password" value={confirmation} onChange={(e) => setConfirmation(e.target.value)} required />
      </Field>
      {error && <div className="alert error">{error}</div>}
      {done && !required && <div className="alert success">Contraseña actualizada.</div>}
      <div className="actions">
        <button className="primary" disabled={busy}>
          {busy ? 'Guardando…' : 'Cambiar contraseña'}
        </button>
        {required && (
          <button type="button" className="link" onClick={() => void logout()}>
            Salir
          </button>
        )}
      </div>
    </form>
  );
}

/** Required after an initial or temporary password, before anything else. */
export function ChangePassword() {
  return (
    <main className="auth">
      <div className="card">
        <div className="card__body">
          <PasswordForm required />
        </div>
      </div>
    </main>
  );
}
