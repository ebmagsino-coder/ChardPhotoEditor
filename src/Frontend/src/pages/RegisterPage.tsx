import { useState } from 'react';
import { useAuth } from '../state/authContext';

export function RegisterPage({ onSwitchToLogin }: { onSwitchToLogin: () => void }) {
  const { register, error } = useAuth();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [success, setSuccess] = useState(false);
  const [loading, setLoading] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    try {
      await register(email, password);
      setSuccess(true);
    } catch { /* error shown via context */ }
    finally { setLoading(false); }
  };

  if (success) {
    return (
      <div className="auth-page" data-testid="register-success">
        <h2>Account Created!</h2>
        <p>You can now <button onClick={onSwitchToLogin} data-testid="go-to-login">log in</button>.</p>
      </div>
    );
  }

  return (
    <div className="auth-page" data-testid="register-page">
      <h1>Create Account</h1>
      <form onSubmit={handleSubmit} data-testid="register-form">
        <input
          type="email" placeholder="Email" value={email}
          onChange={e => setEmail(e.target.value)} required
          data-testid="register-email-input"
        />
        <input
          type="password" placeholder="Password (min 8 chars)" value={password}
          onChange={e => setPassword(e.target.value)} required minLength={8}
          data-testid="register-password-input"
        />
        {error && <p className="error" data-testid="register-error">{error}</p>}
        <button type="submit" disabled={loading} data-testid="register-submit-button">
          {loading ? 'Creating...' : 'Register'}
        </button>
      </form>
      <p>Already have an account? <button onClick={onSwitchToLogin} data-testid="switch-to-login">Log In</button></p>
    </div>
  );
}
