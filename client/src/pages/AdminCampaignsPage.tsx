import { useState, useCallback, useEffect } from 'react';
import api from '@/lib/api';
import { Button } from '@/components/ui/Button';
import { Input } from '@/components/ui/Input';
import { Modal } from '@/components/ui/Modal';
import { TableSkeleton } from '@/components/ui/TableSkeleton';
import { EmptyState } from '@/components/ui/EmptyState';
import { Pagination } from '@/components/ui/Pagination';
import type { DropdownItem, PaginatedList } from '@/types/common';

interface CampaignDto {
  id: string; name: string; sourceId: string; sourceName: string;
  utmCampaignTag: string; externalCampaignId: string | null;
}

export function AdminCampaignsPage() {
  const [data, setData] = useState<PaginatedList<CampaignDto> | null>(null);
  const [loading, setLoading] = useState(true);
  const [formOpen, setFormOpen] = useState(false);
  const [linkModal, setLinkModal] = useState<{ campaignId: string; url: string } | null>(null);
  const [form, setForm] = useState({ name: '', sourceId: '', utmCampaignTag: '' });
  const [saving, setSaving] = useState(false);
  const [page, setPage] = useState(1);
  const [sources, setSources] = useState<DropdownItem[]>([]);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const [campRes, srcRes] = await Promise.all([
        api.get<PaginatedList<CampaignDto>>('/campaigns', { params: { pageNumber: page, pageSize: 10 } }),
        api.get<DropdownItem[]>('/sources/dropdown'),
      ]);
      setData(campRes.data);
      setSources(srcRes.data);
    } catch { /* ignore */ }
    finally { setLoading(false); }
  }, [page]);

  useEffect(() => { load(); }, [load]);

  const handleCreate = async () => {
    setSaving(true);
    try {
      await api.post('/campaigns', form);
      setFormOpen(false);
      setForm({ name: '', sourceId: '', utmCampaignTag: '' });
      load();
    } catch { /* ignore */ }
    finally { setSaving(false); }
  };

  const handleGenerateLink = async (campaignId: string) => {
    try {
      const res = await api.post(`/campaigns/${campaignId}/tracked-links`, { salesRepId: '00000000-0000-0000-0000-000000000001' });
      setLinkModal({ campaignId, url: res.data.shareableUrl });
    } catch { /* ignore */ }
  };

  const copyToClipboard = () => {
    if (linkModal) navigator.clipboard.writeText(linkModal.url);
  };

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h1 className="text-xl font-semibold text-gray-900">Campaigns</h1>
        <Button onClick={() => setFormOpen(true)}>Add Campaign</Button>
      </div>

      {loading ? <TableSkeleton rows={5} cols={4} />
      : !data?.data.length ? <EmptyState message="No campaigns found" />
      : <>
          <table className="w-full text-sm">
            <thead className="bg-gray-50">
              <tr>
                <th className="px-4 py-3 text-left font-medium text-gray-500">Name</th>
                <th className="px-4 py-3 text-left font-medium text-gray-500">Source</th>
                <th className="px-4 py-3 text-left font-medium text-gray-500">UTM Tag</th>
                <th className="px-4 py-3 text-right font-medium text-gray-500">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100">
              {data.data.map(c => (
                <tr key={c.id} className="hover:bg-gray-50">
                  <td className="px-4 py-3">{c.name}</td>
                  <td className="px-4 py-3">{c.sourceName}</td>
                  <td className="px-4 py-3">{c.utmCampaignTag}</td>
                  <td className="px-4 py-3 text-right">
                    <Button variant="ghost" size="sm" onClick={() => handleGenerateLink(c.id)}>Generate Link</Button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          <Pagination currentPage={data.pageNumber} totalPages={data.totalPages} onPageChange={setPage} />
        </>}

      <Modal open={formOpen} onClose={() => setFormOpen(false)} title="Add Campaign">
        <div className="space-y-4">
          <Input label="Campaign Name" value={form.name} onChange={e => setForm(f => ({ ...f, name: e.target.value }))} />
          <div>
            <label className="block text-sm font-medium text-gray-700 mb-1">Source *</label>
            <select className="block w-full rounded-md border border-gray-300 px-3 py-2 text-sm"
              value={form.sourceId} onChange={e => setForm(f => ({ ...f, sourceId: e.target.value }))}>
              <option value="">Select source...</option>
              {sources.map(s => <option key={s.id} value={s.id}>{s.label}</option>)}
            </select>
          </div>
          <Input label="UTM Campaign Tag" value={form.utmCampaignTag} onChange={e => setForm(f => ({ ...f, utmCampaignTag: e.target.value }))} placeholder="e.g. summer_sale" />
          <div className="flex justify-end gap-2">
            <Button variant="secondary" onClick={() => setFormOpen(false)}>Cancel</Button>
            <Button loading={saving} onClick={handleCreate} disabled={!form.name || !form.sourceId}>Save</Button>
          </div>
        </div>
      </Modal>

      <Modal open={!!linkModal} onClose={() => setLinkModal(null)} title="Tracked Link Generated">
        <div className="space-y-4">
          <p className="text-sm text-gray-600">Share this link to track clicks:</p>
          <div className="flex gap-2">
            <input className="flex-1 rounded-md border border-gray-300 px-3 py-2 text-sm bg-gray-50" readOnly value={linkModal?.url ?? ''} />
            <Button variant="secondary" onClick={copyToClipboard}>Copy</Button>
          </div>
        </div>
      </Modal>
    </div>
  );
}