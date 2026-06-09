import { useEffect, useRef, useState } from 'react';
import type { Order, OrderStatus } from '../types';
import { getSeller } from '../data/sellers';

export interface SagaEvent {
  id: string;
  orderId: string;
  shortId: string;
  sellerName: string;
  from: OrderStatus | null;
  to: OrderStatus;
  timestamp: Date;
  detail: string;
  emoji: string;
  kafkaTopic: string;
}

function resolveKafkaTopic(from: OrderStatus | null, to: OrderStatus): string {
  if (!from) return '(HTTP POST /api/orders)';
  if (to === 'Confirmed') return 'payment.succeeded';
  if (to === 'Fulfilling') return 'order.confirmed';
  if (to === 'Shipped') return 'shipment.created';
  if (to === 'Delivered') return 'shipment.delivered';
  if (to === 'Cancelled') return 'payment.failed';
  return 'unknown';
}

function resolveEmoji(from: OrderStatus | null, to: OrderStatus): string {
  if (!from) return '📋';
  if (to === 'Confirmed') return '💳';
  if (to === 'Fulfilling') return '📦';
  if (to === 'Shipped') return '🚚';
  if (to === 'Delivered') return '✅';
  if (to === 'Cancelled') return '❌';
  return '📌';
}

function resolveDetail(from: OrderStatus | null, to: OrderStatus, order: Order): string {
  const sellerIds = [...new Set(order.items.map((i) => i.productId.slice(0, 4)))];
  const desc = `$${order.totalAmount.toFixed(2)} · ${order.items.length} item${order.items.length !== 1 ? 's' : ''}`;
  if (!from) return `Order placed — ${desc}`;
  if (to === 'Confirmed') return 'Payment accepted → order confirmed';
  if (to === 'Fulfilling') return 'Seller is preparing your shipment';
  if (to === 'Delivered') return 'Package delivered successfully';
  if (to === 'Cancelled') return order.cancellationReason ? `Cancelled: ${order.cancellationReason}` : 'Order cancelled';
  return `${from} → ${to}`;
}

export function useEventLog(orders: Order[] | undefined) {
  const [events, setEvents] = useState<SagaEvent[]>([]);
  const prevStatusMap = useRef<Map<string, OrderStatus>>(new Map());
  const initialized = useRef(false);

  useEffect(() => {
    if (!orders) return;

    if (!initialized.current) {
      orders.forEach((o) => prevStatusMap.current.set(o.id, o.status));
      initialized.current = true;
      return;
    }

    const newEvents: SagaEvent[] = [];
    const now = new Date();

    orders.forEach((order) => {
      const prev = prevStatusMap.current.get(order.id) ?? null;

      if (prev === null || prev !== order.status) {
        newEvents.push({
          id: `${order.id}-${order.status}-${now.getTime()}`,
          orderId: order.id,
          shortId: order.id.slice(0, 8),
          sellerName: order.items[0]?.productName ?? 'Unknown',
          from: prev,
          to: order.status,
          timestamp: now,
          detail: resolveDetail(prev, order.status, order),
          emoji: resolveEmoji(prev, order.status),
          kafkaTopic: resolveKafkaTopic(prev, order.status),
        });
        prevStatusMap.current.set(order.id, order.status);
      }
    });

    if (newEvents.length > 0) {
      setEvents((prev) => [...newEvents, ...prev].slice(0, 100));
    }
  }, [orders]);

  return { events, clear: () => setEvents([]) };
}
