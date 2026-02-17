import { useState, useEffect, useCallback } from 'react';

const API = '/api/public';
const SPECS = {
  PRIMARY_CARE:{name:'Primary Care',icon:'🩺',color:'bg-green-100 text-green-700'},
  PEDIATRICS:{name:'Pediatrics',icon:'👶',color:'bg-sky-100 text-sky-700'},
  OBGYN:{name:"Women's Health",icon:'🤰',color:'bg-pink-100 text-pink-700'},
  SURGERY_ORTHO:{name:'Surgery & Ortho',icon:'🔬',color:'bg-blue-100 text-blue-700'},
  CARDIOLOGY:{name:'Cardiology',icon:'❤️',color:'bg-red-100 text-red-700'},
  MENTAL_HEALTH:{name:'Mental Health',icon:'🧠',color:'bg-emerald-100 text-emerald-700'},
  DENTISTRY:{name:'Dentistry',icon:'🦷',color:'bg-cyan-100 text-cyan-700'},
  PHYSICAL_THERAPY:{name:'Physical Therapy',icon:'🏃',color:'bg-orange-100 text-orange-700'},
  RADIOLOGY:{name:'Radiology',icon:'📡',color:'bg-indigo-100 text-indigo-700'},
  NURSING:{name:'Nursing',icon:'👩‍⚕️',color:'bg-purple-100 text-purple-700'},
  PHARMACY:{name:'Pharmacy',icon:'💊',color:'bg-teal-100 text-teal-700'},
  EMERGENCY:{name:'Emergency',icon:'🚑',color:'bg-amber-100 text-amber-700'},
  ORGANIZATION:{name:'Organization',icon:'🏥',color:'bg-slate-100 text-slate-700'},
};

function Card({ provider, onClick }) {
  const s = SPECS[provider.specialtyGroup]||SPECS.PRIMARY_CARE;
  const nm = provider.entityType===2?(provider.organizationName||provider.lastName):[provider.firstName,provider.lastName].filter(Boolean).join(' ');
  const loc = [provider.city,provider.state].filter(Boolean).join(', ');
  return (
    <div onClick={()=>onClick(provider)} className="bg-white rounded-2xl border border-gray-200 overflow-hidden cursor-pointer hover:shadow-lg hover:-translate-y-1 transition-all duration-200">
      <div className="aspect-[4/3] bg-gradient-to-br from-gray-100 to-gray-50 relative overflow-hidden">
        {provider.imagePath?<img src={provider.imagePath} alt={nm} className="w-full h-full object-cover" loading="lazy" onError={e=>{e.target.style.display='none'}}/>
        :<div className="w-full h-full flex items-center justify-center"><span className="text-6xl opacity-40">{s.icon}</span></div>}
        <div className="absolute top-3 left-3"><span className={`px-2.5 py-1 rounded-full text-xs font-semibold ${s.color}`}>{s.icon} {s.name}</span></div>
      </div>
      <div className="p-4">
        <h3 className="font-bold text-gray-900 text-lg leading-tight">{nm}</h3>
        {provider.credentials&&<p className="text-sm text-gray-500 mt-0.5">{provider.credentials}</p>}
        {loc&&<p className="text-sm text-gray-500 mt-2 flex items-center gap-1.5">📍 {loc} {provider.zip&&<span className="text-gray-400">{provider.zip}</span>}</p>}
        {provider.phone&&<p className="text-sm text-primary-600 font-medium mt-1.5">📞 {provider.phone}</p>}
      </div>
    </div>
  );
}

function Modal({ provider, onClose }) {
  if (!provider) return null;
  const s = SPECS[provider.specialtyGroup]||SPECS.PRIMARY_CARE;
  const nm = provider.entityType===2?(provider.organizationName||provider.lastName):[provider.firstName,provider.lastName].filter(Boolean).join(' ');
  return (
    <div className="fixed inset-0 bg-black/50 flex items-center justify-center z-50 p-4" onClick={onClose}>
      <div className="bg-white rounded-2xl max-w-lg w-full max-h-[90vh] overflow-y-auto" onClick={e=>e.stopPropagation()}>
        <div className="aspect-[4/3] bg-gradient-to-br from-gray-100 to-gray-50 relative rounded-t-2xl overflow-hidden">
          {provider.imagePath?<img src={provider.imagePath} alt={nm} className="w-full h-full object-cover"/>
          :<div className="w-full h-full flex items-center justify-center"><span className="text-8xl opacity-30">{s.icon}</span></div>}
          <button onClick={onClose} className="absolute top-3 right-3 bg-white/90 rounded-full p-2 hover:bg-white">✕</button>
        </div>
        <div className="p-6">
          <span className={`inline-block px-3 py-1 rounded-full text-xs font-semibold ${s.color} mb-3`}>{s.icon} {s.name}</span>
          <h2 className="text-2xl font-bold text-gray-900">{nm}</h2>
          {provider.credentials&&<p className="text-gray-500 mt-1">{provider.credentials}</p>}
          <div className="mt-6 space-y-3">
            {(provider.city||provider.state)&&<div><p className="text-gray-900 font-medium">📍 Location</p><p className="text-gray-500 text-sm">{[provider.city,provider.state,provider.zip].filter(Boolean).join(', ')}</p></div>}
            {provider.phone&&<div><p className="text-gray-900 font-medium">📞 Phone</p><a href={`tel:${provider.phone}`} className="text-primary-600 hover:underline text-sm">{provider.phone}</a></div>}
            <div><p className="text-gray-900 font-medium">🆔 NPI</p><p className="text-gray-500 text-sm font-mono">{provider.npi}</p></div>
          </div>
        </div>
      </div>
    </div>
  );
}

export default function App() {
  const [providers, setProviders] = useState([]);
  const [specialties, setSpecialties] = useState([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [selSpec, setSelSpec] = useState('');
  const [selected, setSelected] = useState(null);
  const [pagination, setPagination] = useState({});
  const [stats, setStats] = useState({providers:0,specialties:0});

  const fetchProviders = useCallback(async (page=1) => {
    setLoading(true);
    try {
      let url;
      if (search.trim()) url = `${API}/search?q=${encodeURIComponent(search)}&page=${page}&limit=20`;
      else { const p=new URLSearchParams({page,limit:20}); if(selSpec) p.set('specialty',selSpec); url=`${API}/providers?${p}`; }
      const r = await (await fetch(url)).json();
      setProviders(r.providers||[]); setPagination(r.pagination||{});
    } catch(e){} finally { setLoading(false); }
  }, [search, selSpec]);

  useEffect(() => {
    Promise.all([fetch(`${API}/specialties`).then(r=>r.json()),fetch(`${API}/stats`).then(r=>r.json())])
      .then(([s,st])=>{setSpecialties(s.specialties||[]);setStats(st);}).catch(()=>{});
  }, []);

  useEffect(() => { const t=setTimeout(()=>fetchProviders(),300); return()=>clearTimeout(t); }, [fetchProviders]);

  return (<div className="min-h-screen">
    <header className="bg-white border-b border-gray-200"><div className="max-w-7xl mx-auto px-4 py-6"><div className="flex items-center gap-3 mb-1"><span className="text-3xl">🏥</span><h1 className="text-2xl font-extrabold text-gray-900">Find a Healthcare Provider</h1></div><p className="text-gray-500 ml-12">Browse {stats.providers} providers across {stats.specialties} specialties</p></div></header>
    <div className="max-w-7xl mx-auto px-4 py-6">
      <div className="relative mb-6"><span className="absolute left-4 top-1/2 -translate-y-1/2 text-gray-400">🔍</span>
        <input type="text" value={search} onChange={e=>{setSearch(e.target.value);setSelSpec('');}} placeholder="Search by name, specialty, or location..." className="w-full pl-12 pr-4 py-3.5 bg-white border border-gray-200 rounded-xl text-base focus:ring-2 focus:ring-primary-500 focus:border-primary-500 outline-none shadow-sm"/>
        {search&&<button onClick={()=>setSearch('')} className="absolute right-4 top-1/2 -translate-y-1/2 text-gray-400 hover:text-gray-600">✕</button>}
      </div>
      {!search&&<div className="flex gap-2 mb-6 flex-wrap">
        <button onClick={()=>setSelSpec('')} className={`px-4 py-2 rounded-xl text-sm font-medium ${!selSpec?'bg-primary-600 text-white shadow-sm':'bg-white border border-gray-200 text-gray-600 hover:bg-gray-50'}`}>All</button>
        {Object.entries(SPECS).map(([k,s])=>{const c=specialties.find(sp=>sp.key===k)?.providerCount||0;if(!c&&!selSpec)return null;return <button key={k} onClick={()=>setSelSpec(selSpec===k?'':k)} className={`px-4 py-2 rounded-xl text-sm font-medium ${selSpec===k?'bg-primary-600 text-white shadow-sm':'bg-white border border-gray-200 text-gray-600 hover:bg-gray-50'}`}>{s.icon} {s.name}{c>0&&<span className="text-xs opacity-70 ml-1">({c})</span>}</button>;})}
      </div>}
      {loading?<div className="flex justify-center py-20"><div className="animate-spin rounded-full h-10 w-10 border-2 border-primary-600 border-t-transparent"/></div>
      :providers.length===0?<div className="text-center py-20"><div className="text-5xl mb-4 opacity-40">🔍</div><h2 className="text-xl font-semibold text-gray-900">No providers found</h2><p className="text-gray-500 mt-2">{search?'Try a different search':'No published providers yet'}</p></div>
      :<><div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-5">{providers.map(p=><Card key={p.npi} provider={p} onClick={setSelected}/>)}</div>
        {pagination.totalPages>1&&<div className="flex justify-center gap-2 mt-8"><button onClick={()=>fetchProviders(pagination.page-1)} disabled={pagination.page<=1} className="px-4 py-2 rounded-xl text-sm bg-white border border-gray-200 disabled:opacity-50 hover:bg-gray-50">← Previous</button><span className="self-center text-sm text-gray-500 px-3">Page {pagination.page}/{pagination.totalPages}</span><button onClick={()=>fetchProviders(pagination.page+1)} disabled={pagination.page>=pagination.totalPages} className="px-4 py-2 rounded-xl text-sm bg-white border border-gray-200 disabled:opacity-50 hover:bg-gray-50">Next →</button></div>}
      </>}
    </div>
    <Modal provider={selected} onClose={()=>setSelected(null)}/>
    <footer className="mt-12 border-t border-gray-200 bg-white"><div className="max-w-7xl mx-auto px-4 py-6 text-center text-sm text-gray-500">Medical Provider Directory — Data from NPPES (National Plan and Provider Enumeration System)</div></footer>
  </div>);
}
