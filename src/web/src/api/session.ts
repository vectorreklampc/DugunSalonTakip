type Unreachable = 'serverUnreachable';

export type Session = { fullName: string };

const TIME_LIMIT_MS = 10_000;

/** Who is signed in. "signedOut" stands for every session that is missing or has ended. */
export const readSession = (): Promise<Session | 'passwordChangeRequired' | 'signedOut' | Unreachable> =>
  answerOf(
    (signal) => fetch('/api/session', { cache: 'no-store', signal }),
    (status, body) => {
      if (status === 200 && typeof body.fullName === 'string') return { fullName: body.fullName };
      if (status === 403 && body.error === 'passwordChangeRequired') return 'passwordChangeRequired';
      return status === 401 ? 'signedOut' : undefined;
    },
  );

export const signIn = (
  email: string,
  password: string,
): Promise<'signedIn' | 'passwordChangeRequired' | 'invalidCredentials' | 'tooManyAttempts' | Unreachable> =>
  answerOf(
    (signal) => fetch('/api/sign-in', { ...post({ email, password }), signal }),
    (status, body) => {
      if (status === 200 && body.passwordChangeRequired === false) return 'signedIn';
      if (status === 200 && body.passwordChangeRequired === true) return 'passwordChangeRequired';
      if (status === 401 && body.error === 'invalidCredentials') return 'invalidCredentials';
      return status === 429 ? 'tooManyAttempts' : undefined;
    },
  );

export type PasswordProblem = 'length' | 'common' | 'sameAsTemporary';

/** "notAllowed": there is no temporary password to replace; it may have been replaced already. */
export const setPassword = (
  newPassword: string,
): Promise<'saved' | PasswordProblem | 'signedOut' | 'notAllowed' | Unreachable> =>
  answerOf(
    (signal) => fetch('/api/password', { ...post({ newPassword }), signal }),
    (status, { error }) => {
      if (status === 204) return 'saved';
      if (status === 400 && (error === 'length' || error === 'common' || error === 'sameAsTemporary')) return error;
      if (status === 401) return 'signedOut';
      return status === 403 ? 'notAllowed' : undefined;
    },
  );

/** "signedOut": the session had ended before. */
export const signOut = (): Promise<'done' | 'signedOut' | Unreachable> =>
  answerOf(
    (signal) => fetch('/api/sign-out', { method: 'POST', signal }),
    (status) => {
      if (status === 204) return 'done';
      return status === 401 ? 'signedOut' : undefined;
    },
  );

const post = (body: object): RequestInit => ({
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify(body),
});

/** Anything but an answer of the contract, in time and with its body, means the server is unreachable. */
async function answerOf<Answer>(
  send: (signal: AbortSignal) => Promise<Response>,
  read: (status: number, body: Record<string, unknown>) => Answer | undefined,
): Promise<Answer | Unreachable> {
  const request = new AbortController();
  let timer: ReturnType<typeof setTimeout> | undefined;
  const timeLimit = new Promise<Unreachable>((resolve) => {
    timer = setTimeout(() => {
      resolve('serverUnreachable');
      request.abort();
    }, TIME_LIMIT_MS);
  });
  const answer = async () => {
    const response = await send(request.signal);
    const text = await response.text();
    const body = (text ? JSON.parse(text) : null) as Record<string, unknown> | null;
    return read(response.status, body ?? {}) ?? 'serverUnreachable';
  };

  try {
    return await Promise.race([answer(), timeLimit]);
  } catch {
    return 'serverUnreachable';
  } finally {
    clearTimeout(timer);
  }
}
