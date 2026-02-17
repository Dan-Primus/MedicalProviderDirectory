import { useState, useEffect } from 'react';
import api from '../services/api.js';

export default function ImageReview() {
  const [images, setImages] = useState([]);
  const [pagination, setPagination] = useState({});
  const [loading, setLoading] = useState(true);
  const [filter, setFilter] = useState('pending');

  const load = async (page=1) => { setLoading(true); try { const d = await api.getImages({status:filter,page,limit:12}); setImages(d.images); setPagination(d.pagination); } catch(e){} finally { setLoading(false); } };
  useEffect(() => { load(); }, [filter]);

  const approve = async id => { try { await api.approveImage(id); load(pagination.page); } catch(e){ alert(e.message); } };
  const reject = async id => { const n=prompt('Reason:'); try { await api.rejectImage(id,n); load(pagination.page); } catch(e){ alert(e.message); } };
  const approveAll = async () => { if(!confirm('Approve ALL pending?')) return; try { const r = await api.approveAllImages(); alert(`${r.count} approved!`); load(); } catch(e){ alert(e.message); } };
  const name = i => i.entityType===2?(i.organizationName||i.lastName):[i.firstName,i.lastName,i.credentials].filter(Boolean).join(' ');
  const badge = s => { const c={pending:'bg-yellow-100 text-yellow-700',approved:'bg-green-100 text-green-700',published:'bg-blue-100 text-blue-700',rejected:'bg-red-100 text-red-700'}; return <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${c[s]||'bg-gray-100'}`}>{s}</span>; };

  return (<div>
    <div className="flex items-center justify-between mb-8">
      <div><h1 className="text-2xl font-bold text-gray-900">Review Images</h1><p className="text-gray-500 mt-1">Review and approve uploaded provider images</p></div>
      {filter==='pending'&&images.length>0&&<button onClick={approveAll} className="bg-green-600 text-white px-4 py-2 rounded-lg text-sm font-medium hover:bg-green-700">✅ Approve All</button>}
    </div>
    <div className="flex gap-2 mb-6">{['pending','approved','published','rejected'].map(s=><button key={s} onClick={()=>setFilter(s)} className={`px-4 py-2 rounded-lg text-sm font-medium ${filter===s?'bg-brand-600 text-white':'bg-white border border-gray-200 text-gray-600 hover:bg-gray-50'}`}>{s[0].toUpperCase()+s.slice(1)}</button>)}</div>
    {loading?<div className="flex justify-center py-10"><div className="animate-spin rounded-full h-8 w-8 border-2 border-brand-600 border-t-transparent"/></div>
    :images.length===0?<div className="bg-white border border-gray-200 rounded-xl p-10 text-center text-gray-500">No {filter} images.</div>
    :<><div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">{images.map(img=><div key={img.id} className="bg-white border border-gray-200 rounded-xl overflow-hidden">
      <div className="aspect-[4/3] bg-gray-100 relative"><img src={img.filePath} alt={name(img)} className="w-full h-full object-cover" onError={e=>{e.target.src='data:image/svg+xml,<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 400 300"><rect fill="%23f3f4f6" width="400" height="300"/><text fill="%239ca3af" font-size="14" x="50%" y="50%" text-anchor="middle" dy=".3em">No Preview</text></svg>';}}/>
        <div className="absolute top-2 right-2">{badge(img.status)}</div></div>
      <div className="p-4"><p className="font-semibold text-sm text-gray-900">{name(img)}</p><p className="text-xs text-gray-500 mt-0.5">NPI: {img.npi} · {img.specialtyGroup}</p>
        {img.status==='pending'&&<div className="flex gap-2 mt-3"><button onClick={()=>approve(img.id)} className="flex-1 bg-green-100 text-green-700 py-1.5 rounded-lg text-sm font-medium hover:bg-green-200">Approve</button><button onClick={()=>reject(img.id)} className="flex-1 bg-red-100 text-red-700 py-1.5 rounded-lg text-sm font-medium hover:bg-red-200">Reject</button></div>}
      </div></div>)}</div>
    {pagination.totalPages>1&&<div className="flex justify-center gap-2 mt-6">{Array.from({length:pagination.totalPages},(_,i)=>i+1).map(pg=><button key={pg} onClick={()=>load(pg)} className={`px-3 py-1.5 rounded-lg text-sm ${pagination.page===pg?'bg-brand-600 text-white':'bg-white border border-gray-200'}`}>{pg}</button>)}</div>}
    </>}
  </div>);
}
