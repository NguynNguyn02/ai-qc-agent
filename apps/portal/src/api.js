// Gọi Control Plane. Token lấy từ endpoint dev-token (chỉ local), lưu trong sessionStorage.
let token = sessionStorage.getItem('qc-token');

export function setToken(t) {
  token = t;
  if (t) sessionStorage.setItem('qc-token', t);
  else sessionStorage.removeItem('qc-token');
}
export const hasToken = () => !!token;

export async function api(path, options = {}) {
  const res = await fetch(`/api${path}`, {
    ...options,
    headers: {
      'content-type': 'application/json',
      ...(token ? { authorization: `Bearer ${token}` } : {}),
      ...(options.headers ?? {}),
    },
  });
  if (res.status === 401) {
    setToken(null);
    throw new Error('Phiên đăng nhập hết hạn, hãy đăng nhập lại');
  }
  const text = await res.text();
  const body = text ? JSON.parse(text) : null;
  if (!res.ok) {
    const msg = body?.errors?.map?.((e) => e.errorMessage).join('; ') || body?.title || res.statusText;
    throw new Error(`${res.status}: ${msg}`);
  }
  return body;
}

export async function evidenceUrl(id) {
  const res = await fetch(`/api/runs/evidence/${id}`, { headers: { authorization: `Bearer ${token}` } });
  if (!res.ok) return null;
  return URL.createObjectURL(await res.blob());
}
