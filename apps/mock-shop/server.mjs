// Mock shop tối giản (không phụ thuộc thư viện) để chạy journey ORDER-001.
// BUG_MODE=price_a_125k: cố tình lưu đơn giá SKU-A = 125.000đ -> tổng 400.000đ
// nhưng vẫn "nhất quán nội bộ" (tổng = tổng các dòng) và vẫn báo thành công.
// Oracle với expected độc lập từ fixture phải chấm FAIL (Mục 6.3.1).
import http from 'node:http';

const PORT = Number(process.env.PORT ?? 3000);
const BUG_MODE = process.env.BUG_MODE ?? 'none';

const products = [
  { sku: 'SKU-A', name: 'Sản phẩm A', unitMinor: 100000 },
  { sku: 'SKU-B', name: 'Sản phẩm B', unitMinor: 50000 },
];
const customers = [{ id: 'customer_test', name: 'Khách hàng test' }];
const orders = new Map();
let seq = 0;

const vnd = (n) => n.toLocaleString('vi-VN') + 'đ';
const esc = (s) => String(s).replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

function page(title, body) {
  return `<!doctype html><html lang="vi"><head><meta charset="utf-8"><title>${esc(title)}</title>
<style>body{font-family:system-ui,sans-serif;max-width:760px;margin:2rem auto;padding:0 1rem}
table{border-collapse:collapse;width:100%}td,th{border:1px solid #ccc;padding:.4rem;text-align:left}
.toast{background:#e6ffed;border:1px solid #3c3;padding:.5rem;margin:.5rem 0}.err{color:#c00}
label{display:block;margin:.5rem 0}</style></head>
<body><nav><a href="/orders" data-testid="nav-orders">Đơn hàng</a> · <a href="/orders/new" data-testid="orders-create-button">Tạo đơn</a>
<small>(mock shop · BUG_MODE=${esc(BUG_MODE)})</small></nav>${body}</body></html>`;
}

function formPage(error, values = {}) {
  const opts = customers.map((c) => `<option value="${c.id}" ${values.customer === c.id ? 'selected' : ''}>${esc(c.name)}</option>`).join('');
  const qtys = products.map((p) => `<label>${esc(p.name)} (${vnd(p.unitMinor)})
    <input type="number" min="0" name="qty-${p.sku}" data-testid="qty-${p.sku}" value="${esc(values['qty-' + p.sku] ?? '0')}"></label>`).join('');
  return page('Tạo đơn', `<h1>Tạo đơn hàng</h1>
<form method="post" action="/orders" data-testid="order-form">
<label>Khách hàng <select name="customer" data-testid="customer-select"><option value="">-- chọn --</option>${opts}</select></label>
${error ? `<p class="err" data-testid="customer-error" role="alert">${esc(error)}</p>` : ''}
${qtys}
<button type="submit" data-testid="submit-order">Lưu đơn</button></form>`);
}

function orderPage(o, justCreated) {
  const rows = o.lines.map((l) => `<tr data-testid="order-line" data-sku="${l.sku}" data-qty="${l.qty}" data-unit-minor="${l.unitMinor}" data-line-minor="${l.lineMinor}">
<td>${l.sku}</td><td>${l.qty}</td><td>${vnd(l.unitMinor)}</td><td>${vnd(l.lineMinor)}</td></tr>`).join('');
  return page(o.code, `${justCreated ? '<div class="toast" data-testid="toast-success">Tạo đơn thành công!</div>' : ''}
<section data-testid="order-detail"><h1>Đơn <span data-testid="order-code">${o.code}</span></h1>
<p>Khách: ${esc(o.customer)}</p>
<table><thead><tr><th>SKU</th><th>SL</th><th>Đơn giá</th><th>Thành tiền</th></tr></thead><tbody>${rows}</tbody></table>
<p>Tổng: <strong data-testid="order-total" data-minor-units="${o.totalMinor}">${vnd(o.totalMinor)}</strong></p></section>`);
}

function readBody(req) {
  return new Promise((resolve, reject) => {
    let data = '';
    req.on('data', (c) => { data += c; if (data.length > 1e5) req.destroy(); });
    req.on('end', () => resolve(Object.fromEntries(new URLSearchParams(data))));
    req.on('error', reject);
  });
}

const server = http.createServer(async (req, res) => {
  const url = new URL(req.url, 'http://localhost');
  const send = (code, html, headers = {}) => { res.writeHead(code, { 'content-type': 'text/html; charset=utf-8', ...headers }); res.end(html); };

  if (url.pathname === '/health') return send(200, 'ok');
  if (url.pathname === '/' ) return send(302, '', { location: '/orders' });
  if (req.method === 'GET' && url.pathname === '/orders') {
    const rows = [...orders.values()].map((o) => `<tr><td><a href="/orders/${o.code}">${o.code}</a></td><td>${vnd(o.totalMinor)}</td></tr>`).join('');
    return send(200, page('Đơn hàng', `<h1>Đơn hàng</h1><table data-testid="order-list"><tbody>${rows}</tbody></table>`));
  }
  if (req.method === 'GET' && url.pathname === '/orders/new') return send(200, formPage(null));
  if (req.method === 'POST' && url.pathname === '/orders') {
    const body = await readBody(req);
    if (!body.customer) return send(422, formPage('Vui lòng chọn khách hàng', body));
    const lines = products
      .map((p) => {
        const qty = Math.max(0, parseInt(body['qty-' + p.sku] ?? '0', 10) || 0);
        const unitMinor = BUG_MODE === 'price_a_125k' && p.sku === 'SKU-A' ? 125000 : p.unitMinor;
        return { sku: p.sku, qty, unitMinor, lineMinor: qty * unitMinor };
      })
      .filter((l) => l.qty > 0);
    const code = `ORD-TEST-${String(++seq).padStart(2, '0')}`;
    const order = { code, customer: body.customer, lines, totalMinor: lines.reduce((s, l) => s + l.lineMinor, 0) };
    orders.set(code, order);
    return send(303, '', { location: `/orders/${code}?created=1` });
  }
  const m = url.pathname.match(/^\/orders\/(ORD-TEST-\d+)$/);
  if (req.method === 'GET' && m && orders.has(m[1])) return send(200, orderPage(orders.get(m[1]), url.searchParams.has('created')));
  if (req.method === 'POST' && url.pathname === '/__reset') { orders.clear(); seq = 0; return send(204, ''); }
  send(404, page('404', '<h1>Không tìm thấy</h1>'));
});

server.listen(PORT, () => console.log(`mock-shop listening on :${PORT} (BUG_MODE=${BUG_MODE})`));
