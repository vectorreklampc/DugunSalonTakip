import { useCallback, useEffect, useRef, useState } from 'react';
import { readSession } from './api/session';
import { HomePage } from './HomePage';
import { NewPasswordPage } from './NewPasswordPage';
import { SignInPage } from './SignInPage';
import { SystemStatusPage } from './SystemStatusPage';

type View =
  | { name: 'loading' | 'serverUnreachable' | 'newPassword' }
  | { name: 'signIn'; sessionEnded: boolean }
  | { name: 'home'; fullName: string };

const TITLES: Record<View['name'], string> = {
  loading: 'Ana ekran',
  serverUnreachable: 'Ana ekran',
  home: 'Ana ekran',
  newPassword: 'Yeni parola',
  signIn: 'Giriş',
};

/** Every address but one is the app: there is no router. */
export function App() {
  return window.location.pathname.replace(/\/+$/, '') === '/sistem-durumu' ? <StatusScreen /> : <AccountScreens />;
}

function StatusScreen() {
  useDocumentTitle('Sistem durumu');
  return <SystemStatusPage />;
}

function AccountScreens() {
  const [view, setView] = useState<View>({ name: 'loading' });
  const loading = useRef(false);
  const heading = useRef<HTMLHeadingElement>(null);
  useDocumentTitle(TITLES[view.name]);

  const load = useCallback(async () => {
    if (loading.current) {
      return;
    }

    loading.current = true;
    setView({ name: 'loading' });
    const session = await readSession();
    loading.current = false;
    if (session === 'signedOut') {
      setView({ name: 'signIn', sessionEnded: signedInMark.isSet() });
    } else if (session === 'passwordChangeRequired') {
      setView({ name: 'newPassword' });
    } else if (session === 'serverUnreachable') {
      setView({ name: 'serverUnreachable' });
    } else {
      setView({ name: 'home', fullName: session.fullName });
    }
  }, []);

  // No cleanup: StrictMode runs the effect twice, and the request already running must still report.
  useEffect(() => {
    void load();
  }, [load]);

  /** After a user's action the screen changes under the keyboard; the heading, always there, takes the focus. */
  const leave = (next: () => void) => {
    heading.current?.focus();
    next();
  };

  const reload = () => leave(() => void load());
  const signedIn = (passwordChangeRequired: boolean) => {
    signedInMark.set();
    return passwordChangeRequired ? leave(() => setView({ name: 'newPassword' })) : reload();
  };
  const signedOut = () => {
    signedInMark.remove();
    leave(() => setView({ name: 'signIn', sessionEnded: false }));
  };
  const sessionEnded = () => leave(() => setView({ name: 'signIn', sessionEnded: signedInMark.isSet() }));

  return (
    <main>
      <h1 ref={heading} tabIndex={-1}>
        {TITLES[view.name]}
      </h1>
      {view.name === 'loading' && <p role="status">Yükleniyor…</p>}
      {view.name === 'serverUnreachable' && (
        <>
          <p className="error" role="alert">
            Sunucuya ulaşılamıyor
          </p>
          <button type="button" onClick={reload}>
            Tekrar dene
          </button>
        </>
      )}
      {view.name === 'signIn' && <SignInPage sessionEnded={view.sessionEnded} onSignedIn={signedIn} />}
      {view.name === 'newPassword' && (
        <NewPasswordPage onSaved={reload} onSignedOut={signedOut} onSessionEnded={sessionEnded} />
      )}
      {view.name === 'home' && (
        <HomePage fullName={view.fullName} onSignedOut={signedOut} onSessionEnded={sessionEnded} />
      )}
    </main>
  );
}

function useDocumentTitle(title: string) {
  useEffect(() => {
    document.title = `${title} · Düğün Salonu Takip`;
  }, [title]);
}

/**
 * Remembers in this browser that someone signed in and has not signed out, and nothing about who: with it, a missing
 * session is one that has ended. A browser that stores nothing only loses that message.
 */
const signedInMark = {
  key: 'signed-in',
  isSet: () => quietly(() => localStorage.getItem(signedInMark.key) !== null) ?? false,
  set: () => quietly(() => localStorage.setItem(signedInMark.key, '1')),
  remove: () => quietly(() => localStorage.removeItem(signedInMark.key)),
};

function quietly<Result>(use: () => Result): Result | undefined {
  try {
    return use();
  } catch {
    return undefined;
  }
}
