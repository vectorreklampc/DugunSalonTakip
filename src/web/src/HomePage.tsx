import { useRef, useState } from 'react';
import { signOut } from './api/session';

type SignOutProps = {
  onSignedOut: () => void;
  onSessionEnded: () => void;
};

export function SignOut({ onSignedOut, onSessionEnded }: SignOutProps) {
  const [failed, setFailed] = useState(false);
  const sending = useRef(false);
  const button = useRef<HTMLButtonElement>(null);

  const leave = async () => {
    if (sending.current) {
      return;
    }

    // "Tekrar dene" is about to disappear when it was the one pressed.
    button.current?.focus();
    sending.current = true;
    setFailed(false);
    const result = await signOut();
    sending.current = false;
    if (result === 'done') {
      onSignedOut();
    } else if (result === 'signedOut') {
      onSessionEnded();
    } else {
      setFailed(true);
    }
  };

  return (
    <div className="sign-out">
      <button ref={button} type="button" onClick={() => void leave()}>
        Çıkış yap
      </button>
      {failed && (
        <>
          <p className="error" role="alert">
            Sunucuya ulaşılamıyor
          </p>
          <button type="button" onClick={() => void leave()}>
            Tekrar dene
          </button>
        </>
      )}
    </div>
  );
}

export function HomePage({ fullName, ...signOutProps }: SignOutProps & { fullName: string }) {
  return (
    <>
      <p>{fullName}</p>
      <SignOut {...signOutProps} />
    </>
  );
}
