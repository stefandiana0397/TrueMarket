import { useMemo, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { ordersApi } from '../api/orders';
import { useEventLog } from '../hooks/useEventLog';
import StatusBadge from '../components/StatusBadge';
import type { Order } from '../types';
import axios from 'axios';

// ---------- kafka-ui API types ----------
interface KafkaUiPartition {
  partition: number;
  offsetMax: number;
  offsetMin: number;
}
interface KafkaUiTopic {
  name: string;
  internal: boolean;
  partitionCount: number;
  partitions: KafkaUiPartition[];
}
interface KafkaUiTopicsResponse {
  pageCount: number;
  topics: KafkaUiTopic[];
}

const OUR_TOPICS = [
  'order.placed',
  'order.confirmed',
  'order.cancelled',
  'payment.succeeded',
  'payment.failed',
  'inventory.reserved',
  'inventory.released',
  'shipment.created',
  'shipment.delivered',
];

function fetchKafkaUiTopics(): Promise<KafkaUiTopic[]> {
  return axios
    .get<KafkaUiTopicsResponse>('/kafka-ui/api/clusters/local/topics?page=0&perPage=100')
    .then((r) => r.data.topics);
}

// ---------- Stat card ----------
function StatCard({
  value,
  label,
  sub,
  color,
}: {
  value: string | number;
  label: string;
  sub?: string;
  color: string;
}) {
  return (
    <div className={`card border-l-4 p-5 ${color}`}>
      <p className="text-3xl font-bold text-gray-900">{value}</p>
      <p className="mt-1 font-medium text-gray-700">{label}</p>
      {sub && <p className="mt-0.5 text-xs text-gray-400">{sub}</p>}
    </div>
  );
}

// ---------- Tab button ----------
function Tab({
  active,
  onClick,
  children,
}: {
  active: boolean;
  onClick: () => void;
  children: React.ReactNode;
}) {
  return (
    <button
      onClick={onClick}
      className={`rounded-lg px-4 py-2 text-sm font-medium transition ${
        active ? 'bg-brand-500 text-white' : 'text-gray-600 hover:bg-gray-100'
      }`}
    >
      {children}
    </button>
  );
}

// ---------- Overview tab ----------
function OverviewTab({ orders }: { orders: Order[] }) {
  const { events, clear } = useEventLog(orders);

  const stats = useMemo(() => {
    const total = orders.length;
    const delivered = orders.filter((o) => o.status === 'Delivered').length;
    const cancelled = orders.filter((o) => o.status === 'Cancelled' || o.status === 'Refunded').length;
    const inflight = orders.filter(
      (o) => o.status === 'Pending' || o.status === 'Confirmed' || o.status === 'Fulfilling',
    ).length;
    const terminal = delivered + cancelled;
    const successRate = terminal > 0 ? Math.round((delivered / terminal) * 100) : null;
    const totalRevenue = orders
      .filter((o) => o.status !== 'Cancelled' && o.status !== 'Refunded')
      .reduce((sum, o) => sum + o.totalAmount, 0);

    return { total, delivered, cancelled, inflight, successRate, totalRevenue };
  }, [orders]);

  return (
    <div className="space-y-6">
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <StatCard value={stats.total} label="Total Orders" color="border-gray-300" />
        <StatCard
          value={stats.delivered}
          label="Delivered"
          sub="status: Delivered"
          color="border-green-400"
        />
        <StatCard
          value={stats.cancelled}
          label="Cancelled / Refunded"
          color="border-red-400"
        />
        <StatCard
          value={stats.inflight}
          label="In-flight"
          sub="Pending / Confirmed / Fulfilling"
          color="border-yellow-400"
        />
      </div>

      <div className="grid gap-4 sm:grid-cols-2">
        <StatCard
          value={stats.successRate !== null ? `${stats.successRate}%` : '—'}
          label="Payment success rate"
          color="border-blue-400"
        />
        <StatCard
          value={`$${stats.totalRevenue.toFixed(2)}`}
          label="Total revenue"
          sub="non-cancelled orders"
          color="border-brand-500"
        />
      </div>

      {/* Live saga event log */}
      <div className="card overflow-hidden">
        <div className="flex items-center justify-between border-b border-gray-100 px-5 py-4">
          <div>
            <h2 className="font-semibold text-gray-900">Live Saga Event Log</h2>
            <p className="mt-0.5 text-xs text-gray-500">
              State transitions detected from polling — place an order to see events appear here
            </p>
          </div>
          <button onClick={clear} className="btn-secondary px-3 py-1 text-xs">
            Clear
          </button>
        </div>

        {events.length === 0 ? (
          <div className="px-5 py-10 text-center text-sm text-gray-400">
            No events yet — place an order and watch the saga unfold
          </div>
        ) : (
          <div className="max-h-96 divide-y divide-gray-50 overflow-y-auto">
            {events.map((e) => (
              <div key={e.id} className="flex items-start gap-3 px-5 py-3">
                <span className="mt-0.5 text-xl">{e.emoji}</span>
                <div className="min-w-0 flex-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="font-mono text-xs text-gray-400">{e.shortId}…</span>
                    <StatusBadge status={e.to} size="sm" />
                    {e.from && (
                      <span className="rounded bg-gray-100 px-1.5 py-0.5 font-mono text-xs text-gray-500">
                        {e.kafkaTopic}
                      </span>
                    )}
                  </div>
                  <p className="mt-0.5 text-sm text-gray-700">{e.detail}</p>
                </div>
                <span className="shrink-0 text-xs text-gray-400">
                  {e.timestamp.toLocaleTimeString()}
                </span>
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}

// ---------- Kafka tab ----------
function KafkaTab() {
  const {
    data: topics,
    isLoading: topicsLoading,
    error: topicsError,
  } = useQuery<KafkaUiTopic[]>({
    queryKey: ['kafkaui-topics'],
    queryFn: fetchKafkaUiTopics,
    refetchInterval: 5000,
    retry: 1,
  });

  const appTopics = topics?.filter((t) => OUR_TOPICS.includes(t.name)) ?? [];

  if (topicsError) {
    return (
      <div className="card p-8 text-center">
        <p className="text-3xl">🚫</p>
        <p className="mt-3 font-semibold text-gray-900">kafka-ui not reachable</p>
        <p className="mt-1 text-sm text-gray-500">
          Make sure kafka-ui is running:{' '}
          <code className="rounded bg-gray-100 px-1.5 py-0.5 text-xs">
            docker compose up -d --no-deps kafka-ui
          </code>
        </p>
        <a
          href="http://localhost:8080"
          target="_blank"
          rel="noreferrer"
          className="btn-secondary mt-4 inline-flex"
        >
          Open kafka-ui ↗
        </a>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <p className="text-sm text-gray-500">Live data from kafka-ui · auto-refreshes every 5s</p>
        <a
          href="http://localhost:8080"
          target="_blank"
          rel="noreferrer"
          className="btn-secondary px-3 py-1.5 text-xs"
        >
          Open kafka-ui ↗
        </a>
      </div>

      {/* Topics */}
      <div className="card overflow-hidden">
        <div className="border-b border-gray-100 px-5 py-4">
          <h2 className="font-semibold text-gray-900">Saga Topics</h2>
          <p className="mt-0.5 text-xs text-gray-500">Message count = sum of (offsetMax − offsetMin) across all partitions</p>
        </div>
        {topicsLoading ? (
          <p className="px-5 py-6 text-sm text-gray-400">Loading…</p>
        ) : (
          <table className="w-full text-sm">
            <thead className="border-b border-gray-100 bg-gray-50 text-xs text-gray-500">
              <tr>
                <th className="px-5 py-3 text-left font-medium">Topic</th>
                <th className="px-5 py-3 text-right font-medium">Partitions</th>
                <th className="px-5 py-3 text-right font-medium">Total messages</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-50">
              {appTopics.map((topic) => {
                const totalMsgs = topic.partitions.reduce(
                  (s, p) => s + Math.max(0, p.offsetMax - p.offsetMin),
                  0,
                );
                return (
                  <tr key={topic.name} className="hover:bg-gray-50">
                    <td className="px-5 py-3 font-mono text-xs text-gray-800">{topic.name}</td>
                    <td className="px-5 py-3 text-right text-gray-600">
                      {topic.partitions.length}
                    </td>
                    <td className="px-5 py-3 text-right font-semibold text-gray-900">
                      {totalMsgs}
                    </td>
                  </tr>
                );
              })}
              {!topicsLoading && appTopics.length === 0 && (
                <tr>
                  <td colSpan={3} className="px-5 py-6 text-center text-gray-400">
                    No saga topics found yet — place an order to create them
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        )}
      </div>

      {/* Consumer group lag note */}
      <div className="card p-5">
        <h2 className="mb-1 font-semibold text-gray-900">Consumer Group Lag</h2>
        <p className="text-sm text-gray-500">
          Consumer group lag is not exposed by the kafka-ui REST API. Use the kafka-ui UI or the CLI:
        </p>
        <pre className="mt-3 overflow-x-auto rounded-lg bg-gray-900 px-4 py-3 text-xs text-green-400">
          {`docker exec truemarketplace-kafka kafka-consumer-groups.sh \\\n  --bootstrap-server localhost:9092 --describe --all-groups`}
        </pre>
      </div>
    </div>
  );
}

// ---------- Debug tab ----------
function DebugTab() {
  const services = [
    { name: 'Identity Service', healthProxy: '/health-proxy/identity', url: 'http://localhost:5001/health/live', desc: 'Auth & user management', port: 5001 },
    { name: 'Catalog Service', healthProxy: '/health-proxy/catalog', url: 'http://localhost:5002/health/live', desc: 'Product catalog · OpenSearch', port: 5002 },
    { name: 'Inventory Service', healthProxy: '/health-proxy/inventory', url: 'http://localhost:5003/health/live', desc: 'Stock management · Kafka consumer', port: 5003 },
    { name: 'Order Service', healthProxy: '/health-proxy/order', url: 'http://localhost:5004/health/live', desc: 'Saga orchestrator · REST + Kafka producer', port: 5004 },
    { name: 'Payment Service', healthProxy: '/health-proxy/payment', url: 'http://localhost:5005/health/live', desc: 'Payment processing · Kafka consumer', port: 5005 },
    { name: 'Notification Service', healthProxy: '/health-proxy/notification', url: 'http://localhost:5006/health/live', desc: 'Email notifications via SES', port: 5006 },
    { name: 'Review Service', healthProxy: '/health-proxy/review', url: 'http://localhost:5008/health/live', desc: 'Product reviews', port: 5008 },
    { name: 'Fulfillment Service', healthProxy: '/health-proxy/fulfillment', url: 'http://localhost:5009/health/live', desc: 'Shipment tracking · Kafka consumer', port: 5009 },
  ];

  const tools = [
    {
      name: 'kafka-ui',
      url: 'http://localhost:8080',
      desc: 'Browse Kafka topics, read messages, inspect consumer group lag',
      emoji: '📊',
    },
    {
      name: 'LocalStack',
      url: 'http://localhost:4566',
      desc: 'AWS services (Cognito, SES, S3, SecretsManager) — local emulation',
      emoji: '☁️',
    },
    {
      name: 'OpenSearch Dashboards',
      url: 'http://localhost:5601',
      desc: 'Search cluster UI — admin / TrueM@rk3t!',
      emoji: '🔍',
    },
    {
      name: 'Order DB',
      url: 'postgresql://order:order@localhost:5434/orderdb',
      desc: 'psql or any Postgres client',
      emoji: '🗃️',
    },
    {
      name: 'Redis',
      url: 'redis://localhost:6379',
      desc: 'Cache & session store',
      emoji: '⚡',
    },
  ];

  const cliSnippets = [
    {
      label: 'Watch all Kafka topics',
      code: `docker exec truemarketplace-kafka kafka-console-consumer \\\n  --bootstrap-server localhost:9092 --topic order.placed --from-beginning`,
    },
    {
      label: 'List all topics',
      code: `docker exec truemarketplace-kafka kafka-topics.sh \\\n  --bootstrap-server localhost:9092 --list`,
    },
    {
      label: 'Check consumer group lag',
      code: `docker exec truemarketplace-kafka kafka-consumer-groups.sh \\\n  --bootstrap-server localhost:9092 --describe --all-groups`,
    },
    {
      label: 'Health check all services',
      code: `for port in 5001 5002 5003 5004 5005 5006 5008 5009; do\n  curl -s "http://localhost:$port/health/live" | python3 -m json.tool\ndone`,
    },
    {
      label: 'Place an order via curl',
      code: `curl -s -X POST http://localhost:5004/api/orders \\\n  -H "Authorization: Bearer demo-testuser" \\\n  -H "Content-Type: application/json" \\\n  -d '{"items":[{"productId":"p1","productName":"Wireless Headphones","quantity":1,"unitPrice":89,"currency":"USD"}],"shippingAddress":{"street":"123 Main St","city":"SF","state":"CA","postalCode":"94102","country":"US"}}' | python3 -m json.tool`,
    },
  ];

  const healthQueries = services.map((s) =>
    // eslint-disable-next-line react-hooks/rules-of-hooks
    useQuery<string>({
      queryKey: ['svc-health', s.healthProxy],
      queryFn: () =>
        fetch(s.healthProxy).then((r) => {
          if (!r.ok) throw new Error('unhealthy');
          return r.text();
        }),
      refetchInterval: 5000,
      retry: 0,
    }),
  );

  const [copied, setCopied] = useState<string | null>(null);

  function copy(code: string, label: string) {
    navigator.clipboard.writeText(code.replace(/\\\n/g, '\\\n'));
    setCopied(label);
    setTimeout(() => setCopied(null), 2000);
  }

  return (
    <div className="space-y-6">
      {/* Service health links */}
      <div className="card p-5">
        <h2 className="mb-4 font-semibold text-gray-900">Services</h2>
        <div className="grid gap-3 sm:grid-cols-2">
          {services.map((s, i) => {
            const q = healthQueries[i];
            const status = q.isLoading ? 'checking' : q.isError ? 'down' : 'up';
            return (
              <a
                key={s.name}
                href={s.url}
                target="_blank"
                rel="noreferrer"
                className="flex items-start gap-3 rounded-xl border border-gray-100 p-3 transition hover:border-brand-300 hover:bg-brand-50"
              >
                <span
                  className={`mt-1.5 h-2.5 w-2.5 shrink-0 rounded-full ${
                    status === 'up'
                      ? 'bg-green-500'
                      : status === 'down'
                        ? 'bg-red-500'
                        : 'animate-pulse bg-gray-300'
                  }`}
                />
                <div className="min-w-0 flex-1">
                  <div className="flex items-center gap-2">
                    <p className="font-semibold text-gray-900">{s.name}</p>
                    {status === 'up' && (
                      <span className="rounded-full bg-green-100 px-1.5 py-0.5 text-xs font-medium text-green-700">
                        healthy
                      </span>
                    )}
                    {status === 'down' && (
                      <span className="rounded-full bg-red-100 px-1.5 py-0.5 text-xs font-medium text-red-700">
                        down
                      </span>
                    )}
                  </div>
                  <p className="text-xs text-gray-500">{s.desc}</p>
                  <p className="mt-1 font-mono text-xs text-brand-500">:{s.port}</p>
                </div>
                <span className="mt-0.5 shrink-0 text-base text-gray-400">↗</span>
              </a>
            );
          })}
        </div>
      </div>

      {/* Debug tools */}
      <div className="card p-5">
        <h2 className="mb-4 font-semibold text-gray-900">Debug Tools & Connections</h2>
        <div className="space-y-3">
          {tools.map((t) => (
            <div key={t.name} className="flex items-start gap-3 rounded-xl border border-gray-100 p-3">
              <span className="mt-0.5 text-xl">{t.emoji}</span>
              <div className="flex-1">
                <p className="font-semibold text-gray-900">{t.name}</p>
                <p className="text-xs text-gray-500">{t.desc}</p>
                <code className="mt-1 block break-all font-mono text-xs text-gray-400">{t.url}</code>
              </div>
              {t.url.startsWith('http') && (
                <a
                  href={t.url}
                  target="_blank"
                  rel="noreferrer"
                  className="btn-secondary shrink-0 px-2 py-1 text-xs"
                >
                  Open ↗
                </a>
              )}
            </div>
          ))}
        </div>
      </div>

      {/* CLI cheatsheet */}
      <div className="card overflow-hidden">
        <div className="border-b border-gray-100 px-5 py-4">
          <h2 className="font-semibold text-gray-900">CLI Cheatsheet</h2>
          <p className="mt-0.5 text-xs text-gray-500">Run in bash / zsh</p>
        </div>
        <div className="divide-y divide-gray-50">
          {cliSnippets.map((s) => (
            <div key={s.label} className="px-5 py-4">
              <div className="mb-2 flex items-center justify-between">
                <p className="text-sm font-medium text-gray-700">{s.label}</p>
                <button
                  onClick={() => copy(s.code, s.label)}
                  className="btn-secondary px-2 py-0.5 text-xs"
                >
                  {copied === s.label ? '✓ Copied' : 'Copy'}
                </button>
              </div>
              <pre className="overflow-x-auto whitespace-pre rounded-lg bg-gray-900 px-4 py-3 text-xs text-green-400">
                {s.code}
              </pre>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}

// ---------- Main page ----------
type TabId = 'overview' | 'kafka' | 'debug';

export default function StatsPage() {
  const [tab, setTab] = useState<TabId>('overview');

  const { data: orders = [] } = useQuery<Order[]>({
    queryKey: ['orders'],
    queryFn: ordersApi.listMine,
    refetchInterval: 2000,
  });

  return (
    <main className="mx-auto max-w-5xl px-4 py-8">
      <div className="mb-6">
        <h1 className="text-2xl font-bold text-gray-900">Stats & Debug</h1>
        <p className="mt-1 text-sm text-gray-500">
          Live view into the TrueMarketplace event-driven architecture
        </p>
      </div>

      <div className="mb-6 flex w-fit gap-2 rounded-xl bg-gray-100 p-1">
        <Tab active={tab === 'overview'} onClick={() => setTab('overview')}>
          📊 Overview
        </Tab>
        <Tab active={tab === 'kafka'} onClick={() => setTab('kafka')}>
          📨 Kafka
        </Tab>
        <Tab active={tab === 'debug'} onClick={() => setTab('debug')}>
          🛠 Debug
        </Tab>
      </div>

      {tab === 'overview' && <OverviewTab orders={orders} />}
      {tab === 'kafka' && <KafkaTab />}
      {tab === 'debug' && <DebugTab />}
    </main>
  );
}
