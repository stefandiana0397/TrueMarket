import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';

export default function Navbar() {
  const { username, logout } = useAuth();
  const navigate = useNavigate();

  return (
    <nav className="sticky top-0 z-50 border-b border-gray-100 bg-white/80 backdrop-blur-md">
      <div className="mx-auto flex max-w-5xl items-center justify-between px-4 py-3">
        <Link to="/orders" className="flex items-center gap-2 text-xl font-bold text-gray-900">
          <span className="text-2xl">🛍️</span>
          <span>
            True<span className="text-brand-500">Market</span>
          </span>
        </Link>

        <div className="flex items-center gap-3">
          <Link
            to="/stats"
            className="rounded-xl px-3 py-2 text-sm font-medium text-gray-600 transition hover:bg-gray-100"
          >
            📊 Stats
          </Link>
          <button onClick={() => navigate('/orders/new')} className="btn-primary">
            <span>+</span> New Order
          </button>

          <div className="flex items-center gap-2 rounded-xl border border-gray-200 px-3 py-2">
            <div className="flex h-7 w-7 items-center justify-center rounded-full bg-brand-500 text-xs font-bold text-white">
              {username?.[0]?.toUpperCase() ?? '?'}
            </div>
            <span className="text-sm font-medium text-gray-700">{username}</span>
            <button
              onClick={logout}
              className="ml-1 text-xs text-gray-400 transition hover:text-gray-700"
              title="Sign out"
            >
              ⎋
            </button>
          </div>
        </div>
      </div>
    </nav>
  );
}
