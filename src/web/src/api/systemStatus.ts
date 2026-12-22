export type SystemStatus = 'operational' | 'databaseUnreachable' | 'serverUnreachable';

/** Reading the body included: the result is on the screen before five seconds are over. */
const TIME_LIMIT_MS = 4_900;

/** Asks the server once. Anything but the two answers of the contract means the server is unreachable. */
export async function checkSystemStatus(): Promise<SystemStatus> {
  const request = new AbortController();
  let timer: ReturnType<typeof setTimeout> | undefined;
  const timeLimit = new Promise<SystemStatus>((resolve) => {
    timer = setTimeout(() => {
      resolve('serverUnreachable');
      request.abort();
    }, TIME_LIMIT_MS);
  });

  try {
    return await Promise.race([ask(request.signal), timeLimit]);
  } catch {
    return 'serverUnreachable';
  } finally {
    clearTimeout(timer);
  }
}

async function ask(signal: AbortSignal): Promise<SystemStatus> {
  const response = await fetch('/api/system-status', { cache: 'no-store', signal });
  if (response.status !== 200) {
    return 'serverUnreachable';
  }

  const body = (await response.json()) as { status?: unknown } | null;
  return body?.status === 'operational' || body?.status === 'databaseUnreachable' ? body.status : 'serverUnreachable';
}
