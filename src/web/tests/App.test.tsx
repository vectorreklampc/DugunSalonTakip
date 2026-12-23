import { act, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { StrictMode } from 'react';
import { beforeEach, expect, test, vi } from 'vitest';
import { App } from '../src/App';

const NAME = 'Ayşe Yılmaz';
const ENDED = 'Oturumunuz sona erdi. Yeniden giriş yapın.';
const SERVER_ERROR = 'Sunucuya ulaşılamıyor';

type Answers = Record<string, (() => Promise<Response>)[]>;

const json = (body: unknown, status = 200) => async () => Response.json(body, { status });
const bare = (status: number) => async () => new Response(null, { status });
const never = () => new Promise<Response>(() => {});
const home = json({ fullName: NAME });

beforeEach(() => {
  localStorage.clear();
  window.history.replaceState(null, '', '/');
});

/** Each address gives its answers in turn; one without an answer never ends. */
function openApp(answers: Answers) {
  const fetch = vi.fn((address: string, _options?: RequestInit) => (answers[address]?.shift() ?? never)());
  vi.stubGlobal('fetch', fetch);
  const page = render(
    <StrictMode>
      <App />
    </StrictMode>,
  );
  return { fetch, reload: () => (page.unmount(), openApp(answers)) };
}

async function signIn() {
  await userEvent.type(await screen.findByLabelText('E-posta'), 'ayse@salon.example');
  await userEvent.type(screen.getByLabelText('Parola'), 'gizli parola 1{Enter}');
}

const heading = (name: string) => screen.findByRole('heading', { level: 1, name });

test('opens the sign-in page at the app address and links to the status page', async () => {
  openApp({ '/api/session': [bare(401)] });

  await heading('Giriş');
  expect(screen.getByLabelText('E-posta')).toBeInTheDocument();
  expect(screen.getByRole('link', { name: 'Sistem durumu' })).toHaveAttribute('href', '/sistem-durumu');
  expect(document.body).not.toHaveTextContent(ENDED);
  expect(document.title).toBe('Giriş · Düğün Salonu Takip');
});

test.each(['/sistem-durumu', '/sistem-durumu/'])('shows the status page without signing in: %s', async (address) => {
  window.history.replaceState(null, '', address);
  const { fetch } = openApp({ '/api/system-status': [json({ status: 'operational' })] });

  await screen.findByText('Sistem çalışıyor');

  expect(fetch.mock.calls.map(([called]) => called)).toEqual(['/api/system-status']);
  expect(document.title).toBe('Sistem durumu · Düğün Salonu Takip');
});

test('shows only the loading text until the session is known', async () => {
  const { fetch } = openApp({});

  expect(screen.getByRole('status')).toHaveTextContent('Yükleniyor…');
  expect(screen.queryByRole('button')).not.toBeInTheDocument();
  expect(screen.queryByRole('textbox')).not.toBeInTheDocument();
  expect(fetch).toHaveBeenCalledOnce();
});

test('shows the full name after sign-in', async () => {
  openApp({
    '/api/session': [bare(401), home],
    '/api/sign-in': [json({ passwordChangeRequired: false })],
  });

  await signIn();

  expect(await screen.findByText(NAME)).toBeInTheDocument();
  expect(screen.getByRole('button', { name: 'Çıkış yap' })).toBeInTheDocument();
  // The form with the focus is gone: the keyboard user goes on from the top of the new screen.
  expect(await heading('Ana ekran')).toHaveFocus();
  expect(document.title).toBe('Ana ekran · Düğün Salonu Takip');
});

test('opens the home page at once with an open session', async () => {
  openApp({ '/api/session': [home] });

  expect(await screen.findByText(NAME)).toBeInTheDocument();
});

test('asks for a new password after a sign-in with a temporary one', async () => {
  openApp({
    '/api/session': [bare(401), home],
    '/api/sign-in': [json({ passwordChangeRequired: true })],
    '/api/password': [bare(204)],
  });

  await signIn();
  expect(await heading('Yeni parola')).toHaveFocus();
  await userEvent.type(screen.getByLabelText('Yeni parola'), 'kendi parolam 1');
  await userEvent.type(screen.getByLabelText('Yeni parola tekrarı'), 'kendi parolam 1{Enter}');

  expect(await screen.findByText(NAME)).toBeInTheDocument();
});

test('returns to the sign-in page after sign-out, without the ended message', async () => {
  const { reload } = openApp({
    '/api/session': [bare(401), home, bare(401)],
    '/api/sign-in': [json({ passwordChangeRequired: false })],
    '/api/sign-out': [bare(204)],
  });
  await signIn();

  await userEvent.click(await screen.findByRole('button', { name: 'Çıkış yap' }));
  expect(await heading('Giriş')).toHaveFocus();
  expect(screen.queryByRole('alert')).not.toBeInTheDocument();

  reload();
  await screen.findByLabelText('E-posta');
  expect(screen.queryByRole('alert')).not.toBeInTheDocument();
});

test('tells that the session has ended', async () => {
  const { reload } = openApp({
    '/api/session': [bare(401), home, bare(401)],
    '/api/sign-in': [json({ passwordChangeRequired: false })],
  });
  await signIn();
  await screen.findByText(NAME);

  reload();

  expect(await screen.findByRole('alert')).toHaveTextContent(ENDED);
  expect(JSON.stringify({ ...localStorage })).not.toMatch(/ayse|yılmaz|parola/i);
});

test('tells that the session has ended when signing out is too late', async () => {
  openApp({
    '/api/session': [bare(401), home],
    '/api/sign-in': [json({ passwordChangeRequired: false })],
    '/api/sign-out': [bare(401)],
  });
  await signIn();

  await userEvent.click(await screen.findByRole('button', { name: 'Çıkış yap' }));

  expect(await screen.findByRole('alert')).toHaveTextContent(ENDED);
});

test('shows the server error while loading and tries again', async () => {
  openApp({ '/api/session': [bare(500), home] });
  expect(await screen.findByRole('alert')).toHaveTextContent(SERVER_ERROR);

  await userEvent.click(screen.getByRole('button', { name: 'Tekrar dene' }));

  expect(await screen.findByText(NAME)).toBeInTheDocument();
  expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  expect(await heading('Ana ekran')).toHaveFocus();
});

test('shows the server error after ten seconds without an answer', async () => {
  vi.useFakeTimers();
  openApp({});

  await act(() => vi.advanceTimersByTimeAsync(9_900));
  expect(screen.getByRole('status')).toHaveTextContent('Yükleniyor…');
  await act(() => vi.advanceTimersByTimeAsync(100));
  expect(screen.getByRole('alert')).toHaveTextContent(SERVER_ERROR);
});

test('shows the server error when signing out fails and tries again', async () => {
  const { fetch } = openApp({ '/api/session': [home], '/api/sign-out': [bare(500), bare(204)] });

  await userEvent.click(await screen.findByRole('button', { name: 'Çıkış yap' }));
  expect(await screen.findByRole('alert')).toHaveTextContent(SERVER_ERROR);
  expect(screen.getByText(NAME)).toBeInTheDocument();
  await userEvent.click(screen.getByRole('button', { name: 'Tekrar dene' }));

  await heading('Giriş');
  expect(fetch.mock.calls.filter(([address]) => address === '/api/sign-out')).toHaveLength(2);
});

test('works when the browser stores nothing', async () => {
  vi.stubGlobal('localStorage', {
    getItem: () => {
      throw new DOMException('denied', 'SecurityError');
    },
    setItem: () => {
      throw new DOMException('denied', 'SecurityError');
    },
  });
  openApp({
    '/api/session': [bare(401), home],
    '/api/sign-in': [json({ passwordChangeRequired: false })],
  });

  await signIn();

  expect(await screen.findByText(NAME)).toBeInTheDocument();
});
