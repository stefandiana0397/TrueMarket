export type OrderStatus = 'Pending' | 'AwaitingPayment' | 'Confirmed' | 'Fulfilling' | 'Shipped' | 'Delivered' | 'Cancelled' | 'Refunded';

export interface OrderItem {
  id: string;
  productId: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
  currency: string;
}

export interface Address {
  street: string;
  city: string;
  state: string;
  postalCode: string;
  country: string;
}

export interface Order {
  id: string;
  buyerId: string;
  status: OrderStatus;
  totalAmount: number;
  currency: string;
  shippingAddress: Address;
  items: OrderItem[];
  placedAt: string;
  confirmedAt: string | null;
  cancelledAt: string | null;
  cancellationReason: string | null;
}

export interface PlaceOrderItemRequest {
  productId: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  currency: string;
}

export interface PlaceOrderRequest {
  items: PlaceOrderItemRequest[];
  shippingAddress: Address;
}

export interface Product {
  id: string;
  name: string;
  price: number;
  description: string;
  emoji: string;
  currency: string;
}

export interface Seller {
  id: string;
  name: string;
  category: string;
  rating: number;
  emoji: string;
  products: Product[];
}
