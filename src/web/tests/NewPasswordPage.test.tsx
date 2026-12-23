import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { expect, test, vi } from 'vitest';
import { App } from '../src/App';
import { NewPasswordPage } from '../src/NewPasswordPage';

const HINT = 'En az 12 karakter';
const GOOD = 'kendi parolam 1';
const never = () => new Promise<Response>(() => {});
const refuse = (error: string) => async () => Response.json({ error }, { status: 400 });
const bare = (status: number) => async () => new Response(null, { status });

function openPage(...answers: (() => Promise<Response>)[]) {
  const fetch = vi.fn((_address: string, _options?: RequestInit) => (answers.shift() ?? never)());
  vi.stubGlobal('fetch', fetch);
  const on = { onSaved: vi.fn(), onSessionEnded: vi.fn(), onSignedOut: vi.fn() };
  render(<NewPasswordPage {...on} />);
  return { fetch, ...on };
}

const password = () => screen.getByLabelText('Yeni parola');
const repeat = () => screen.getByLabelText('Yeni parola tekrarı');
const save = () => screen.getByRole('button', { name: 'Kaydet' });

async function fillAndSave(value = GOOD, repeated = value) {
  await userEvent.type(password(), value);
  await userEvent.type(repeat(), repeated);
  await userEvent.click(save());
}

test('offers both fields, the rule, save and sign-out', () => {
  openPage();

  expect(password()).toHaveAttribute('autocomplete', 'new-password');
  expect(repeat()).toHaveAttribute('autocomplete', 'new-password');
  expect(password()).toHaveAccessibleDescription(HINT);
  expect(save()).toBeInTheDocument();
  expect(screen.getByRole('button', { name: 'Çıkış yap' })).toBeInTheDocument();
});

test('names each empty field', async () => {
  const { fetch } = openPage();

  await userEvent.click(save());

  expect(password()).toHaveAccessibleDescription(`${HINT} Bu alan zorunludur`);
  expect(repeat()).toHaveAccessibleDescription('Bu alan zorunludur');
  expect(password()).toHaveFocus();
  expect(screen.getAllByRole('alert')).toHaveLength(2);
  expect(fetch).not.toHaveBeenCalled();
});

test('shows that it is saving and sends only once', async () => {
  const { fetch } = openPage(never);

  await fillAndSave();
  expect(screen.getByRole('status')).toHaveTextContent('Kaydediliyor…');

  await userEvent.click(save());
  await userEvent.type(repeat(), '{Enter}');
  expect(fetch).toHaveBeenCalledOnce();
});

test.each([
  ['11 characters', '🎉'.repeat(11)],
  ['129 characters', 'a'.repeat(129)],
])('refuses %s before asking the server', async (_name, value) => {
  const { fetch } = openPage();
  await userEvent.click(password());
  await userEvent.paste(value);
  await userEvent.click(repeat());
  await userEvent.paste(value);

  await userEvent.click(save());

  expect(password()).toHaveAccessibleDescription(`${HINT} Parola 12–128 karakter olmalı`);
  expect(password()).toHaveFocus();
  expect(fetch).not.toHaveBeenCalled();
});

test('accepts 128 characters that take two places each', async () => {
  const { onSaved } = openPage(bare(204));
  await userEvent.click(password());
  await userEvent.paste('🎉'.repeat(128));
  await userEvent.click(repeat());
  await userEvent.paste('🎉'.repeat(128));

  await userEvent.click(save());

  await vi.waitFor(() => expect(onSaved).toHaveBeenCalledOnce());
});

test('says when the repetition differs', async () => {
  const { fetch } = openPage();

  await fillAndSave(GOOD, 'kendi parolam 2');

  expect(repeat()).toHaveAccessibleDescription('Parolalar aynı değil');
  expect(repeat()).toHaveFocus();
  expect(fetch).not.toHaveBeenCalled();
});

test.each([
  ['length', 'Parola 12–128 karakter olmalı'],
  ['common', 'Bu parola çok yaygın, başka bir parola seçin'],
  ['sameAsTemporary', 'Yeni parola geçici paroladan farklı olmalı'],
])('shows why the server refused: %s', async (error, text) => {
  const { onSaved } = openPage(refuse(error));

  await fillAndSave();

  expect(await screen.findByRole('alert')).toHaveTextContent(text);
  expect(password()).toHaveAccessibleDescription(`${HINT} ${text}`);
  expect(password()).toBeInvalid();
  expect(password()).toHaveFocus();
  expect(onSaved).not.toHaveBeenCalled();
});

test('shows the server error and tries again', async () => {
  const { fetch, onSaved } = openPage(bare(500), bare(204));

  await fillAndSave();
  expect(await screen.findByRole('alert')).toHaveTextContent(/^Sunucuya ulaşılamıyor$/);
  await userEvent.click(screen.getByRole('button', { name: 'Tekrar dene' }));

  await vi.waitFor(() => expect(onSaved).toHaveBeenCalledOnce());
  expect(fetch.mock.calls[1]![1]!.body).toBe(JSON.stringify({ newPassword: GOOD }));
});

test('reports an ended session', async () => {
  const { onSessionEnded } = openPage(bare(401));

  await fillAndSave();

  await vi.waitFor(() => expect(onSessionEnded).toHaveBeenCalledOnce());
});

test('signs out without setting a password', async () => {
  const { fetch, onSignedOut } = openPage(bare(204));

  await userEvent.click(screen.getByRole('button', { name: 'Çıkış yap' }));

  await vi.waitFor(() => expect(onSignedOut).toHaveBeenCalledOnce());
  expect(fetch.mock.calls.map(([address]) => address)).toEqual(['/api/sign-out']);
});

// The answer to the first save was lost: the server has the password, and says 403 to the second one.
test('opens the home page when the password was already saved', async () => {
  const answers = [
    async () => Response.json({ error: 'passwordChangeRequired' }, { status: 403 }),
    bare(500),
    bare(403),
    async () => Response.json({ fullName: 'Ayşe Yılmaz' }),
  ];
  vi.stubGlobal('fetch', () => (answers.shift() ?? never)());
  render(<App />);
  await screen.findByLabelText('Yeni parola');

  await fillAndSave();
  await userEvent.click(await screen.findByRole('button', { name: 'Tekrar dene' }));

  expect(await screen.findByText('Ayşe Yılmaz')).toBeInTheDocument();
});
