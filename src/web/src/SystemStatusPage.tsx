import { useCallback, useEffect, useRef, useState } from 'react';
import { checkSystemStatus, type SystemStatus } from './api/systemStatus';

const MESSAGES: Record<SystemStatus | 'checking', string> = {
  checking: 'Kontrol ediliyor…',
  operational: 'Sistem çalışıyor',
  databaseUnreachable: 'Veritabanına ulaşılamıyor',
  serverUnreachable: 'Sunucuya ulaşılamıyor',
};

export function SystemStatusPage() {
  const [status, setStatus] = useState<SystemStatus | 'checking'>('checking');
  const checking = useRef(false);
  const heading = useRef<HTMLHeadingElement>(null);

  const check = useCallback(async () => {
    if (checking.current) {
      return;
    }

    checking.current = true;
    setStatus('checking');
    const result = await checkSystemStatus();
    checking.current = false;
    setStatus(result);
  }, []);

  // No cleanup: StrictMode runs the effect twice, and the check already running must still report.
  useEffect(() => {
    void check();
  }, [check]);

  const retry = () => {
    // The button is about to disappear; without this the keyboard user would lose their place.
    heading.current?.focus();
    void check();
  };

  return (
    <main>
      <h1 ref={heading} tabIndex={-1}>
        Sistem durumu
      </h1>
      <p role="status">{MESSAGES[status]}</p>
      {(status === 'databaseUnreachable' || status === 'serverUnreachable') && (
        <button type="button" onClick={retry}>
          Tekrar dene
        </button>
      )}
    </main>
  );
}
