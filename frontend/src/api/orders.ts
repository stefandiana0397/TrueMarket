import axios from 'axios';
import type { Order, PlaceOrderRequest } from '../types';

const api = axios.create({ baseURL: '' });

api.interceptors.request.use((config) => {
  const user = localStorage.getItem('truemarketplace_user');
  if (user) {
    config.headers.Authorization = `Bearer demo-${user}`;
  }
  return config;
});

export const ordersApi = {
  create: (req: PlaceOrderRequest): Promise<{ orderId: string }> =>
    api.post<{ orderId: string }>('/api/orders', req).then((r) => r.data),

  getById: (id: string): Promise<Order> =>
    api.get<Order>(`/api/orders/${id}`).then((r) => r.data),

  listMine: (): Promise<Order[]> =>
    api.get<Order[]>('/api/orders', { params: { page: 1, pageSize: 50 } }).then((r) => r.data),
};
