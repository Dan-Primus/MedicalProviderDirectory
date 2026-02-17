import { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import api from '../services/api.js';

function StatCard({ label, value, icon, color, linkTo }) {
  const c = <div className="bg-white rounded-xl border border-gray-200 p-5 hover:shadow-md transition-shadow"><div className="flex items-center justify-between mb-3"><span className="text-2xl">{icon}</span><span className={`text-2xl font-bold ${color}`}>{value}</span></div><p className="text-sm text-gray-600 font-medium">{label}</p></div>;
  return linkTo ? <Link to={linkTo}>{c}</Link> : c;
}

export default function Dashboard() {
  const [stats, setStats] = useState(null);
  const [loading, setLoading] = useState(true);
  const [publishing, setPublishing] = useState(false);

  const load = async () => { try { setStats(await api.getDashboard()); } catch(e){} finally { setLoading(false); } };
  useEffect(() => { load(); }, []);

  const handlePublish = async () => {
    if (!confirm('Publish all approved providers?')) return;
    setPublishing(true);
    try { const r = await api.publishProviders(); alert(`${r.npis?.length||0} providers published!`); load(); }
    catch(e) { alert('Failed: '+e.message); } finally { setPublishing(false); }
  };

  if (loading) return <div className="flex justify-center py-20"><div className="animate-spin rounded-full h-8 w-8 border-2 border-brand-600 border-t-transparent"/></div>;
  const p=stats?.providers||{}, pr=stats?.prompts||{}, im=stats?.images||{};

  return (<div>
    <div className="flex items-center justify-between mb-8">
      <div><h1 className="text-2xl font-bold text-gray-900">Dashboard</h1><p className="text-gray-500 mt-1">Overview of your provider directory</p></div>
      <button onClick={handlePublish} disabled={publishing} className="bg-green-600 text-white px-5 py-2.5 rounded-lg font-medium hover:bg-green-700 disabled:opacity-50">{publishing?'Publishing...':'🚀 Publish Approved'}</button>
    </div>
    <h2 className="text-sm font-semibold text-gray-500 uppercase tracking-wider mb-3">Providers</h2>
    <div className="grid grid-cols-2 md:grid-cols-4 gap-4 mb-8">
      <StatCard label="Total" value={p.total||0} icon="👥" color="text-gray-900" linkTo="/providers"/>
      <StatCard label="Published" value={p.published||0} icon="✅" color="text-green-600"/>
      <StatCard label="Active" value={p.active||0} icon="🔵" color="text-blue-600"/>
      <StatCard label="With Images" value={p.withImages||0} icon="🖼️" color="text-purple-600"/>
    </div>
    <h2 className="text-sm font-semibold text-gray-500 uppercase tracking-wider mb-3">Workflow</h2>
    <div className="grid grid-cols-2 md:grid-cols-4 gap-4 mb-8">
      <StatCard label="Prompts Pending" value={pr.pending||0} icon="📝" color="text-yellow-600" linkTo="/prompts/review"/>
      <StatCard label="Prompts Approved" value={pr.approved||0} icon="✨" color="text-green-600"/>
      <StatCard label="Images Pending" value={im.pending||0} icon="👁️" color="text-yellow-600" linkTo="/images/review"/>
      <StatCard label="Images Approved" value={im.approved||0} icon="🖼️" color="text-green-600"/>
    </div>
    <h2 className="text-sm font-semibold text-gray-500 uppercase tracking-wider mb-3">Quick Actions</h2>
    <div className="grid grid-cols-1 md:grid-cols-3 gap-4 mb-8">
      <Link to="/csv-upload" className="bg-white border border-gray-200 rounded-xl p-5 hover:shadow-md"><span className="text-2xl">📄</span><h3 className="font-semibold mt-2">Upload CSV</h3><p className="text-sm text-gray-500 mt-1">Import from NPPES data</p></Link>
      <Link to="/prompts/generate" className="bg-white border border-gray-200 rounded-xl p-5 hover:shadow-md"><span className="text-2xl">✨</span><h3 className="font-semibold mt-2">Generate Prompts</h3><p className="text-sm text-gray-500 mt-1">Create AI image prompts</p></Link>
      <Link to="/images/upload" className="bg-white border border-gray-200 rounded-xl p-5 hover:shadow-md"><span className="text-2xl">🖼️</span><h3 className="font-semibold mt-2">Upload Images</h3><p className="text-sm text-gray-500 mt-1">Batch upload images</p></Link>
    </div>
    {stats?.recentActivity?.length > 0 && (<><h2 className="text-sm font-semibold text-gray-500 uppercase tracking-wider mb-3">Recent Activity</h2>
      <div className="bg-white border border-gray-200 rounded-xl overflow-hidden">{stats.recentActivity.map((e,i)=>(<div key={i} className={`px-5 py-3 flex items-center justify-between ${i>0?'border-t border-gray-100':''}`}><div><span className="font-medium text-sm text-gray-900">{e.action}</span><span className="text-gray-400 text-sm ml-2">({e.entityType})</span></div><span className="text-xs text-gray-400">{new Date(e.createdAt).toLocaleString()}</span></div>))}</div></>)}
  </div>);
}
