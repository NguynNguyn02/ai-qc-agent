<script setup>
// Portal MVP (Mục 13): Run (cấu hình tối thiểu, tạo run, tiến độ) + xem verdict/evidence.
// Bug Inbox và duyệt lỗi thuộc v0.2a.
import { computed, onMounted, onUnmounted, ref, watch } from 'vue';
import { api, evidenceUrl, hasToken, setToken } from './api.js';

const loggedIn = ref(hasToken());
const login = ref({ username: 'qc.demo', roles: ['qc', 'operator', 'auditor'] });
const projects = ref([]);
const journeys = ref([]);
const runs = ref([]);
const selected = ref(null);
const evidenceImgs = ref({});
const error = ref('');
const busy = ref(false);
const form = ref({ projectId: '', environmentName: '', journeyId: '', purpose: 'Shadow', build: 'local-build-1' });
let timer;

const project = computed(() => projects.value.find((p) => p.id === form.value.projectId));
const attempt = computed(() => selected.value?.attempts?.at(-1));
const envName = (id) => projects.value.flatMap((p) => p.environments).find((e) => e.id === id)?.name ?? id;

async function doLogin() {
  error.value = '';
  try {
    const res = await api('/auth/dev-token', { method: 'POST', body: JSON.stringify(login.value) });
    setToken(res.token);
    loggedIn.value = true;
    await loadAll();
  } catch (e) {
    error.value = e.message;
  }
}

function logout() {
  setToken(null);
  loggedIn.value = false;
}

async function loadAll() {
  try {
    projects.value = await api('/projects');
    journeys.value = await api('/runs/journeys');
    if (!form.value.projectId && projects.value[0]) {
      form.value.projectId = projects.value[0].id;
      form.value.environmentName = projects.value[0].environments[0]?.name ?? '';
    }
    if (!form.value.journeyId && journeys.value[0]) form.value.journeyId = journeys.value[0].id;
    await refreshRuns();
  } catch (e) {
    error.value = e.message;
    if (!hasToken()) loggedIn.value = false;
  }
}

async function refreshRuns() {
  runs.value = await api('/runs');
  if (selected.value) await openRun(selected.value.id, false);
}

async function createRun() {
  busy.value = true;
  error.value = '';
  try {
    const res = await api('/runs', {
      method: 'POST',
      headers: { 'Idempotency-Key': crypto.randomUUID() },
      body: JSON.stringify(form.value),
    });
    await refreshRuns();
    await openRun(res.id);
  } catch (e) {
    error.value = e.message;
  } finally {
    busy.value = false;
  }
}

async function cancelRun() {
  try {
    await api(`/runs/${selected.value.id}/cancel`, { method: 'POST' });
    await refreshRuns();
  } catch (e) {
    error.value = e.message;
  }
}

async function openRun(id, loadImages = true) {
  const prevStatus = selected.value?.id === id ? selected.value.status : null;
  selected.value = await api(`/runs/${id}`);
  if (loadImages || prevStatus !== selected.value.status) {
    for (const ev of attempt.value?.evidence ?? []) {
      if (!evidenceImgs.value[ev.id]) evidenceImgs.value[ev.id] = await evidenceUrl(ev.id);
    }
  }
}

const fmt = (v) => (v === undefined ? '—' : typeof v === 'number' ? v.toLocaleString('vi-VN') : JSON.stringify(v));

watch(() => form.value.projectId, () => {
  form.value.environmentName = project.value?.environments[0]?.name ?? '';
});

onMounted(async () => {
  if (loggedIn.value) await loadAll();
  timer = setInterval(() => loggedIn.value && refreshRuns().catch(() => {}), 2500);
});
onUnmounted(() => clearInterval(timer));
</script>

<template>
  <header>
    <div><strong>AI QC Portal</strong> <small>v0.1 · Shadow / DEV Preview · môi trường mock cục bộ</small></div>
    <button v-if="loggedIn" class="secondary" @click="logout">Đăng xuất</button>
  </header>

  <main v-if="!loggedIn">
    <section class="card">
      <h2>Đăng nhập thử (chỉ local)</h2>
      <label>Tên</label>
      <input v-model="login.username" />
      <label>Vai trò</label>
      <select v-model="login.roles" multiple size="5">
        <option value="admin">admin</option>
        <option value="qc">qc</option>
        <option value="operator">operator</option>
        <option value="dev">dev</option>
        <option value="auditor">auditor</option>
      </select>
      <button @click="doLogin">Đăng nhập</button>
      <p v-if="error" class="error">{{ error }}</p>
    </section>
  </main>

  <main v-else>
    <div>
      <section class="card">
        <h2>Tạo run</h2>
        <label>Project</label>
        <select v-model="form.projectId">
          <option v-for="p in projects" :key="p.id" :value="p.id">{{ p.name }}</option>
        </select>
        <label>Môi trường</label>
        <select v-model="form.environmentName">
          <option v-for="e in project?.environments ?? []" :key="e.id" :value="e.name">{{ e.name }} ({{ e.baseUrl }})</option>
        </select>
        <label>Journey đã duyệt</label>
        <select v-model="form.journeyId">
          <option v-for="j in journeys" :key="j.id" :value="j.id">{{ j.id }} v{{ j.version }} · {{ j.status }}</option>
        </select>
        <label>Purpose</label>
        <select v-model="form.purpose">
          <option>Shadow</option>
          <option>DevPreview</option>
        </select>
        <label>Build</label>
        <input v-model="form.build" />
        <button :disabled="busy || !form.journeyId" @click="createRun">Chạy</button>
        <p v-if="error" class="error">{{ error }}</p>
      </section>

      <section class="card">
        <h2>Run gần đây</h2>
        <table>
          <tr v-for="r in runs" :key="r.id" class="clickable" :class="{ selected: selected?.id === r.id }" @click="openRun(r.id)">
            <td>{{ r.journeyId }}<div class="muted">{{ envName(r.environmentId) }} · {{ r.purpose }}</div></td>
            <td>{{ r.status }}</td>
            <td><span v-if="r.verdict" :class="['v', 'v-' + r.verdict]">{{ r.verdict }}</span></td>
          </tr>
        </table>
        <p v-if="!runs.length" class="muted">Chưa có run.</p>
      </section>
    </div>

    <div>
      <section v-if="selected" class="card">
        <h2>
          Run {{ selected.journeyId }} v{{ selected.journeyVersion }} ·
          <span v-if="selected.verdict" :class="['v', 'v-' + selected.verdict]">{{ selected.verdict }}</span>
          <span v-else class="muted">{{ selected.status }}</span>
        </h2>
        <p class="muted">
          {{ envName(selected.environmentId) }} · {{ selected.purpose }} · build {{ selected.build }} · tạo lúc
          {{ new Date(selected.createdDate).toLocaleString('vi-VN') }}
        </p>
        <p class="muted">Pin: journey <code>{{ selected.journeySha256.slice(0, 12) }}</code> · oracle <code>{{ selected.oracleSha256.slice(0, 12) }}</code> · fixture <code>{{ selected.fixtureSha256.slice(0, 12) }}</code></p>
        <button v-if="['Queued', 'Running'].includes(selected.status)" class="secondary" @click="cancelRun">Dừng run</button>
        <p v-if="attempt?.error" class="error">{{ attempt.error }}</p>

        <template v-if="attempt?.assertions">
          <h2 style="margin-top: 1rem">Kết quả theo oracle</h2>
          <table>
            <tr><th>Assertion</th><th>Expected</th><th>Actual</th><th>Verdict</th></tr>
            <tr v-for="a in attempt.assertions" :key="a.assertionId">
              <td>{{ a.assertionId }}<span v-if="a.critical" class="muted"> · critical</span></td>
              <td><code>{{ fmt(a.expected) }}</code></td>
              <td><code>{{ fmt(a.actual) }}</code><div v-if="a.reason" class="muted">{{ a.reason }}</div></td>
              <td><span :class="['v', 'v-' + a.verdict]">{{ a.verdict }}</span></td>
            </tr>
          </table>
          <p class="note">Expected lấy từ fixture đã duyệt, không lấy từ màn hình. Toast "thành công" không phải căn cứ PASS. QC xác minh mọi FAIL trước khi tạo ticket.</p>
        </template>

        <template v-if="attempt?.evidence?.length">
          <h2 style="margin-top: 1rem">Evidence</h2>
          <div class="evidence">
            <figure v-for="ev in attempt.evidence" :key="ev.id">
              <img v-if="evidenceImgs[ev.id]" :src="evidenceImgs[ev.id]" :alt="ev.name" />
              <figcaption class="muted">{{ ev.name }} · sha256 <code>{{ ev.sha256.slice(0, 12) }}</code></figcaption>
            </figure>
          </div>
        </template>

        <details v-if="attempt?.steps" style="margin-top: 1rem">
          <summary>Các bước đã thực thi ({{ attempt.steps.length }})</summary>
          <table>
            <tr v-for="s in attempt.steps" :key="s.caseId + s.index">
              <td>{{ s.caseId }} #{{ s.index + 1 }}</td><td>{{ s.action }}</td><td>{{ s.status }}</td><td>{{ s.ms }} ms</td>
              <td class="error">{{ s.error }}</td>
            </tr>
          </table>
        </details>
      </section>
      <section v-else class="card muted">Chọn một run để xem chi tiết.</section>
    </div>
  </main>
</template>
