import { useParams, useNavigate } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { ordersApi } from '../api/orders';
import StatusBadge from '../components/StatusBadge';
import StatusTimeline from '../components/StatusTimeline';
import type { Order } from '../types';

const TERMINAL = new Set(['Delivered', 'Cancelled', 'Refunded']);

export default function OrderDetailPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const { data: order, isLoading, error } = useQuery<Order>({
    queryKey: ['order', id],
    queryFn: () => ordersApi.getById(id!),
    refetchInterval: (query) => {
      const status = query.state.data?.status;
      return status && TERMINAL.has(status) ? false : 2000;
    },
    enabled: !!id,
  });

  if (isLoading) {
    return (
      <div className="flex min-h-[60vh] items-center justify-center">
        <div className="text-center">
          <div className="text-5xl animate-spin">🛍️</div>
          <p className="mt-4 text-gray-500">Loading order…</p>
        </div>
      </div>
    );
  }

  if (error || !order) {
    return (
      <div className="card mx-auto mt-12 max-w-md p-8 text-center">
        <p className="text-4xl">⚠️</p>
        <p className="mt-3 font-semibold text-gray-900">Order not found</p>
        <button onClick={() => navigate('/orders')} className="btn-secondary mt-4">
          Back to orders
        </button>
      </div>
    );
  }

  const placedAt = new Date(order.placedAt).toLocaleString(undefined, {
    dateStyle: 'long',
    timeStyle: 'short',
  });

  return (
    <main className="mx-auto max-w-5xl px-4 py-8">
      <div className="mb-6 flex items-center gap-3">
        <button onClick={() => navigate('/orders')} className="btn-secondary py-1.5 px-3 text-xs">
          ← Back
        </button>
      </div>

      <div className="grid gap-6 lg:grid-cols-5">
        {/* Left — status + timeline */}
        <div className="lg:col-span-3 space-y-5">
          <div className="card p-6">
            <div className="flex items-start justify-between gap-4">
              <div>
                <div className="flex items-center gap-2 text-2xl font-bold text-gray-900">
                  <span>🛍️</span>
                  <span>
                    {order.items.length === 1
                      ? order.items[0].productName
                      : `${order.items[0].productName} + ${order.items.length - 1} more`}
                  </span>
                </div>
                <p className="mt-1 text-sm text-gray-500">Placed {placedAt}</p>
              </div>
              <StatusBadge status={order.status} />
            </div>

            <div className="mt-6">
              <StatusTimeline order={order} />
            </div>

            {!TERMINAL.has(order.status) && (
              <p className="mt-2 flex items-center gap-1.5 text-xs text-gray-400">
                <span className="h-1.5 w-1.5 rounded-full bg-brand-400 animate-pulse" />
                Refreshing automatically…
              </p>
            )}
          </div>
        </div>

        {/* Right — order details */}
        <div className="lg:col-span-2 space-y-5">
          <div className="card p-5">
            <h2 className="font-semibold text-gray-900">Order items</h2>
            <div className="mt-4 space-y-3">
              {order.items.map((item) => (
                <div key={item.id} className="flex justify-between text-sm">
                  <span className="text-gray-700">
                    {item.quantity}× {item.productName}
                  </span>
                  <span className="font-medium text-gray-900">
                    ${(item.quantity * item.unitPrice).toFixed(2)}
                  </span>
                </div>
              ))}
            </div>
            <div className="mt-4 flex justify-between border-t border-gray-100 pt-4 font-semibold">
              <span>Total</span>
              <span>
                ${order.totalAmount.toFixed(2)} {order.currency}
              </span>
            </div>
          </div>

          <div className="card p-5">
            <h2 className="font-semibold text-gray-900">Shipping address</h2>
            <div className="mt-2 text-sm text-gray-500 space-y-0.5">
              <p>{order.shippingAddress.street}</p>
              <p>
                {order.shippingAddress.city}, {order.shippingAddress.state}{' '}
                {order.shippingAddress.postalCode}
              </p>
              <p>{order.shippingAddress.country}</p>
            </div>
          </div>

          <div className="card p-5">
            <h2 className="font-semibold text-gray-900">Order ID</h2>
            <p className="mt-2 break-all font-mono text-xs text-gray-400">{order.id}</p>
          </div>

          {order.status === 'Delivered' && (
            <div className="card border-green-100 bg-green-50 p-5">
              <h2 className="font-semibold text-green-800">Delivered</h2>
              <p className="mt-1 text-sm text-green-700">
                Your order has been delivered successfully. Enjoy!
              </p>
            </div>
          )}

          {order.cancellationReason && (
            <div className="card border-red-100 bg-red-50 p-5">
              <h2 className="font-semibold text-red-800">Cancellation reason</h2>
              <p className="mt-1 text-sm text-red-700">{order.cancellationReason}</p>
            </div>
          )}
        </div>
      </div>
    </main>
  );
}
