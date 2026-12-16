import { TextField } from '@cleancom/mobile-shared';

export const PIN_LENGTH = 4;

/** Four hidden digits; calls `onComplete` as soon as the fourth is typed, no button needed. */
export function PinField({
  label,
  value,
  onChange,
  onComplete,
  autoFocus = true,
  hint,
}: {
  label: string;
  value: string;
  onChange: (pin: string) => void;
  onComplete?: (pin: string) => void;
  autoFocus?: boolean;
  hint?: string;
}) {
  return (
    <TextField
      autoFocus={autoFocus}
      secret
      label={label}
      placeholder="••••"
      keyboardType="number-pad"
      textContentType="oneTimeCode"
      autoComplete="off"
      maxLength={PIN_LENGTH}
      value={value}
      hint={hint}
      style={{ letterSpacing: 8 }}
      onChangeText={(t) => {
        const digits = t.replace(/\D/g, '').slice(0, PIN_LENGTH);
        onChange(digits);
        if (digits.length === PIN_LENGTH) onComplete?.(digits);
      }}
    />
  );
}
