import { useState } from 'react';

export function DashboardPage() {
  const [view] = useState<'firstTouch' | 'lastTouch'>('firstTouch');

  return (
    <div className="space-y-6">
      <h1 className="text-xl font-semibold text-gray-900">Dashboard</h1>
      <p className="text-sm text-gray-500">
        Dashboard data will appear here. Viewing: {view === 'firstTouch' ? 'First Touch' : 'Last Touch'} attribution.
      </p>
    </div>
  );
}