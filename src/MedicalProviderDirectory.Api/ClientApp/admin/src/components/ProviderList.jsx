import { useState, useEffect } from 'react';
import api from '../services/api.js';

const SPECS = { PRIMARY_CARE:'🩺 Primary Care', PEDIATRICS:'👶 Pediatrics', OBGYN:'🤰 Women\'s Health', SURGERY_ORTHO:'🔬 Surgery & Ortho', CARDIOLOGY:'❤️ Cardiology', MENTAL_HEALTH:'🧠 Mental Health', DENTISTRY:'🦷 Dentistry', PHYSICAL_THERAPY:'🏃 Physical Therapy', RADIOLOGY:'📡 Radiology', NURSING:'👩‍⚕️ Nursing', PHARMACY:'💊 Pharmacy', EMERGENCY:'🚑 Emergency', ORGANIZATION:'🏥 Organization' };

export default function ProviderList() {
  const [providers, setProviders] = useState([]);
  const [pagination, setPagination] = useState({});
  const [loading, setLoading] = useState(true);
  const [statusF, setStatusF] = useState('');
  const [specF, setSpecF] = useState('');

  const load = async (page=1) => { setLoading(true); try { const p={page,limit:20}; if(statusF)p.status=statusF; if(specF)p.specialty=specF; const d = await api.getProviders(p); setProviders(d.providers); setPagination(d.pagination); } catch(e){} finally { setLoading(false); } };
  useEffect(() => { load(); }, [statusF, specF]);

  const name = p => p.entityType===2?(p.organizationName||p.lastName):[p.firstName,p.lastName].filter(Boolean).join(' ');
  const badge = s => { const c={active:'bg-blue-100 text-blue-700',published:'bg-green-100 text-green-700',inactive:'bg-gray-100 text-gray-500'}; return <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${c[s]||'bg-gray-100'}`}>{s}</span>; };

  return (<div>
    <h1 className="text-2xl font-bold text-gray-900 mb-2">Providers</h1>
    <p className="text-gray-500 mb-6">Manage all providers in the directory</p>
    <div className="flex gap-3 mb-6 flex-wrap">
      <select value={statusF} onChange={e=>setStatusF(e.target.value)} className="bg-white border border-gray-200 rounded-lg px-3 py-2 text-sm"><option value="">All Status</option><option value="active">Active</option><option value="published">Published</option><option value="inactive">Inactive</option></select>
      <select value={specF} onChange={e=>setSpecF(e.target.value)} className="bg-white border border-gray-200 rounded-lg px-3 py-2 text-sm"><option value="">All Specialties</option>{Object.entries(SPECS).map(([k,l])=><option key={k} value={k}>{l}</option>)}</select>
      {pagination.total!==undefined&&<span className="self-center text-sm text-gray-500">{pagination.total} providers</span>}
    </div>
    {loading?<div className="flex justify-center py-10"><div className="animate-spin rounded-full h-8 w-8 border-2 border-brand-600 border-t-transparent"/></div>
    :providers.length===0?<div className="bg-white border border-gray-200 rounded-xl p-10 text-center text-gray-500">No providers found.</div>
    :<><div className="bg-white border border-gray-200 rounded-xl overflow-hidden"><table className="w-full text-sm"><thead><tr className="bg-gray-50 border-b border-gray-200"><th className="text-left px-4 py-3 font-medium text-gray-600">Provider</th><th className="text-left px-4 py-3 font-medium text-gray-600">NPI</th><th className="text-left px-4 py-3 font-medium text-gray-600">Specialty</th><th className="text-left px-4 py-3 font-medium text-gray-600">Location</th><th className="text-left px-4 py-3 font-medium text-gray-600">Status</th><th className="text-left px-4 py-3 font-medium text-gray-600">Image</th></tr></thead>
      <tbody>{providers.map(p=><tr key={p.npi} className="border-b border-gray-100 hover:bg-gray-50"><td className="px-4 py-3"><p className="font-medium text-gray-900">{name(p)}</p>{p.credentials&&<p className="text-xs text-gray-400">{p.credentials}</p>}</td><td className="px-4 py-3 font-mono text-xs text-gray-500">{p.npi}</td><td className="px-4 py-3 text-xs">{SPECS[p.specialtyGroup]||p.specialtyGroup}</td><td className="px-4 py-3 text-xs text-gray-500">{[p.city,p.state].filter(Boolean).join(', ')}</td><td className="px-4 py-3">{badge(p.status)}</td><td className="px-4 py-3">{p.imageCount>0?<span className="text-green-600 text-xs font-medium">✅ Yes</span>:<span className="text-gray-400 text-xs">No</span>}</td></tr>)}</tbody></table></div>
    {pagination.totalPages>1&&<div className="flex justify-center gap-2 mt-6"><button onClick={()=>load(pagination.page-1)} disabled={pagination.page<=1} className="px-3 py-1.5 rounded-lg text-sm bg-white border border-gray-200 disabled:opacity-50">← Prev</button><span className="self-center text-sm text-gray-500">Page {pagination.page}/{pagination.totalPages}</span><button onClick={()=>load(pagination.page+1)} disabled={pagination.page>=pagination.totalPages} className="px-3 py-1.5 rounded-lg text-sm bg-white border border-gray-200 disabled:opacity-50">Next →</button></div>}
    </>}
  </div>);
}
