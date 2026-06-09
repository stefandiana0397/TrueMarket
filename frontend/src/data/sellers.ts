import type { Seller } from '../types';

export const SELLERS: Seller[] = [
  {
    id: 'seller-01',
    name: 'TechHub',
    category: 'Electronics',
    rating: 4.8,
    emoji: '🖥️',
    products: [
      { id: '11111111-1111-1111-1111-111111111101', name: 'Wireless Headphones', price: 89, description: 'Over-ear noise cancelling, 30h battery', emoji: '🎧', currency: 'USD' },
      { id: '11111111-1111-1111-1111-111111111102', name: 'Mechanical Keyboard', price: 65, description: 'TKL, RGB backlit, blue switches', emoji: '⌨️', currency: 'USD' },
      { id: '11111111-1111-1111-1111-111111111103', name: 'USB-C Hub', price: 35, description: '7-in-1 multiport adapter', emoji: '🔌', currency: 'USD' },
      { id: '11111111-1111-1111-1111-111111111104', name: 'Webcam HD', price: 55, description: '1080p, built-in mic, plug & play', emoji: '📷', currency: 'USD' },
    ],
  },
  {
    id: 'seller-02',
    name: 'LuxuryGoods',
    category: 'Premium',
    rating: 4.9,
    emoji: '💎',
    products: [
      { id: '22222222-2222-2222-2222-222222222201', name: 'Smart Watch Ultra', price: 320, description: 'AMOLED display, GPS, health tracking', emoji: '⌚', currency: 'USD' },
      { id: '22222222-2222-2222-2222-222222222202', name: 'Leather Wallet', price: 85, description: 'Full-grain leather, RFID blocking', emoji: '👜', currency: 'USD' },
      { id: '22222222-2222-2222-2222-222222222203', name: 'Sunglasses', price: 150, description: 'Polarised UV400 protection', emoji: '🕶️', currency: 'USD' },
      { id: '22222222-2222-2222-2222-222222222204', name: 'Fountain Pen', price: 95, description: 'Stainless nib, cartridge & converter', emoji: '🖊️', currency: 'USD' },
    ],
  },
  {
    id: 'seller-03',
    name: 'HomeEssentials',
    category: 'Home & Garden',
    rating: 4.5,
    emoji: '🏠',
    products: [
      { id: '33333333-3333-3333-3333-333333333301', name: 'Coffee Maker', price: 45, description: '12-cup programmable drip coffee maker', emoji: '☕', currency: 'USD' },
      { id: '33333333-3333-3333-3333-333333333302', name: 'Scented Candle Set', price: 28, description: 'Set of 3 soy wax candles, 40h burn', emoji: '🕯️', currency: 'USD' },
      { id: '33333333-3333-3333-3333-333333333303', name: 'Plant Pot Set', price: 22, description: 'Ceramic, 3 sizes, drainage holes', emoji: '🌿', currency: 'USD' },
      { id: '33333333-3333-3333-3333-333333333304', name: 'Throw Blanket', price: 38, description: 'Sherpa fleece, 150×200cm', emoji: '🛋️', currency: 'USD' },
    ],
  },
];

export function getSeller(id: string): Seller | undefined {
  return SELLERS.find((s) => s.id === id);
}
