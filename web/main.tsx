import React from 'react';
import ReactDOM from 'react-dom/client';
import { HashRouter } from 'react-router-dom';
import App from './App';
import { AuthProvider } from './auth';
import { LanguageProvider } from './i18n';
import './styles.css';

/**
 * A tab that was open before a deploy holds the old bundle, and the files it asks for next are the
 * ones the deploy replaced. The browser fails to load the chunk and the page sits there with no
 * scripts and no way forward but a manual reload. Reloading once is the whole fix: the page comes
 * back on the bundle the server is now serving.
 */
window.addEventListener('vite:preloadError', () => {
  window.location.reload();
});

ReactDOM.createRoot(document.getElementById('root') as HTMLElement).render(
  <React.StrictMode>
    <LanguageProvider>
      <AuthProvider>
        <HashRouter>
          <App />
        </HashRouter>
      </AuthProvider>
    </LanguageProvider>
  </React.StrictMode>
);
