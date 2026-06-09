import type { OrderStatus } from '../types';

const CONFIG: Record<OrderStatus, { label: string; classes: string; dot: string }> = {
  Pending: {
    label: 'Pending',
    classes: 'bg-yellow-50 text-yellow-700 ring-yellow-200',
    dot: 'bg-yellow-400 animate-pulse-slow',
  },
  AwaitingPayment: {
    label: 'Awaiting Payment',
    classes: 'bg-yellow-50 text-yellow-700 ring-yellow-200',
    dot: 'bg-yellow-400 animate-pulse-slow',
  },
  Confirmed: {
    label: 'Confirmed',
    classes: 'bg-blue-50 text-blue-700 ring-blue-200',
    dot: 'bg-blue-400 animate-pulse-slow',
  },
  Fulfilling: {
    label: 'Fulfilling',
    classes: 'bg-orange-50 text-orange-700 ring-orange-200',
    dot: 'bg-orange-400 animate-pulse-slow',
  },
  Shipped: {
    label: 'Shipped',
    classes: 'bg-sky-50 text-sky-700 ring-sky-200',
    dot: 'bg-sky-400 animate-pulse-slow',
  },
  Delivered: {
    label: 'Delivered',
    classes: 'bg-green-50 text-green-700 ring-green-200',
    dot: 'bg-green-400',
  },
  Cancelled: {
    label: 'Cancelled',
    classes: 'bg-red-50 text-red-700 ring-red-200',
    dot: 'bg-red-400',
  },
  Refunded: {
    label: 'Refunded',
    classes: 'bg-purple-50 text-purple-700 ring-purple-200',
    dot: 'bg-purple-400',
  },
};

interface Props {
  status: OrderStatus;
  size?: 'sm' | 'md';
}

export default function StatusBadge({ status, size = 'md' }: Props) {
  const cfg = CONFIG[status] ?? CONFIG['Pending'];
  return (
    <span
      className={`inline-flex items-center gap-1.5 rounded-full px-3 ring-1 font-medium ${cfg.classes} ${
        size === 'sm' ? 'py-0.5 text-xs' : 'py-1 text-sm'
      }`}
    >
      <span className={`h-1.5 w-1.5 rounded-full ${cfg.dot}`} />
      {cfg.label}
    </span>
  );
}
