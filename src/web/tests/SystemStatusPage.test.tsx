import { act, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { StrictMode } from 'react';
import { expect, test, vi } from 'vitest';
import { SystemStatusPage } from '../src/SystemStatusPage';

const CHECKING = 'Kontrol ediliyor…';
const OPERATIONAL = 'Sistem çalışıyor';
const DATABASE_ERROR = 'Veritabanına ulaşılamıyor';
const SERVER_ERROR = 'Sunucuya ulaşılamıyor';

const answer = (status: string) => async () => Response.json({ status });
const fail = async () => {
  throw new TypeError('Failed to fetch');
};
const never = () => new Promise<Response>(() => {});

/** Each check takes the next answer; a check without one never ends. */
function serverAnswers(...answers: (() => Promise<Response>)[]) {
  const fetch = vi.fn(() => (answers.shift() ?? never)());
  vi.stubGlobal('fetch', fetch);
  return fetch;
}

const openPage = () =>
  render(
    <StrictMode>
      <SystemStatusPage />
    </StrictMode>,
  );

const retryButton = () => screen.queryByRole('button', { name: 'Tekrar dene' });

function expectOnly(text: string) {
  const others = [CHECKING, OPERATIONAL, DATABASE_ERROR, SERVER_ERROR].filter((other) => other !== text);
  expect(screen.getByRole('status')).toHaveTextContent(text);
  for (const other of others) {
    expect(document.body).not.toHaveTextContent(other);
  }
}

test('shows the operational result without user action', async () => {
  serverAnswers(answer('operational'));
  openPage();

  await screen.findByText(OPERATIONAL);

  expectOnly(OPERATIONAL);
  expect(retryButton()).not.toBeInTheDocument();
});

test('shows only the checking text while a check runs', async () => {
  const fetch = serverAnswers(never);
  openPage();

  await vi.waitFor(() => expect(fetch).toHaveBeenCalledOnce());

  expectOnly(CHECKING);
  expect(retryButton()).not.toBeInTheDocument();
});

test('shows the database error with retry', async () => {
  serverAnswers(answer('databaseUnreachable'));
  openPage();

  await screen.findByText(DATABASE_ERROR);

  expectOnly(DATABASE_ERROR);
  expect(retryButton()).toBeInTheDocument();
});

test.each([
  ['the answer', never],
  ['the body', async () => new Response(new ReadableStream())],
])('shows the server error within five seconds when nothing answers: %s hangs', async (_part, hang) => {
  vi.useFakeTimers();
  serverAnswers(hang);
  openPage();

  await act(() => vi.advanceTimersByTimeAsync(4_800));
  expectOnly(CHECKING);

  await act(() => vi.advanceTimersByTimeAsync(199));
  expectOnly(SERVER_ERROR);
  expect(retryButton()).toBeInTheDocument();
});

test('retry shows checking and then the new result', async () => {
  let finish = (_response: Response) => {};
  serverAnswers(answer('databaseUnreachable'), () => new Promise((resolve) => (finish = resolve)));
  openPage();
  await screen.findByText(DATABASE_ERROR);

  await userEvent.click(retryButton()!);

  expectOnly(CHECKING);
  expect(retryButton()).not.toBeInTheDocument();

  await act(async () => finish(Response.json({ status: 'operational' })));

  await screen.findByText(OPERATIONAL);
  expectOnly(OPERATIONAL);
  expect(retryButton()).not.toBeInTheDocument();
});

test('starts no check without a button press', async () => {
  vi.useFakeTimers();
  const fetch = serverAnswers(fail);
  openPage();
  await act(() => vi.advanceTimersByTimeAsync(0));
  expectOnly(SERVER_ERROR);

  await act(async () => {
    window.dispatchEvent(new Event('focus'));
    window.dispatchEvent(new Event('online'));
    document.dispatchEvent(new Event('visibilitychange'));
    await vi.advanceTimersByTimeAsync(60_000);
  });

  expect(fetch).toHaveBeenCalledOnce();
  expectOnly(SERVER_ERROR);
});

test('announces every state in one live region', async () => {
  serverAnswers(answer('databaseUnreachable'), fail, answer('operational'));
  openPage();
  const region = screen.getByRole('status');
  expect(region).toHaveTextContent(CHECKING);

  await vi.waitFor(() => expect(region).toHaveTextContent(DATABASE_ERROR));
  await userEvent.click(retryButton()!);
  await vi.waitFor(() => expect(region).toHaveTextContent(SERVER_ERROR));
  await userEvent.click(retryButton()!);
  await vi.waitFor(() => expect(region).toHaveTextContent(OPERATIONAL));

  expect(screen.getByRole('status')).toBe(region);
});

test('retry is reachable and runs with the keyboard', async () => {
  const fetch = serverAnswers(answer('databaseUnreachable'));
  openPage();
  await screen.findByText(DATABASE_ERROR);

  await userEvent.tab();
  expect(retryButton()).toHaveFocus();
  await userEvent.keyboard('{Enter}');

  expect(fetch).toHaveBeenCalledTimes(2);
  expectOnly(CHECKING);
  expect(screen.getByRole('heading', { level: 1 })).toHaveFocus();
});
