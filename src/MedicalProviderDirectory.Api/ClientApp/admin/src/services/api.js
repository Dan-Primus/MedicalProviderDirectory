const BASE_URL = '/api';

class ApiService {
  constructor() { this.token = localStorage.getItem('token'); }

  setToken(token) {
    this.token = token;
    if (token) localStorage.setItem('token', token);
    else localStorage.removeItem('token');
  }

  async request(url, options = {}) {
    const headers = { ...options.headers };
    if (!(options.body instanceof FormData)) headers['Content-Type'] = 'application/json';
    if (this.token) headers['Authorization'] = `Bearer ${this.token}`;
    const response = await fetch(`${BASE_URL}${url}`, { ...options, headers, credentials: 'include' });
    const data = await response.json();
    if (!response.ok) throw new Error(data.error || `Request failed (${response.status})`);
    return data;
  }

  // Auth
  async login(email, password) { const d = await this.request('/auth/login', { method:'POST', body:JSON.stringify({email,password}) }); this.setToken(d.token); return d; }
  async logout() { await this.request('/auth/logout',{method:'POST'}); this.setToken(null); }
  async me() { return this.request('/auth/me'); }

  // Dashboard
  async getDashboard() { return this.request('/dashboard'); }

  // Providers
  async getProviders(params={}) { return this.request(`/providers?${new URLSearchParams(params)}`); }
  async uploadCSV(file) { const fd=new FormData(); fd.append('file',file); return this.request('/providers/upload',{method:'POST',body:fd}); }
  async updateProvider(npi,data) { return this.request(`/providers/${npi}`,{method:'PUT',body:JSON.stringify(data)}); }
  async deactivateProvider(npi) { return this.request(`/providers/${npi}`,{method:'DELETE'}); }
  async publishProviders() { return this.request('/providers/publish',{method:'POST'}); }

  // Prompts
  async generatePrompts(npis=null) { return this.request('/prompts/generate',{method:'POST',body:JSON.stringify({npis})}); }
  async regeneratePrompts(npis=null) { return this.request('/prompts/regenerate',{method:'POST',body:JSON.stringify({npis})}); }
  async getPrompts(params={}) { return this.request(`/prompts?${new URLSearchParams(params)}`); }
  async getPendingPrompts(params={}) { return this.request(`/prompts/pending?${new URLSearchParams(params)}`); }
  async approvePrompt(id) { return this.request(`/prompts/${id}/approve`,{method:'PUT'}); }
  async rejectPrompt(id,notes) { return this.request(`/prompts/${id}/reject`,{method:'PUT',body:JSON.stringify({notes})}); }
  async editPrompt(id,promptText,negativePrompt) { return this.request(`/prompts/${id}/edit`,{method:'PUT',body:JSON.stringify({promptText,negativePrompt})}); }
  async approveAllPrompts() { return this.request('/prompts/approve-all',{method:'POST'}); }

  // Images
  async uploadImages(files) { const fd=new FormData(); for(const f of files) fd.append('images',f); return this.request('/images/upload',{method:'POST',body:fd}); }
  async getImages(params={}) { return this.request(`/images?${new URLSearchParams(params)}`); }
  async getPendingImages(params={}) { return this.request(`/images/pending?${new URLSearchParams(params)}`); }
  async approveImage(id) { return this.request(`/images/${id}/approve`,{method:'PUT'}); }
  async rejectImage(id,notes) { return this.request(`/images/${id}/reject`,{method:'PUT',body:JSON.stringify({notes})}); }
  async approveAllImages() { return this.request('/images/approve-all',{method:'POST'}); }
}

export default new ApiService();
