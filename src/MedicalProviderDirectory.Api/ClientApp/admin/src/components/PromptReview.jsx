import { useState, useEffect } from 'react';
import api from '../services/api.js';

export default function PromptReview() {
  const [prompts, setPrompts] = useState([]);
  const [pagination, setPagination] = useState({});
  const [loading, setLoading] = useState(true);
  const [statusFilter, setStatusFilter] = useState('pending');
  const [editingId, setEditingId] = useState(null);
  const [editText, setEditText] = useState('');
  const [editNeg, setEditNeg] = useState('');

  const load = async (page=1) => { setLoading(true); try { const d = await api.getPrompts({status:statusFilter,page,limit:10}); setPrompts(d.prompts); setPagination(d.pagination); } catch(e){} finally { setLoading(false); } };
  useEffect(() => { load(); }, [statusFilter]);

  const approve = async id => { try { await api.approvePrompt(id); load(pagination.page); } catch(e){ alert(e.message); } };
  const reject = async id => { const n=prompt('Reason:'); try { await api.rejectPrompt(id,n); load(pagination.page); } catch(e){ alert(e.message); } };
  const edit = p => { setEditingId(p.id); setEditText(p.promptText); setEditNeg(p.negativePrompt||''); };
  const saveEdit = async () => { try { await api.editPrompt(editingId,editText,editNeg); setEditingId(null); load(pagination.page); } catch(e){ alert(e.message); } };
  const approveAll = async () => { if(!confirm('Approve ALL pending?')) return; try { const r = await api.approveAllPrompts(); alert(`${r.count} approved!`); load(); } catch(e){ alert(e.message); } };
  const name = p => p.entityType===2?(p.organizationName||p.lastName):[p.firstName,p.lastName,p.credentials].filter(Boolean).join(' ');
  const badge = s => { const c={pending:'bg-yellow-100 text-yellow-700',approved:'bg-green-100 text-green-700',rejected:'bg-red-100 text-red-700',edited:'bg-blue-100 text-blue-700'}; return <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${c[s]||'bg-gray-100'}`}>{s}</span>; };

  return (<div>
    <div className="flex items-center justify-between mb-8">
      <div><h1 className="text-2xl font-bold text-gray-900">Review Prompts</h1><p className="text-gray-500 mt-1">Review and approve AI image prompts</p></div>
      {statusFilter==='pending'&&prompts.length>0&&<button onClick={approveAll} className="bg-green-600 text-white px-4 py-2 rounded-lg text-sm font-medium hover:bg-green-700">✅ Approve All</button>}
    </div>
    <div className="flex gap-2 mb-6">{['pending','approved','rejected','edited'].map(s=><button key={s} onClick={()=>setStatusFilter(s)} className={`px-4 py-2 rounded-lg text-sm font-medium ${statusFilter===s?'bg-brand-600 text-white':'bg-white border border-gray-200 text-gray-600 hover:bg-gray-50'}`}>{s[0].toUpperCase()+s.slice(1)}</button>)}</div>
    {loading?<div className="flex justify-center py-10"><div className="animate-spin rounded-full h-8 w-8 border-2 border-brand-600 border-t-transparent"/></div>
    :prompts.length===0?<div className="bg-white border border-gray-200 rounded-xl p-10 text-center text-gray-500">No {statusFilter} prompts.</div>
    :<div className="space-y-4">{prompts.map(p=><div key={p.id} className="bg-white border border-gray-200 rounded-xl p-5">
      <div className="flex items-start justify-between mb-3">
        <div><span className="font-semibold text-gray-900">{name(p)}</span><span className="text-gray-400 text-sm ml-2">NPI: {p.npi}</span><div className="flex items-center gap-2 mt-1">{badge(p.status)}<span className="text-xs text-gray-400">{p.specialtyGroup}</span></div></div>
        {p.status==='pending'&&<div className="flex gap-2"><button onClick={()=>approve(p.id)} className="bg-green-100 text-green-700 px-3 py-1.5 rounded-lg text-sm font-medium hover:bg-green-200">Approve</button><button onClick={()=>edit(p)} className="bg-blue-100 text-blue-700 px-3 py-1.5 rounded-lg text-sm font-medium hover:bg-blue-200">Edit</button><button onClick={()=>reject(p.id)} className="bg-red-100 text-red-700 px-3 py-1.5 rounded-lg text-sm font-medium hover:bg-red-200">Reject</button></div>}
      </div>
      {editingId===p.id?<div className="space-y-3"><div><label className="block text-sm font-medium text-gray-700 mb-1">Prompt</label><textarea value={editText} onChange={e=>setEditText(e.target.value)} rows={4} className="w-full border border-gray-300 rounded-lg p-3 text-sm focus:ring-2 focus:ring-brand-500 outline-none"/></div><div><label className="block text-sm font-medium text-gray-700 mb-1">Negative</label><textarea value={editNeg} onChange={e=>setEditNeg(e.target.value)} rows={2} className="w-full border border-gray-300 rounded-lg p-3 text-sm outline-none"/></div><div className="flex gap-2"><button onClick={saveEdit} className="bg-brand-600 text-white px-4 py-2 rounded-lg text-sm font-medium">Save</button><button onClick={()=>setEditingId(null)} className="bg-gray-200 text-gray-700 px-4 py-2 rounded-lg text-sm font-medium">Cancel</button></div></div>
      :<><div className="bg-gray-50 rounded-lg p-3 text-sm text-gray-700 leading-relaxed">{p.promptText}</div>{p.negativePrompt&&<div className="mt-2 bg-red-50 rounded-lg p-3 text-sm text-red-600"><span className="font-medium">Negative:</span> {p.negativePrompt}</div>}</>}
    </div>)}
    {pagination.totalPages>1&&<div className="flex justify-center gap-2 mt-6">{Array.from({length:pagination.totalPages},(_,i)=>i+1).map(pg=><button key={pg} onClick={()=>load(pg)} className={`px-3 py-1.5 rounded-lg text-sm ${pagination.page===pg?'bg-brand-600 text-white':'bg-white border border-gray-200'}`}>{pg}</button>)}</div>}
    </div>}
  </div>);
}
