import { Navigate, Route, Routes } from 'react-router-dom';
import { useAuth } from './auth/AuthContext';
import Navbar from './components/Navbar';
import LoginPage from './pages/LoginPage';
import OrdersPage from './pages/OrdersPage';
import CreateOrderPage from './pages/CreateOrderPage';
import OrderDetailPage from './pages/OrderDetailPage';
import StatsPage from './pages/StatsPage';

function ProtectedLayout({ children }: { children: React.ReactNode }) {
  const { isAuthenticated } = useAuth();

  if (!isAuthenticated) {
    return <Navigate to="/" replace />;
  }

  return (
    <>
      <Navbar />
      {children}
    </>
  );
}

export default function App() {
  const { isAuthenticated } = useAuth();

  return (
    <Routes>
      <Route
        path="/"
        element={isAuthenticated ? <Navigate to="/orders" replace /> : <LoginPage />}
      />
      <Route
        path="/orders"
        element={
          <ProtectedLayout>
            <OrdersPage />
          </ProtectedLayout>
        }
      />
      <Route
        path="/orders/new"
        element={
          <ProtectedLayout>
            <CreateOrderPage />
          </ProtectedLayout>
        }
      />
      <Route
        path="/orders/:id"
        element={
          <ProtectedLayout>
            <OrderDetailPage />
          </ProtectedLayout>
        }
      />
      <Route
        path="/stats"
        element={
          <ProtectedLayout>
            <StatsPage />
          </ProtectedLayout>
        }
      />
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}
