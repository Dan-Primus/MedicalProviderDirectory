import { createContext, useContext, useState, useEffect } from 'react';
import api from '../services/api.js';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const token = localStorage.getItem('token');
    if (token) {
      api.setToken(token);
      api.me().then(d => setUser(d.user)).catch(() => { api.setToken(null); setUser(null); }).finally(() => setLoading(false));
    } else setLoading(false);
  }, []);

  const login = async (email, password) => { const d = await api.login(email, password); setUser(d.user); return d; };
  const logout = async () => { await api.logout().catch(()=>{}); setUser(null); };

  return <AuthContext.Provider value={{ user, login, logout, loading }}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
}
