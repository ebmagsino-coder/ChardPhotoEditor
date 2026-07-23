import { useState } from 'react';
import { useAuth } from '../state/authContext';

export function LoginPage({ onSwitchToRegister }: { onSwitchToRegister: () => void }) {
  const { login, error } = useAuth();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [loading, setLoading] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    try {
      await login(email, password);
    } catch { /* error shown via context */ }
    finally { setLoading(false); }
  };

  return (
    <div className="auth-page" data-testid="login-page">
      <h1>ChardPhotoEditor</h1>
      <form onSubmit={handleSubmit} data-testid="login-form">
        <input
          type="email" placeholder="Email" value={email}
          onChange={e => setEmail(e.target.value)} required
          data-testid="login-email-input"
        />
        <input
          type="password" placeholder="Password" value={password}
          onChange={e => setPassword(e.target.value)} required minLength={8}
          data-testid="login-password-input"
        />
        {error && <p className="error" data-testid="login-error">{error}</p>}
        <button type="submit" disabled={loading} data-testid="login-submit-button">
          {loading ? 'Logging in...' : 'Log In'}
        </button>
      </form>
      <p>Don't have an account? <button onClick={onSwitchToRegister} data-testid="switch-to-register">Register</button></p>
    </div>
  );
}
