import { expect, test, vi } from 'vitest';
import { checkSystemStatus } from '../src/api/systemStatus';

function serverAnswers(body: string, status = 200) {
  const fetch = vi.fn(async (_address: string, _options?: RequestInit) => new Response(body, { status }));
  vi.stubGlobal('fetch', fetch);
  return fetch;
}

test('reports what the server says about the database', async () => {
  serverAnswers('{"status":"operational"}');
  expect(await checkSystemStatus()).toBe('operational');

  serverAnswers('{"status":"databaseUnreachable"}');
  expect(await checkSystemStatus()).toBe('databaseUnreachable');
});

test('asks the api without using a stored answer', async () => {
  const fetch = serverAnswers('{"status":"operational"}');

  await checkSystemStatus();

  expect(fetch).toHaveBeenCalledExactlyOnceWith(
    '/api/system-status',
    expect.objectContaining({ cache: 'no-store' }),
  );
});

test('treats a network failure as server unreachable', async () => {
  vi.stubGlobal('fetch', async () => {
    throw new TypeError('Failed to fetch');
  });

  expect(await checkSystemStatus()).toBe('serverUnreachable');
});

test('treats unexpected or malformed answers as server unreachable', async () => {
  const answers: [body: string, status?: number][] = [
    ['{"status":"operational"}', 500],
    ['{"status":"operational"}', 401],
    ['{"status":"operational"}', 201],
    ['<!doctype html><title>Sistem</title>'],
    ['{"status":"operational"'],
    ['{"status":"serverUnreachable"}'],
    ['{"status":"fine"}'],
    ['{"status":["operational"]}'],
    ['{}'],
    ['null'],
    ['"operational"'],
    [''],
  ];

  for (const [body, status] of answers) {
    serverAnswers(body, status);
    expect(await checkSystemStatus(), `${status ?? 200} ${body}`).toBe('serverUnreachable');
  }
});
