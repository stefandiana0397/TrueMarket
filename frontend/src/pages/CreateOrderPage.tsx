import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useMutation } from '@tanstack/react-query';
import { ordersApi } from '../api/orders';
import { SELLERS } from '../data/sellers';
import type { Seller, Product, PlaceOrderRequest } from '../types';

interface CartItem {
  productId: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  currency: string;
  emoji: string;
}

const DEFAULT_ADDRESS = {
  street: '123 Demo Street',
  city: 'San Francisco',
  state: 'CA',
  postalCode: '94102',
  country: 'US',
};

export default function CreateOrderPage() {
  const navigate = useNavigate();
  const [selectedSeller, setSelectedSeller] = useState<Seller | null>(null);
  const [cart, setCart] = useState<Map<string, CartItem>>(new Map());

  const total = Array.from(cart.values()).reduce(
    (sum, item) => sum + item.quantity * item.unitPrice,
    0,
  );

  const mutation = useMutation({
    mutationFn: (req: PlaceOrderRequest) => ordersApi.create(req),
    onSuccess: (res) => navigate(`/orders/${res.orderId}`),
  });

  function addItem(product: Product) {
    setCart((prev) => {
      const next = new Map(prev);
      const existing = next.get(product.id);
      if (existing) {
        next.set(product.id, { ...existing, quantity: existing.quantity + 1 });
      } else {
        next.set(product.id, {
          productId: product.id,
          productName: product.name,
          quantity: 1,
          unitPrice: product.price,
          currency: product.currency,
          emoji: product.emoji,
        });
      }
      return next;
    });
  }

  function removeItem(productId: string) {
    setCart((prev) => {
      const next = new Map(prev);
      const existing = next.get(productId);
      if (!existing) return prev;
      if (existing.quantity <= 1) {
        next.delete(productId);
      } else {
        next.set(productId, { ...existing, quantity: existing.quantity - 1 });
      }
      return next;
    });
  }

  function submit() {
    if (!selectedSeller || cart.size === 0) return;
    mutation.mutate({
      items: Array.from(cart.values()).map((item) => ({
        productId: item.productId,
        productName: item.productName,
        quantity: item.quantity,
        unitPrice: item.unitPrice,
        currency: item.currency,
      })),
      shippingAddress: DEFAULT_ADDRESS,
    });
  }

  return (
    <main className="mx-auto max-w-5xl px-4 py-8">
      <div className="mb-6 flex items-center gap-3">
        <button onClick={() => navigate('/orders')} className="btn-secondary py-1.5 px-3 text-xs">
          ← Back
        </button>
        <h1 className="text-2xl font-bold text-gray-900">New Order</h1>
      </div>

      <div className="grid gap-6 lg:grid-cols-3">
        {/* Left — seller & products */}
        <div className="lg:col-span-2 space-y-5">
          {/* Seller picker */}
          <div className="card p-5">
            <h2 className="mb-4 font-semibold text-gray-900">Choose a seller</h2>
            <div className="grid gap-3 sm:grid-cols-2">
              {SELLERS.map((s) => (
                <button
                  key={s.id}
                  onClick={() => {
                    setSelectedSeller(s);
                    setCart(new Map());
                  }}
                  className={`flex items-start gap-3 rounded-xl border-2 p-4 text-left transition ${
                    selectedSeller?.id === s.id
                      ? 'border-brand-500 bg-brand-50'
                      : 'border-gray-100 hover:border-gray-200'
                  }`}
                >
                  <span className="text-3xl">{s.emoji}</span>
                  <div>
                    <p className="font-semibold text-gray-900">{s.name}</p>
                    <p className="text-xs text-gray-500">
                      {s.category} · ⭐ {s.rating}
                    </p>
                  </div>
                </button>
              ))}
            </div>
          </div>

          {/* Products */}
          {selectedSeller && (
            <div className="card p-5">
              <h2 className="mb-4 font-semibold text-gray-900">
                {selectedSeller.name} products
              </h2>
              <div className="space-y-3">
                {selectedSeller.products.map((product) => {
                  const qty = cart.get(product.id)?.quantity ?? 0;
                  return (
                    <div
                      key={product.id}
                      className="flex items-center justify-between gap-4 rounded-xl border border-gray-100 p-3"
                    >
                      <div className="flex items-center gap-3">
                        <span className="text-2xl">{product.emoji}</span>
                        <div>
                          <p className="font-medium text-gray-900">{product.name}</p>
                          <p className="text-xs text-gray-500">{product.description}</p>
                        </div>
                      </div>
                      <div className="flex shrink-0 items-center gap-2">
                        <span className="text-sm font-semibold text-gray-700">
                          ${product.price.toFixed(2)}
                        </span>
                        {qty > 0 ? (
                          <div className="flex items-center gap-2">
                            <button
                              onClick={() => removeItem(product.id)}
                              className="flex h-7 w-7 items-center justify-center rounded-full border border-gray-200 text-gray-600 hover:bg-gray-100"
                            >
                              −
                            </button>
                            <span className="w-4 text-center text-sm font-semibold">{qty}</span>
                            <button
                              onClick={() => addItem(product)}
                              className="flex h-7 w-7 items-center justify-center rounded-full bg-brand-500 text-white hover:bg-brand-600"
                            >
                              +
                            </button>
                          </div>
                        ) : (
                          <button
                            onClick={() => addItem(product)}
                            className="flex h-7 w-7 items-center justify-center rounded-full border border-brand-500 text-brand-500 hover:bg-brand-50"
                          >
                            +
                          </button>
                        )}
                      </div>
                    </div>
                  );
                })}
              </div>
            </div>
          )}
        </div>

        {/* Right — cart */}
        <div className="lg:col-span-1">
          <div className="card sticky top-20 p-5">
            <h2 className="font-semibold text-gray-900">Your cart</h2>

            {cart.size === 0 ? (
              <p className="mt-4 py-6 text-center text-sm text-gray-400">
                Add items from the products list
              </p>
            ) : (
              <div className="mt-4 space-y-2">
                {Array.from(cart.values()).map((item) => (
                  <div key={item.productId} className="flex justify-between text-sm">
                    <span className="text-gray-700">
                      {item.emoji} {item.quantity}× {item.productName}
                    </span>
                    <span className="font-medium text-gray-900">
                      ${(item.quantity * item.unitPrice).toFixed(2)}
                    </span>
                  </div>
                ))}

                <div className="mt-3 border-t border-gray-100 pt-3">
                  <div className="flex justify-between font-semibold">
                    <span>Total</span>
                    <span className="text-gray-900">${total.toFixed(2)}</span>
                  </div>
                </div>

                <p className="text-xs text-gray-400">Ships to: {DEFAULT_ADDRESS.city}, {DEFAULT_ADDRESS.state}</p>

                {mutation.error && (
                  <div className="rounded-xl bg-red-50 p-3 text-xs text-red-700">
                    Failed to place order — check that the order service is running.
                  </div>
                )}

                <button
                  onClick={submit}
                  disabled={mutation.isPending || !selectedSeller}
                  className="btn-primary mt-2 w-full justify-center"
                >
                  {mutation.isPending ? 'Placing…' : 'Place order'}
                </button>
              </div>
            )}
          </div>
        </div>
      </div>
    </main>
  );
}
