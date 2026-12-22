import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './index.css';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <>
      <h1>Prose</h1>
      <p>A personal content management system.</p>
    </>
  </StrictMode>,
);
