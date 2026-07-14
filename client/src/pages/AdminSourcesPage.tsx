import { useState, useCallback, useEffect } from 'react';
import api from '@/lib/api';
import { Button } from '@/components/ui/Button';
import { Input } from '@/components/ui/Input';
import { Modal } from '@/components/ui/Modal';
import { TableSkeleton } from '@/components/ui/TableSkeleton';
import { EmptyState } from '@/components/ui/EmptyState';
import { Pagination } from '@/components/ui/Pagination';
import type { PaginatedList } from '@/types/common';

interface SourceDto { id: string; name: string; }

export function AdminSourcesPage() {
  const [data, setData] = useState<PaginatedList<SourceDto> | null>(null);
  const [loading, setLoading] = useState(true);
  const [formOpen, setFormOpen] = useState(false);
  const [name, setName] = useState('');
  const [saving, setSaving] = useState(false);
  const [page, setPage] = useState(1);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const res = await api.get<PaginatedList<SourceDto>>('/sources', { params: { pageNumber: page, pageSize: 10 } });
      setData(res.data);
    } catch { /* ignore */ }
    finally { setLoading(false); }
  }, [page]);

  useEffect(() => { load(); }, [load]);

  const handleCreate = async () => {
    setSaving(true);
    try {
      await api.post('/sources', { name });
      setFormOpen(false);
      setName('');
      load();
    } catch { /* ignore */ }
    finally { setSaving(false); }
  };

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h1 className="text-xl font-semibold text-gray-900">Sources</h1>
        <Button onClick={() => setFormOpen(true)}>Add Source</Button>
      </div>

      {loading ? <TableSkeleton rows={5} cols={2} />
      : !data?.data.length ? <EmptyState message="No sources found" />
      : <>
          <table className="w-full text-sm">
            <thead className="bg-gray-50">
              <tr>
                <th className="px-4 py-3 text-left font-medium text-gray-500">Name</th>
                <th className="px-4 py-3 text-right font-medium text-gray-500">ID</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100">
              {data.data.map(s => (
                <tr key={s.id} className="hover:bg-gray-50">
                  <td className="px-4 py-3">{s.name}</td>
                  <td className="px-4 py-3 text-right text-gray-400 text-xs">{s.id.slice(0, 8)}...</td>
                </tr>
              ))}
            </tbody>
          </table>
          <Pagination currentPage={data.pageNumber} totalPages={data.totalPages} onPageChange={setPage} />
        </>}

      <Modal open={formOpen} onClose={() => setFormOpen(false)} title="Add Source">
        <div className="space-y-4">
          <Input label="Source Name" value={name} onChange={e => setName(e.target.value)} placeholder="e.g. Facebook" />
          <div className="flex justify-end gap-2">
            <Button variant="secondary" onClick={() => setFormOpen(false)}>Cancel</Button>
            <Button loading={saving} onClick={handleCreate}>Save</Button>
          </div>
        </div>
      </Modal>
    </div>
  );
}