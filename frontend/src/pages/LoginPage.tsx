import { useState } from 'react';
import { useAuth } from '../auth/AuthContext';

export default function LoginPage() {
  const { login } = useAuth();
  const [username, setUsername] = useState('');

  function handleLogin() {
    login(username.trim() || 'demo');
  }

  return (
    <div className="flex min-h-screen flex-col items-center justify-center bg-gradient-to-br from-brand-50 via-white to-orange-50 px-4">
      <div className="w-full max-w-md text-center">
        <div className="mb-6 text-7xl">🛍️</div>
        <h1 className="text-4xl font-extrabold tracking-tight text-gray-900">
          True<span className="text-brand-500">Market</span>
        </h1>
        <p className="mt-3 text-lg text-gray-500">
          Shop smarter. Sell better.
        </p>

        <div className="mt-10 card p-8">
          <h2 className="text-xl font-bold text-gray-900">Welcome back</h2>
          <p className="mt-1.5 text-sm text-gray-500">
            Sign in to start shopping and track your orders.
          </p>

          <input
            type="text"
            placeholder="Username"
            value={username}
            onChange={(e) => setUsername(e.target.value)}
            onKeyDown={(e) => e.key === 'Enter' && handleLogin()}
            className="input mt-6"
          />

          <button onClick={handleLogin} className="btn-primary mt-3 w-full justify-center py-3 text-base">
            Sign in
          </button>

          <p className="mt-4 text-xs text-gray-400">
            Demo: type any username (or leave blank) and press Sign in
          </p>
        </div>

        <div className="mt-8 flex justify-center gap-8 text-sm text-gray-400">
          <span>🚀 Instant checkout</span>
          <span>💳 Secure payments</span>
          <span>📦 Fast shipping</span>
        </div>
      </div>
    </div>
  );
}
