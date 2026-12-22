import { useState } from 'react';
import type { User } from '../types/users';
import { useSave } from '../../../shared/hooks/useSave';
import { useNotify } from '../../../shared/components/Toasts';
import '../../../shared/api/client';
import { keys } from '../../../shared/api/queryKeys';
import { Dialog } from '../../../shared/components/Dialog';
import { Field } from '../../../shared/components/Form';
import { usuariosApi } from '../services/usuariosApi';

export function ResetPassword({ user, onClose }: { user: User; onClose: () => void }) {
  const [temporary, setTemporary] = useState('');
  const notify = useNotify();
  const save = useSave(() => usuariosApi.resetPassword(user.id, { temporaryPassword: temporary }), {
    refetch: [keys.users],
    // Whether it went out by email, or the office has to share it.
    onDone: (sent) => {
      notify(`Contraseña restablecida. ${sent.message}`);
      onClose();
    },
  });
  return (
    <Dialog
      title={`Restablecer contraseña · ${user.userName}`}
      onClose={onClose}
      onSubmit={() => save.mutate(undefined)}
      busy={save.isPending}
      error={save.error}
      submitText="Restablecer"
    >
      <Field label="Contraseña temporal" hint="Mínimo 8 caracteres. Si tiene correo, se la enviamos; si no, compártela. Deberá cambiarla al entrar.">
        <input
          autoFocus
          type="text"
          autoComplete="new-password"
          minLength={8}
          value={temporary}
          onChange={(e) => setTemporary(e.target.value)}
          required
        />
      </Field>
    </Dialog>
  );
}
