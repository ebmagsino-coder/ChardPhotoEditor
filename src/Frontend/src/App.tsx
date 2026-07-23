import { useState } from 'react';
import { AuthProvider, useAuth } from './state/authContext';
import { LoginPage } from './pages/LoginPage';
import { RegisterPage } from './pages/RegisterPage';
import { LibraryPage } from './pages/LibraryPage';
import { EditorPage } from './pages/EditorPage';
import { photos as photosApi } from './api/client';

type AppView = 'login' | 'register' | 'library' | 'editor';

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
        originalImageUrl={photosApi.thumbnail(editingPhotoId)}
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
      <AppContent />
    </AuthProvider>
  );
}
