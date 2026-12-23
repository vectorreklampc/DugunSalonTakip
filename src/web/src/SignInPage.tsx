import { useId, useRef, useState, type FormEvent } from 'react';
import { signIn } from './api/session';
import { Field, REQUIRED } from './Field';

const MESSAGES = {
  sessionEnded: 'Oturumunuz sona erdi. Yeniden giriş yapın.',
  invalidCredentials: 'E-posta veya parola hatalı',
  tooManyAttempts: 'Çok fazla hatalı deneme. 15 dakika sonra yeniden deneyin.',
  serverUnreachable: 'Sunucuya ulaşılamıyor',
};

type Props = {
  sessionEnded: boolean;
  onSignedIn: (passwordChangeRequired: boolean) => void;
};

export function SignInPage({ sessionEnded, onSignedIn }: Props) {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [checked, setChecked] = useState(false);
  const [message, setMessage] = useState<keyof typeof MESSAGES | null>(sessionEnded ? 'sessionEnded' : null);
  const [sending, setSending] = useState(false);
  const messageId = useId();
  const emailField = useRef<HTMLInputElement>(null);
  const passwordField = useRef<HTMLInputElement>(null);
  const button = useRef<HTMLButtonElement>(null);

  const emailMissing = email.trim() === '';
  const passwordMissing = password === '';
  // These are about both fields together: the message must not tell which one is wrong.
  const aboutFields = message === 'invalidCredentials' || message === 'tooManyAttempts' ? messageId : undefined;

  const send = async () => {
    if (sending) {
      return;
    }

    setMessage(null);
    setChecked(true);
    if (emailMissing || passwordMissing) {
      (emailMissing ? emailField : passwordField).current?.focus();
      return;
    }

    setSending(true);
    const result = await signIn(email, password);
    setSending(false);
    if (result === 'signedIn' || result === 'passwordChangeRequired') {
      onSignedIn(result === 'passwordChangeRequired');
    } else {
      setMessage(result);
    }
  };

  const submit = (event: FormEvent) => {
    event.preventDefault();
    void send();
  };

  const retry = () => {
    // The pressed button is about to disappear.
    button.current?.focus();
    void send();
  };

  return (
    <>
      {message && (
        <p id={messageId} className="error" role="alert">
          {MESSAGES[message]}
        </p>
      )}
      {message === 'serverUnreachable' && (
        <button type="button" onClick={retry}>
          Tekrar dene
        </button>
      )}
      <form noValidate onSubmit={submit}>
        <Field
          ref={emailField}
          label="E-posta"
          // Not type="email": browsers rewrite its value, and the server decides what an email is.
          type="text"
          inputMode="email"
          autoComplete="username"
          autoCapitalize="none"
          spellCheck={false}
          value={email}
          onChange={setEmail}
          error={checked && emailMissing ? REQUIRED : undefined}
          describedBy={aboutFields}
        />
        <Field
          ref={passwordField}
          label="Parola"
          type="password"
          autoComplete="current-password"
          value={password}
          onChange={setPassword}
          error={checked && passwordMissing ? REQUIRED : undefined}
          describedBy={aboutFields}
        />
        <button ref={button} type="submit" aria-disabled={sending}>
          Giriş yap
        </button>
        <p role="status">{sending && 'Giriş yapılıyor…'}</p>
      </form>
      <p>
        <a href="/sistem-durumu">Sistem durumu</a>
      </p>
    </>
  );
}
