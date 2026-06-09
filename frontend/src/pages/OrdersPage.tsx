import { useNavigate } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { ordersApi } from '../api/orders';
import OrderCard from '../components/OrderCard';
import type { Order } from '../types';

export default function OrdersPage() {
  const navigate = useNavigate();

  const { data: orders, isLoading, error } = useQuery<Order[]>({
    queryKey: ['orders'],
    queryFn: ordersApi.listMine,
    refetchInterval: 3000,
  });

  if (isLoading) {
    return (
      <div className="flex min-h-[60vh] items-center justify-center">
        <div className="text-center">
          <div className="text-5xl animate-spin">🛍️</div>
          <p className="mt-4 text-gray-500">Loading your orders…</p>
        </div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="card mx-auto mt-12 max-w-md p-8 text-center">
        <p className="text-4xl">⚠️</p>
        <p className="mt-3 font-semibold text-gray-900">Could not load orders</p>
        <p className="mt-1 text-sm text-gray-500">
          Make sure the order service is running at{' '}
          <code className="rounded bg-gray-100 px-1">localhost:5004</code>.
        </p>
        <button onClick={() => navigate('/orders/new')} className="btn-primary mt-6">
          Place an order anyway
        </button>
      </div>
    );
  }

  return (
    <main className="mx-auto max-w-5xl px-4 py-8">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">My Orders</h1>
          <p className="mt-1 text-sm text-gray-500">
            {orders?.length ?? 0} order{orders?.length !== 1 ? 's' : ''} · auto-refreshing
          </p>
        </div>
        <button onClick={() => navigate('/orders/new')} className="btn-primary">
          + New Order
        </button>
      </div>

      {orders?.length === 0 ? (
        <div className="card mt-10 p-12 text-center">
          <p className="text-5xl">🛒</p>
          <p className="mt-4 text-lg font-semibold text-gray-900">No orders yet</p>
          <p className="mt-1 text-gray-500">Browse our sellers and place your first order.</p>
          <button onClick={() => navigate('/orders/new')} className="btn-primary mt-6">
            Shop now
          </button>
        </div>
      ) : (
        <div className="mt-6 grid gap-4 sm:grid-cols-2">
          {orders?.map((order) => (
            <OrderCard key={order.id} order={order} />
          ))}
        </div>
      )}
    </main>
  );
}
