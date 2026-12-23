import { useId, type InputHTMLAttributes, type Ref } from 'react';

export const REQUIRED = 'Bu alan zorunludur';

type Props = Omit<InputHTMLAttributes<HTMLInputElement>, 'id' | 'onChange'> & {
  label: string;
  value: string;
  onChange: (value: string) => void;
  ref: Ref<HTMLInputElement>;
  hint?: string;
  error?: string | undefined;
  /** The id of a message elsewhere on the page that is about this field too. */
  describedBy?: string | undefined;
};

/** A text field with its label, hint and error; a screen reader reads all of them with the field. */
export function Field({ label, onChange, hint, error, describedBy, ...input }: Props) {
  const id = useId();
  const description = [hint && `${id}-hint`, error && `${id}-error`, describedBy].filter(Boolean).join(' ');

  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <input
        {...input}
        id={id}
        aria-describedby={description || undefined}
        aria-invalid={error || describedBy ? true : undefined}
        onChange={(event) => onChange(event.target.value)}
      />
      {hint && <p id={`${id}-hint`}>{hint}</p>}
      {error && (
        <p id={`${id}-error`} className="error" role="alert">
          {error}
        </p>
      )}
    </div>
  );
}
