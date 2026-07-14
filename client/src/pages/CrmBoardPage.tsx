import { useState, useCallback, useEffect } from 'react';
import api from '@/lib/api';
import { Button } from '@/components/ui/Button';
import { Input } from '@/components/ui/Input';
import { Modal } from '@/components/ui/Modal';
import { Spinner } from '@/components/ui/Spinner';
import { Badge } from '@/components/ui/Badge';
import type { PaginatedList } from '@/types/common';

interface LeadDto {
  id: string; name: string; phone: string; carInterest: string | null;
  stage: string; createdAt: string;
}

const stages = ['New', 'Contacted', 'TestDrive', 'Negotiation', 'Won', 'Lost'];

const stageBadges: Record<string, 'info' | 'warning' | 'default' | 'success' | 'error'> = {
  New: 'info', Contacted: 'warning', TestDrive: 'default',
  Negotiation: 'warning', Won: 'success', Lost: 'error',
};

export function CrmBoardPage() {
  const [leads, setLeads] = useState<LeadDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [dealModal, setDealModal] = useState<{ leadId: string; stage: string } | null>(null);
  const [salePrice, setSalePrice] = useState('');
  const [margin, setMargin] = useState('');
  const [saving, setSaving] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const res = await api.get<PaginatedList<LeadDto>>('/leads', { params: { pageSize: 100 } });
      setLeads(res.data.data);
    } catch { /* ignore */ }
    finally { setLoading(false); }
  }, []);

  useEffect(() => { load(); }, [load]);

  const handleStageChange = async (leadId: string, newStage: string) => {
    if (newStage === 'Won') {
      setDealModal({ leadId, stage: newStage });
      return;
    }
    try {
      await api.patch(`/leads/${leadId}/stage`, { stage: newStage });
      load();
    } catch { /* ignore */ }
  };

  const handleDealCreate = async () => {
    if (!dealModal) return;
    setSaving(true);
    try {
      await api.patch(`/leads/${dealModal.leadId}/stage`, { stage: 'Won' });
      await api.post(`/leads/${dealModal.leadId}/deal`, { salePrice: Number(salePrice), margin: Number(margin) });
      setDealModal(null);
      setSalePrice('');
      setMargin('');
      load();
    } catch { /* ignore */ }
    finally { setSaving(false); }
  };

  if (loading) return <div className="flex justify-center py-12"><Spinner size="lg" /></div>;

  return (
    <div className="space-y-6">
      <h1 className="text-xl font-semibold text-gray-900">CRM Board</h1>
      <div className="grid grid-cols-6 gap-4">
        {stages.map(stage => (
          <div key={stage} className="bg-gray-50 rounded-lg p-3">
            <h3 className="text-sm font-medium text-gray-700 mb-3 text-center">{stage}</h3>
            <div className="space-y-2">
              {leads.filter(l => l.stage === stage).map(lead => (
                <div key={lead.id} className="bg-white rounded-md shadow-sm p-3 text-xs space-y-1">
                  <p className="font-medium text-gray-900">{lead.name}</p>
                  <p className="text-gray-500">{lead.phone}</p>
                  {lead.carInterest && <p className="text-gray-500">{lead.carInterest}</p>}
                  <Badge variant={stageBadges[lead.stage] || 'default'}>{lead.stage}</Badge>
                  <div className="pt-2">
                    <select
                      className="block w-full rounded border border-gray-300 px-2 py-1 text-xs"
                      value=""
                      onChange={e => e.target.value && handleStageChange(lead.id, e.target.value)}
                    >
                      <option value="">Move to...</option>
                      {stage !== 'Won' && stage !== 'Lost' && stages.filter(s => s !== stage).map(s => (
                        <option key={s} value={s}>{s}</option>
                      ))}
                    </select>
                  </div>
                </div>
              ))}
            </div>
          </div>
        ))}
      </div>

      <Modal open={!!dealModal} onClose={() => setDealModal(null)} title="Create Deal">
        <div className="space-y-4">
          <Input label="Sale Price" type="number" value={salePrice} onChange={e => setSalePrice(e.target.value)} />
          <Input label="Margin" type="number" value={margin} onChange={e => setMargin(e.target.value)} />
          <div className="flex justify-end gap-2">
            <Button variant="secondary" onClick={() => setDealModal(null)}>Cancel</Button>
            <Button loading={saving} onClick={handleDealCreate}>Create Deal</Button>
          </div>
        </div>
      </Modal>
    </div>
  );
}