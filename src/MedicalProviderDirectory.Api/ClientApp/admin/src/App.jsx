import { Routes, Route, Navigate, Link, useLocation } from 'react-router-dom';
import { useAuth } from './contexts/AuthContext.jsx';
import Login from './components/Login.jsx';
import Dashboard from './components/Dashboard.jsx';
import CSVUpload from './components/CSVUpload.jsx';
import PromptGenerator from './components/PromptGenerator.jsx';
import PromptReview from './components/PromptReview.jsx';
import ImageUpload from './components/ImageUpload.jsx';
import ImageReview from './components/ImageReview.jsx';
import ProviderList from './components/ProviderList.jsx';

function ProtectedRoute({ children }) {
  const { user, loading } = useAuth();
  if (loading) return <div className="flex items-center justify-center h-screen"><div className="animate-spin rounded-full h-8 w-8 border-2 border-brand-600 border-t-transparent"/></div>;
  if (!user) return <Navigate to="/login" replace />;
  return children;
}

const NAV = [
  { path:'/', label:'Dashboard', icon:'📊' },
  { path:'/providers', label:'Providers', icon:'👥' },
  { path:'/csv-upload', label:'Upload CSV', icon:'📄' },
  { path:'/prompts/generate', label:'Generate Prompts', icon:'✨' },
  { path:'/prompts/review', label:'Review Prompts', icon:'📝' },
  { path:'/images/upload', label:'Upload Images', icon:'🖼️' },
  { path:'/images/review', label:'Review Images', icon:'👁️' },
];

function Layout({ children }) {
  const { user, logout } = useAuth();
  const loc = useLocation();
  return (
    <div className="min-h-screen bg-gray-50 flex">
      <aside className="w-64 bg-white border-r border-gray-200 flex flex-col fixed h-full">
        <div className="p-5 border-b border-gray-200">
          <h1 className="text-lg font-bold text-brand-800">🏥 Provider Directory</h1>
          <p className="text-xs text-gray-500 mt-1">Admin Panel</p>
        </div>
        <nav className="flex-1 p-3 space-y-1 overflow-y-auto">
          {NAV.map(n => (
            <Link key={n.path} to={n.path} className={`flex items-center gap-3 px-3 py-2.5 rounded-lg text-sm font-medium transition-colors ${loc.pathname===n.path?'bg-brand-50 text-brand-700':'text-gray-600 hover:bg-gray-100 hover:text-gray-900'}`}>
              <span className="text-base">{n.icon}</span>{n.label}
            </Link>
          ))}
        </nav>
        <div className="p-4 border-t border-gray-200">
          <div className="flex items-center justify-between">
            <div className="text-sm"><p className="font-medium text-gray-900">{user?.name||user?.email}</p><p className="text-gray-500 text-xs">{user?.role}</p></div>
            <button onClick={logout} className="text-xs text-gray-500 hover:text-red-600 font-medium">Logout</button>
          </div>
        </div>
      </aside>
      <main className="flex-1 ml-64 p-8">{children}</main>
    </div>
  );
}

export default function App() {
  return (
    <Routes>
      <Route path="/login" element={<Login />} />
      <Route path="/*" element={<ProtectedRoute><Layout><Routes>
        <Route path="/" element={<Dashboard />} />
        <Route path="/providers" element={<ProviderList />} />
        <Route path="/csv-upload" element={<CSVUpload />} />
        <Route path="/prompts/generate" element={<PromptGenerator />} />
        <Route path="/prompts/review" element={<PromptReview />} />
        <Route path="/images/upload" element={<ImageUpload />} />
        <Route path="/images/review" element={<ImageReview />} />
      </Routes></Layout></ProtectedRoute>} />
    </Routes>
  );
}
