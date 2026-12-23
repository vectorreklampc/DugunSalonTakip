import { expect, test, vi } from 'vitest';
import { readSession, setPassword, signIn, signOut } from '../src/api/session';

function serverAnswers(status: number, body: string | null = null) {
  const fetch = vi.fn(async (_address: string, _options?: RequestInit) => new Response(body, { status }));
  vi.stubGlobal('fetch', fetch);
  return fetch;
}

const calls: [name: string, call: () => Promise<unknown>][] = [
  ['readSession', () => readSession()],
  ['signIn', () => signIn('ayse@salon.example', 'gizli parola 1')],
  ['setPassword', () => setPassword('gizli parola 1')],
  ['signOut', () => signOut()],
];

test('sign-in sends the email and password and reads each answer', async () => {
  const fetch = serverAnswers(200, '{"passwordChangeRequired":false}');
  expect(await signIn('ayse@salon.example', 'gizli parola 1')).toBe('signedIn');
  expect(fetch).toHaveBeenCalledExactlyOnceWith(
    '/api/sign-in',
    expect.objectContaining({
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: '{"email":"ayse@salon.example","password":"gizli parola 1"}',
    }),
  );

  serverAnswers(200, '{"passwordChangeRequired":true}');
  expect(await signIn('a', 'b')).toBe('passwordChangeRequired');
  serverAnswers(401, '{"error":"invalidCredentials"}');
  expect(await signIn('a', 'b')).toBe('invalidCredentials');
  serverAnswers(429, '{"error":"tooManyAttempts"}');
  expect(await signIn('a', 'b')).toBe('tooManyAttempts');
});

test('session tells the name, the pending password change or that nobody is signed in', async () => {
  const fetch = serverAnswers(200, '{"fullName":"Ayşe Yılmaz"}');
  expect(await readSession()).toEqual({ fullName: 'Ayşe Yılmaz' });
  expect(fetch).toHaveBeenCalledExactlyOnceWith('/api/session', expect.objectContaining({ cache: 'no-store' }));

  serverAnswers(403, '{"error":"passwordChangeRequired"}');
  expect(await readSession()).toBe('passwordChangeRequired');
  serverAnswers(401);
  expect(await readSession()).toBe('signedOut');
});

test('new password reads each answer', async () => {
  const fetch = serverAnswers(204);
  expect(await setPassword('gizli parola 1')).toBe('saved');
  expect(fetch).toHaveBeenCalledExactlyOnceWith(
    '/api/password',
    expect.objectContaining({ method: 'POST', body: '{"newPassword":"gizli parola 1"}' }),
  );

  for (const error of ['length', 'common', 'sameAsTemporary']) {
    serverAnswers(400, JSON.stringify({ error }));
    expect(await setPassword('x')).toBe(error);
  }

  serverAnswers(401);
  expect(await setPassword('x')).toBe('signedOut');
  serverAnswers(403);
  expect(await setPassword('x')).toBe('notAllowed');
});

test('sign-out reads each answer', async () => {
  const fetch = serverAnswers(204);
  expect(await signOut()).toBe('done');
  expect(fetch).toHaveBeenCalledExactlyOnceWith('/api/sign-out', expect.objectContaining({ method: 'POST' }));

  serverAnswers(401);
  expect(await signOut()).toBe('signedOut');
});

test.each(calls)('%s treats a failure or an unexpected answer as server unreachable', async (_name, call) => {
  vi.stubGlobal('fetch', async () => {
    throw new TypeError('Failed to fetch');
  });
  expect(await call()).toBe('serverUnreachable');

  const answers: [status: number, body?: string][] = [
    [500],
    [200],
    [200, 'null'],
    [200, '{}'],
    [200, '{"fullName":7,"passwordChangeRequired":"no"}'],
    [200, '<!doctype html><title>Giriş</title>'],
    [400, '{"error":"other"}'],
    [404],
  ];
  for (const [status, body] of answers) {
    serverAnswers(status, body ?? null);
    expect(await call(), `${status} ${body}`).toBe('serverUnreachable');
  }
});

test.each(calls)('%s gives up after ten seconds', async (_name, call) => {
  for (const hang of [
    () => new Promise<Response>(() => {}),
    async () => new Response(new ReadableStream(), { status: 200 }),
  ]) {
    vi.useFakeTimers();
    vi.stubGlobal('fetch', hang);
    const result = vi.fn();
    void call().then(result);

    await vi.advanceTimersByTimeAsync(9_900);
    expect(result).not.toHaveBeenCalled();
    await vi.advanceTimersByTimeAsync(100);
    expect(result).toHaveBeenCalledExactlyOnceWith('serverUnreachable');
  }
});
