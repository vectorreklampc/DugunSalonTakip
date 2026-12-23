import { act, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { expect, test, vi } from 'vitest';
import { SignInPage } from '../src/SignInPage';

const REQUIRED = 'Bu alan zorunludur';
const never = () => new Promise<Response>(() => {});
const answer = (status: number, body: unknown) => async () => Response.json(body, { status });

/** Each sign-in takes the next answer; one without an answer never ends. */
function openPage(...answers: (() => Promise<Response>)[]) {
  const fetch = vi.fn((_address: string, _options?: RequestInit) => (answers.shift() ?? never)());
  vi.stubGlobal('fetch', fetch);
  const onSignedIn = vi.fn();
  render(<SignInPage sessionEnded={false} onSignedIn={onSignedIn} />);
  return { fetch, onSignedIn };
}

const email = () => screen.getByLabelText('E-posta');
const password = () => screen.getByLabelText('Parola');
const submit = () => screen.getByRole('button', { name: 'Giriş yap' });

async function fillAndSubmit() {
  await userEvent.type(email(), 'ayse@salon.example');
  await userEvent.type(password(), 'gizli parola 1');
  await userEvent.click(submit());
}

test('offers email, password, sign-in and the system status', () => {
  openPage();

  expect(email()).toHaveAttribute('autocomplete', 'username');
  expect(password()).toHaveAttribute('autocomplete', 'current-password');
  expect(password()).toHaveAttribute('type', 'password');
  expect(submit()).toBeInTheDocument();
  expect(screen.getByRole('link', { name: 'Sistem durumu' })).toHaveAttribute('href', '/sistem-durumu');
  expect(screen.queryByRole('alert')).not.toBeInTheDocument();
});

test('names each empty field and does not try to sign in', async () => {
  const { fetch } = openPage();

  await userEvent.click(submit());

  expect(email()).toHaveAccessibleDescription(REQUIRED);
  expect(password()).toHaveAccessibleDescription(REQUIRED);
  expect(email()).toBeInvalid();
  expect(email()).toHaveFocus();
  expect(screen.getAllByRole('alert')).toHaveLength(2);

  await userEvent.type(email(), 'ayse@salon.example');
  await userEvent.click(submit());

  expect(email()).toBeValid();
  expect(email()).not.toHaveAccessibleDescription();
  expect(password()).toHaveAccessibleDescription(REQUIRED);
  expect(password()).toHaveFocus();
  expect(fetch).not.toHaveBeenCalled();
});

test('shows that it is signing in and sends only once', async () => {
  const { fetch } = openPage(never);

  await fillAndSubmit();
  expect(screen.getByRole('status')).toHaveTextContent('Giriş yapılıyor…');

  await userEvent.click(submit());
  await userEvent.type(password(), '{Enter}');
  expect(fetch).toHaveBeenCalledOnce();
});

test('shows one message for wrong credentials', async () => {
  const { onSignedIn } = openPage(answer(401, { error: 'invalidCredentials' }));

  await fillAndSubmit();

  expect(await screen.findByRole('alert')).toHaveTextContent(/^E-posta veya parola hatalı$/);
  // The message belongs to both fields: it does not tell which one is wrong.
  expect(email()).toHaveAccessibleDescription('E-posta veya parola hatalı');
  expect(password()).toHaveAccessibleDescription('E-posta veya parola hatalı');
  expect(email()).toHaveValue('ayse@salon.example');
  expect(screen.getByRole('status')).toBeEmptyDOMElement();
  expect(onSignedIn).not.toHaveBeenCalled();
});

test('shows the hold', async () => {
  openPage(answer(429, { error: 'tooManyAttempts' }));

  await fillAndSubmit();

  expect(await screen.findByRole('alert')).toHaveTextContent(
    /^Çok fazla hatalı deneme\. 15 dakika sonra yeniden deneyin\.$/,
  );
  expect(email()).toHaveAccessibleDescription('Çok fazla hatalı deneme. 15 dakika sonra yeniden deneyin.');
});

test('shows the server error, keeps the email and tries again', async () => {
  const { fetch, onSignedIn } = openPage(
    async () => new Response(null, { status: 500 }),
    answer(200, { passwordChangeRequired: false }),
  );

  await fillAndSubmit();
  expect(await screen.findByRole('alert')).toHaveTextContent(/^Sunucuya ulaşılamıyor$/);
  expect(email()).toHaveValue('ayse@salon.example');

  await userEvent.click(screen.getByRole('button', { name: 'Tekrar dene' }));

  await vi.waitFor(() => expect(onSignedIn).toHaveBeenCalledExactlyOnceWith(false));
  expect(fetch).toHaveBeenCalledTimes(2);
  expect(fetch.mock.calls[1]![1]!.body).toBe(fetch.mock.calls[0]![1]!.body);
  expect(screen.queryByRole('alert')).not.toBeInTheDocument();
});

test('says that the session has ended', () => {
  render(<SignInPage sessionEnded onSignedIn={() => {}} />);

  expect(screen.getByRole('alert')).toHaveTextContent(/^Oturumunuz sona erdi\. Yeniden giriş yapın\.$/);
});

test('works with the keyboard alone and takes a pasted password', async () => {
  const { fetch, onSignedIn } = openPage(answer(200, { passwordChangeRequired: true }));

  await userEvent.tab();
  expect(email()).toHaveFocus();
  await userEvent.keyboard('ayse@salon.example');
  await userEvent.tab();
  expect(password()).toHaveFocus();
  await userEvent.paste('gizli parola 1');
  await userEvent.tab();
  expect(submit()).toHaveFocus();
  await userEvent.tab();
  expect(screen.getByRole('link', { name: 'Sistem durumu' })).toHaveFocus();
  await userEvent.tab({ shift: true });
  await userEvent.keyboard('{Enter}');

  await act(async () => {});
  expect(onSignedIn).toHaveBeenCalledExactlyOnceWith(true);
  expect(fetch.mock.calls[0]![1]!.body).toBe('{"email":"ayse@salon.example","password":"gizli parola 1"}');
});
