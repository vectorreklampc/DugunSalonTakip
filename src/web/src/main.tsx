import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './styles.css';
import { SystemStatusPage } from './SystemStatusPage';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <SystemStatusPage />
  </StrictMode>,
);
