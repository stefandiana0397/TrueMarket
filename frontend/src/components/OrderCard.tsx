import { Link } from 'react-router-dom';
import type { Order } from '../types';
import StatusBadge from './StatusBadge';

interface Props {
  order: Order;
}

export default function OrderCard({ order }: Props) {
  const date = new Date(order.placedAt).toLocaleString(undefined, {
    dateStyle: 'medium',
    timeStyle: 'short',
  });

  return (
    <Link to={`/orders/${order.id}`} className="card block p-5 transition hover:shadow-md">
      <div className="flex items-start justify-between gap-4">
        <div className="flex items-center gap-3">
          <span className="text-3xl">🛍️</span>
          <div>
            <p className="font-semibold text-gray-900">
              {order.items.length === 1
                ? order.items[0].productName
                : `${order.items[0].productName} + ${order.items.length - 1} more`}
            </p>
            <p className="mt-0.5 text-sm text-gray-500">{date}</p>
          </div>
        </div>
        <StatusBadge status={order.status} size="sm" />
      </div>

      <div className="mt-4 flex items-center justify-between border-t border-gray-50 pt-4">
        <div className="flex flex-wrap gap-1.5">
          {order.items.slice(0, 3).map((item) => (
            <span key={item.id} className="rounded-lg bg-gray-100 px-2.5 py-1 text-xs text-gray-600">
              {item.quantity}× {item.productName}
            </span>
          ))}
          {order.items.length > 3 && (
            <span className="rounded-lg bg-gray-100 px-2.5 py-1 text-xs text-gray-500">
              +{order.items.length - 3} more
            </span>
          )}
        </div>
        <p className="shrink-0 font-semibold text-gray-900">
          ${order.totalAmount.toFixed(2)} {order.currency}
        </p>
      </div>

      {order.status === 'Fulfilling' && (
        <div className="mt-3 flex items-center gap-2 rounded-xl bg-orange-50 px-3 py-2 text-sm text-orange-700">
          <span>📦</span>
          <span>Your order is being packed and shipped</span>
        </div>
      )}

      {order.status === 'Delivered' && (
        <div className="mt-3 flex items-center gap-2 rounded-xl bg-green-50 px-3 py-2 text-sm text-green-700">
          <span>✅</span>
          <span>Delivered successfully</span>
        </div>
      )}
    </Link>
  );
}
