import { useState, useEffect } from 'react';
import { AuthProvider, useAuth } from './state/authContext';
import { LoginPage } from './pages/LoginPage';
import { RegisterPage } from './pages/RegisterPage';
import { LibraryPage } from './pages/LibraryPage';
import { EditorPage } from './pages/EditorPage';
import { photos as photosApi } from './api/client';

type AppView = 'login' | 'register' | 'library' | 'editor';

function DarkModeToggle() {
  const [dark, setDark] = useState(() => {
    const saved = localStorage.getItem('chard-dark-mode');
    return saved ? saved === 'true' : false; // default light to match existing CSS
  });

  useEffect(() => {
    document.documentElement.setAttribute('data-theme', dark ? 'dark' : 'light');
    localStorage.setItem('chard-dark-mode', String(dark));
  }, [dark]);

  return (
    <button className="dark-mode-toggle" onClick={() => setDark(d => !d)} data-testid="dark-mode-toggle" title="Toggle dark/light mode">
      {dark ? '☀️' : '🌙'}
    </button>
  );
}

function AppContent() {
  const { isAuthenticated, logout } = useAuth();
  const [view, setView] = useState<AppView>(isAuthenticated ? 'library' : 'login');
  const [editingPhotoId, setEditingPhotoId] = useState<string | null>(null);

  // Redirect to library once authenticated
  if (isAuthenticated && (view === 'login' || view === 'register')) {
    setView('library');
  }

  if (!isAuthenticated) {
    return view === 'register'
      ? <RegisterPage onSwitchToLogin={() => setView('login')} />
      : <LoginPage onSwitchToRegister={() => setView('register')} />;
  }

  if (view === 'editor' && editingPhotoId) {
    return (
      <EditorPage
        photoId={editingPhotoId}
        originalImageUrl={photosApi.original(editingPhotoId)}
        onBack={() => { setView('library'); setEditingPhotoId(null); }}
      />
    );
  }

  return (
    <div>
      <nav className="top-nav" data-testid="top-nav">
        <span>ChardPhotoEditor</span>
        <button onClick={logout} data-testid="logout-button">Logout</button>
      </nav>
      <LibraryPage onOpenEditor={(id) => { setEditingPhotoId(id); setView('editor'); }} />
    </div>
  );
}

export default function App() {
  return (
    <AuthProvider>
      <DarkModeToggle />
      <AppContent />
    </AuthProvider>
  );
}
