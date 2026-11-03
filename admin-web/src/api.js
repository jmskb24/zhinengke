const defaultApiBase = import.meta.env.PROD ? window.location.origin : 'http://127.0.0.1:48081';
const API_BASE = (import.meta.env.VITE_API_BASE_URL || defaultApiBase).replace(/\/$/, '');

async function request(path, options = {}) {
  const response = await fetch(`${API_BASE}${path}`, {
    headers: { 'Content-Type': 'application/json', ...(options.headers || {}) },
    ...options,
    body: options.body && typeof options.body !== 'string' ? JSON.stringify(options.body) : options.body,
  });
  const payload = await response.json().catch(() => ({}));
  if (!response.ok || payload.code !== 0) {
    throw new Error(payload.msg || `请求失败（${response.status}）`);
  }
  return payload;
}

export const AdminApi = {
  baseUrl: API_BASE,
  getAnalytics: () => request('/api/dashboard/analytics'),
  getOrders: (params = {}) => {
    const query = new URLSearchParams(Object.entries(params).filter(([, value]) => value !== undefined && value !== null && value !== ''));
    return request(`/api/orders${query.toString() ? `?${query}` : ''}`);
  },
  getProducts: (params = {}) => {
    const query = new URLSearchParams(Object.entries(params).filter(([, value]) => value !== undefined && value !== null && value !== ''));
    return request(`/api/products${query.toString() ? `?${query}` : ''}`);
  },
  getProduct: (id) => request(`/api/products/${encodeURIComponent(id)}`),
  getOrder: (id) => request(`/api/orders/${encodeURIComponent(id)}`),
  updateOrder: (id, data) => request(`/api/orders/${encodeURIComponent(id)}`, { method: 'PATCH', body: data }),
  getTickets: (params = {}) => {
    const query = new URLSearchParams(Object.entries(params).filter(([, value]) => value && value !== '全部'));
    return request(`/api/support/tickets${query.toString() ? `?${query}` : ''}`);
  },
  createTicket: (data) => request('/api/support/tickets', { method: 'POST', body: data }),
  getTicket: (id) => request(`/api/support/tickets/${encodeURIComponent(id)}`),
  updateTicket: (id, data) => request(`/api/support/tickets/${encodeURIComponent(id)}`, { method: 'PATCH', body: data }),
  deleteTicket: (id) => request(`/api/support/tickets/${encodeURIComponent(id)}`, { method: 'DELETE' }),
  sendTicketMessage: (id, data) => request(`/api/support/tickets/${encodeURIComponent(id)}/messages`, { method: 'POST', body: data }),
  getTeam: () => request('/api/team/members'),
  createTeamMember: (data) => request('/api/team/members', { method: 'POST', body: data }),
  updateTeamMember: (id, data) => request(`/api/team/members/${encodeURIComponent(id)}`, { method: 'PATCH', body: data }),
  getSettings: () => request('/api/settings'),
  saveSettings: (data) => request('/api/settings', { method: 'PUT', body: data }),
  getIntegrations: () => request('/api/integrations'),
  updateIntegration: (id, data) => request(`/api/integrations/${encodeURIComponent(id)}`, { method: 'PATCH', body: data }),
};

export default AdminApi;
