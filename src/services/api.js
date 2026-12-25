const API_BASE = (import.meta.env.VITE_API_BASE_URL || 'https://localhost:7001/api').replace(/\/$/, '');
const TOKEN_KEY = 'nabz-admin-token';
const ROLES_KEY = 'nabz-admin-roles';
const VISITOR_KEY = 'nabz-visitor-id';
function visitorId(){let value=localStorage.getItem(VISITOR_KEY);if(!value){value=window.crypto?.randomUUID?.() || `visitor-${Date.now()}-${Math.random().toString(36).slice(2)}`;localStorage.setItem(VISITOR_KEY,value)}return value;}
export const resolveMediaUrl = (value) => value?.startsWith('/uploads/') ? `${API_BASE.replace(/\/api$/, '')}${value}` : value;

export async function apiRequest(path, options = {}) {
  const token = localStorage.getItem(TOKEN_KEY);
  const headers = { ...(options.body instanceof FormData ? {} : { 'Content-Type': 'application/json' }), 'X-Nabz-Visitor': visitorId(), ...(options.headers || {}) };
  if (token && !headers.Authorization) headers.Authorization = `Bearer ${token}`;
  const response = await fetch(`${API_BASE}${path}`, { ...options, headers });
  const payload = response.status === 204 ? null : await response.json().catch(() => null);
  if (!response.ok) {
    if (response.status === 401) localStorage.removeItem(TOKEN_KEY);
    const message = payload?.message || payload?.title || payload?.errors?.join?.(' ') || 'درخواست با خطا مواجه شد.';
    throw new Error(message);
  }
  return payload;
}

export const authApi = {
  async login(email, password) {
    const response = await apiRequest('/auth/login', { method: 'POST', body: JSON.stringify({ email, password }) });
    localStorage.setItem(TOKEN_KEY, response.accessToken);
    localStorage.setItem(ROLES_KEY, JSON.stringify(response.roles || []));
    return response;
  },
  logout() { localStorage.removeItem(TOKEN_KEY); localStorage.removeItem(ROLES_KEY); },
  hasToken() { return Boolean(localStorage.getItem(TOKEN_KEY)); },
  roles() { try { return JSON.parse(localStorage.getItem(ROLES_KEY) || '[]'); } catch { return []; } },
};

export const nabzApi = {
  stories: (params = '') => apiRequest(`/stories${params}`),
  story: (slug) => apiRequest(`/stories/${encodeURIComponent(slug)}`, { headers: localStorage.getItem('nabz-member-token') ? { Authorization: `Bearer ${localStorage.getItem('nabz-member-token')}` } : {} }),
  recordView: (slug) => apiRequest(`/stories/${encodeURIComponent(slug)}/views`, { method: 'POST' }),
  categories: () => apiRequest('/categories'),
  page: (slug) => apiRequest(`/site/pages/${encodeURIComponent(slug)}`),
  navigation: (location='Header') => apiRequest(`/site/navigation/${location}`),
  ads: (placement='Inline') => apiRequest(`/site/ads/${placement}`),
  adClick: (id) => apiRequest(`/site/ads/${id}/click`, { method: 'POST' }),
  authors: () => apiRequest('/authors'),
  author: (id) => apiRequest(`/authors/${encodeURIComponent(id)}`),
  updateMyProfile: (profile) => apiRequest('/authors/me', { method: 'PUT', body: JSON.stringify(profile) }),
  reactions: (id) => apiRequest(`/stories/${id}/reactions`),
  toggleReaction: (id) => apiRequest(`/stories/${id}/reactions`, { method: 'POST' }),
  rating: (id) => apiRequest(`/stories/${id}/rating`),
  setRating: (id, score) => apiRequest(`/stories/${id}/rating`, { method: 'PUT', body: JSON.stringify({ score }) }),
  activePoll: () => apiRequest('/polls'),
  votePoll: (pollId, optionId) => apiRequest(`/polls/${pollId}/vote`, { method: 'POST', body: JSON.stringify({ optionId }) }),
  mediaLibrary: () => apiRequest('/admin/media'),
  deleteMedia: (name) => apiRequest(`/admin/media/${encodeURIComponent(name)}`, { method: 'DELETE' }),
  subscribe: (email) => apiRequest('/newsletter/subscribe', {
    method: 'POST', body: JSON.stringify({ email }),
  }),
  login: authApi.login,
  uploadMedia: (file) => { const body = new FormData(); body.append('file', file); return apiRequest('/admin/media/upload', { method: 'POST', body }); },
};


const MEMBER_TOKEN_KEY = 'nabz-member-token';
async function memberRequest(path, options = {}) {
  const token = localStorage.getItem(MEMBER_TOKEN_KEY);
  return apiRequest(path, { ...options, headers: { ...(options.headers || {}), ...(token ? { Authorization: `Bearer ${token}` } : {}) } });
}
export const memberApi = {
  async register(displayName, email, password) { return apiRequest('/auth/register', { method: 'POST', body: JSON.stringify({ displayName, email, password }) }); },
  async login(email, password) {
    const result = await apiRequest('/auth/login', { method: 'POST', body: JSON.stringify({ email, password }) });
    localStorage.setItem(MEMBER_TOKEN_KEY, result.accessToken); return result;
  },
  logout() { localStorage.removeItem(MEMBER_TOKEN_KEY); },
  hasToken() { return Boolean(localStorage.getItem(MEMBER_TOKEN_KEY)); },
  profile: () => memberRequest('/member/profile'),
  updateProfile: (data) => memberRequest('/member/profile', { method: 'PUT', body: JSON.stringify(data) }),
  follows: () => memberRequest('/member/follows'),
  followAuthor: (id) => memberRequest(`/member/follows/authors/${encodeURIComponent(id)}`, { method: 'POST' }),
  unfollowAuthor: (id) => memberRequest(`/member/follows/authors/${encodeURIComponent(id)}`, { method: 'DELETE' }),
  followCategory: (id) => memberRequest(`/member/follows/categories/${id}`, { method: 'POST' }),
  unfollowCategory: (id) => memberRequest(`/member/follows/categories/${id}`, { method: 'DELETE' }),
  notifications: () => memberRequest('/member/notifications'),
  markNotificationRead: (id) => memberRequest(`/member/notifications/${id}/read`, { method: 'PATCH' }),
  recommendations: () => memberRequest('/member/recommendations'),
  plans: () => apiRequest('/member/plans'),
  subscription: () => memberRequest('/member/subscription'),
  group: () => memberRequest('/member/group'),
  createGroup: (name, groupType) => memberRequest('/member/group', { method: 'POST', body: JSON.stringify({ name, groupType }) }),
  addGroupMember: (email) => memberRequest('/member/group/members', { method: 'POST', body: JSON.stringify({ email }) }),
  removeGroupMember: (id) => memberRequest(`/member/group/members/${encodeURIComponent(id)}`, { method: 'DELETE' }),
  createSubscriptionOrder: (planCode, couponCode) => memberRequest('/member/subscription/orders', { method: 'POST', body: JSON.stringify({ planCode, couponCode: couponCode || null }) }),
  cancelSubscriptionOrder: (id) => memberRequest(`/member/subscription/orders/${id}`, { method: 'DELETE' }),
  loyalty: () => memberRequest('/member/loyalty'),
  redeemPoints: (points) => memberRequest('/member/loyalty/redeem', { method: 'POST', body: JSON.stringify({ points }) }),
  readingGuide: () => memberRequest('/member/ai/reading-guide'),
  startPayment: (id) => memberRequest(`/payments/orders/${id}/start`, { method: 'POST' }),
  wallet: () => memberRequest('/member/wallet'),
  createWalletTopUp: (amount) => memberRequest('/member/wallet/topups', { method: 'POST', body: JSON.stringify({ amount: Number(amount) }) }),
  startWalletTopUp: (id) => memberRequest(`/payments/wallet/topups/${id}/start`, { method: 'POST' }),
  payOrderWithWallet: (id) => memberRequest(`/member/wallet/pay-order/${id}`, { method: 'POST' }),
  referral: () => memberRequest('/member/referrals'),
  applyReferral: (code) => memberRequest('/member/referrals/apply', { method: 'POST', body: JSON.stringify({ code }) }),
  organizationDashboard: () => memberRequest('/organization/dashboard'),
  organizationInvite: (email, role='Member') => memberRequest('/organization/invitations', { method: 'POST', body: JSON.stringify({ email, role }) }),
  organizationAcceptInvite: (token) => memberRequest('/organization/invitations/accept', { method: 'POST', body: JSON.stringify({ token }) }),
  organizationSetRole: (id, role) => memberRequest(`/organization/members/${encodeURIComponent(id)}/role`, { method: 'PATCH', body: JSON.stringify({ role }) }),
  organizationRemoveMember: (id) => memberRequest(`/organization/members/${encodeURIComponent(id)}`, { method: 'DELETE' }),
  organizationInvoices: () => memberRequest('/organization/invoices'),
  organizationAnalytics: () => memberRequest('/organization/analytics'),
  async exportOrganizationAnalytics() {
    const token = localStorage.getItem(MEMBER_TOKEN_KEY);
    const response = await fetch(`${API_BASE}/organization/analytics/export.csv`, { headers: token ? { Authorization: `Bearer ${token}` } : {} });
    if (!response.ok) throw new Error('خروجی گزارش سازمانی دریافت نشد.');
    const url = URL.createObjectURL(await response.blob()); const link = document.createElement('a');
    link.href = url; link.download = 'ashkan-nabz-organization.csv'; link.click(); setTimeout(() => URL.revokeObjectURL(url), 60000);
  },
  supportTickets: () => memberRequest('/support/tickets'),
  supportTicket: (id) => memberRequest(`/support/tickets/${id}`),
  createSupportTicket: (data) => memberRequest('/support/tickets', { method: 'POST', body: JSON.stringify(data) }),
  replySupportTicket: (id, message) => memberRequest(`/support/tickets/${id}/messages`, { method: 'POST', body: JSON.stringify({ message }) }),
  uploadSupportAttachment: (id, file) => { const body = new FormData(); body.append('file', file); return memberRequest(`/support/tickets/${id}/attachments`, { method: 'POST', body }); },
  async downloadSupportAttachment(ticketId, attachmentId) {
    const token = localStorage.getItem(MEMBER_TOKEN_KEY);
    const response = await fetch(`${API_BASE}/support/tickets/${ticketId}/attachments/${attachmentId}`, { headers: token ? { Authorization: `Bearer ${token}` } : {} });
    if (!response.ok) throw new Error('دریافت پیوست ناموفق بود.');
    const url = URL.createObjectURL(await response.blob()); const link = document.createElement('a');
    link.href = url; link.download = ''; link.click(); setTimeout(() => URL.revokeObjectURL(url), 60000);
  },
  async printOrganizationInvoice(id) {
    const token = localStorage.getItem('nabz-member-token');
    const response = await fetch(`${API_BASE}/organization/invoices/${id}/print`, { headers: token ? { Authorization: `Bearer ${token}` } : {} });
    if (!response.ok) throw new Error('دریافت فاکتور ناموفق بود.');
    const url = URL.createObjectURL(await response.blob());
    const link = document.createElement('a');
    link.href = url; link.target = '_blank'; link.rel = 'noopener'; link.click();
    setTimeout(() => URL.revokeObjectURL(url), 60000);
  },
  async downloadOrganizationInvoicePdf(id) {
    const token = localStorage.getItem(MEMBER_TOKEN_KEY);
    const response = await fetch(`${API_BASE}/organization/invoices/${id}/pdf`, { headers: token ? { Authorization: `Bearer ${token}` } : {} });
    if (!response.ok) { const data = await response.json().catch(() => null); throw new Error(data?.message || 'تولید PDF فاکتور ناموفق بود.'); }
    const url = URL.createObjectURL(await response.blob()); const link = document.createElement('a');
    link.href = url; link.download = `ashkan-nabz-invoice-${id}.pdf`; link.click(); setTimeout(() => URL.revokeObjectURL(url), 60000);
  },
};


export async function downloadAdminSupportAttachment(ticketId, attachmentId) {
  const token = localStorage.getItem(TOKEN_KEY);
  const response = await fetch(`${API_BASE}/admin/support/tickets/${ticketId}/attachments/${attachmentId}`, { headers: token ? { Authorization: `Bearer ${token}` } : {} });
  if (!response.ok) throw new Error('دریافت پیوست ناموفق بود.');
  const blob = await response.blob(); const url = URL.createObjectURL(blob); const link = document.createElement('a');
  link.href = url; link.download = ''; link.click(); setTimeout(() => URL.revokeObjectURL(url), 60000);
}


const memberAuthHeader = () => { const token = localStorage.getItem(MEMBER_TOKEN_KEY); return token ? { Authorization: `Bearer ${token}` } : {}; };
export const assistantApi = {
  semanticSearch: (query) => apiRequest('/assistant/search', { method: 'POST', headers: memberAuthHeader(), body: JSON.stringify({ query }) }),
  ask: (query) => apiRequest('/assistant/chat', { method: 'POST', headers: memberAuthHeader(), body: JSON.stringify({ query }) }),
  reindexStories: () => apiRequest('/admin/ai/reindex', { method: 'POST' }),
};
