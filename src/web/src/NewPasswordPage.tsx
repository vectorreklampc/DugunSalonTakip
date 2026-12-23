import { useRef, useState, type FormEvent } from 'react';
import { setPassword as savePassword, type PasswordProblem } from './api/session';
import { Field, REQUIRED } from './Field';
import { SignOut } from './HomePage';

const PROBLEMS: Record<PasswordProblem, string> = {
  length: 'Parola 12–128 karakter olmalı',
  common: 'Bu parola çok yaygın, başka bir parola seçin',
  sameAsTemporary: 'Yeni parola geçici paroladan farklı olmalı',
};

type Errors = { password?: string; repeat?: string };

type Props = {
  /** Saved now, or by an earlier request whose answer was lost: the session tells which screen comes next. */
  onSaved: () => void;
  onSignedOut: () => void;
  onSessionEnded: () => void;
};

/** Counted as the server counts: characters, however the keyboard composes them. */
const lengthOf = (password: string) => [...password.normalize('NFC')].length;

function check(password: string, repeat: string): Errors {
  if (password === '' || repeat === '') {
    return { ...(password === '' && { password: REQUIRED }), ...(repeat === '' && { repeat: REQUIRED }) };
  }

  if (lengthOf(password) < 12 || lengthOf(password) > 128) {
    return { password: PROBLEMS.length };
  }

  return password.normalize('NFC') === repeat.normalize('NFC') ? {} : { repeat: 'Parolalar aynı değil' };
}

export function NewPasswordPage({ onSaved, onSignedOut, onSessionEnded }: Props) {
  const [password, setPassword] = useState('');
  const [repeat, setRepeat] = useState('');
  const [errors, setErrors] = useState<Errors>({});
  const [failed, setFailed] = useState(false);
  const [sending, setSending] = useState(false);
  const passwordField = useRef<HTMLInputElement>(null);
  const repeatField = useRef<HTMLInputElement>(null);
  const button = useRef<HTMLButtonElement>(null);

  const refuse = (found: Errors) => {
    setErrors(found);
    (found.password ? passwordField : repeatField).current?.focus();
  };

  const save = async () => {
    if (sending) {
      return;
    }

    setFailed(false);
    setErrors({});
    const found = check(password, repeat);
    if (found.password || found.repeat) {
      refuse(found);
      return;
    }

    setSending(true);
    const result = await savePassword(password);
    setSending(false);
    switch (result) {
      case 'saved':
      case 'notAllowed':
        return onSaved();
      case 'signedOut':
        return onSessionEnded();
      case 'serverUnreachable':
        return setFailed(true);
      default:
        return refuse({ password: PROBLEMS[result] });
    }
  };

  const submit = (event: FormEvent) => {
    event.preventDefault();
    void save();
  };

  const retry = () => {
    // The pressed button is about to disappear.
    button.current?.focus();
    void save();
  };

  return (
    <>
      {failed && (
        <>
          <p className="error" role="alert">
            Sunucuya ulaşılamıyor
          </p>
          <button type="button" onClick={retry}>
            Tekrar dene
          </button>
        </>
      )}
      <form noValidate onSubmit={submit}>
        <Field
          ref={passwordField}
          label="Yeni parola"
          type="password"
          autoComplete="new-password"
          hint="En az 12 karakter"
          value={password}
          onChange={setPassword}
          error={errors.password}
        />
        <Field
          ref={repeatField}
          label="Yeni parola tekrarı"
          type="password"
          autoComplete="new-password"
          value={repeat}
          onChange={setRepeat}
          error={errors.repeat}
        />
        <button ref={button} type="submit" aria-disabled={sending}>
          Kaydet
        </button>
        <p role="status">{sending && 'Kaydediliyor…'}</p>
      </form>
      <SignOut onSignedOut={onSignedOut} onSessionEnded={onSessionEnded} />
    </>
  );
}
