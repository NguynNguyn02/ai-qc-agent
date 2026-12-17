// Browser Worker: kéo job từ RabbitMQ (at-least-once), chạy, đẩy evidence lên MinIO,
// báo kết quả về Control Plane. Control Plane không điều khiển browser trực tiếp.
import amqp from 'amqplib';
import { Client as Minio } from 'minio';
import { checkStatuses, loadBundle } from './assets.js';
import { config } from './config.js';
import { PolicyExecutor } from './policy.js';
import { runJourney } from './run-journey.js';

interface RunJob {
  runId: string;
  attemptId: string;
  journeyId: string;
  purpose: string;
  environment: { baseUrl: string; allowedHosts: string[]; allowWrite: boolean };
  pins: { journeySha256: string; oracleSha256: string; fixtureSha256: string };
}

const minio = new Minio(config.minio);

async function cp(path: string, body: unknown): Promise<Response> {
  return fetch(`${config.controlPlaneUrl}${path}`, {
    method: 'POST',
    headers: { 'content-type': 'application/json', 'x-worker-token': config.workerToken },
    body: JSON.stringify(body),
  });
}

async function handle(job: RunJob) {
  const start = await cp(`/api/internal/attempts/${job.attemptId}/start`, {});
  if (start.status === 409) {
    console.log(`[worker] attempt ${job.attemptId} không còn ở trạng thái Queued, bỏ qua (idempotent)`);
    return;
  }
  if (!start.ok) throw new Error(`start attempt thất bại: ${start.status}`);

  const report = (body: object) => cp(`/api/internal/attempts/${job.attemptId}/result`, body);
  const bundle = loadBundle(config.assetsDir, job.journeyId);

  // Worker tự kiểm tra lại pin và trạng thái trước khi thực thi (fail-closed).
  const pinErr =
    bundle.journey.sha256 !== job.pins.journeySha256 || bundle.oracle.sha256 !== job.pins.oracleSha256 || bundle.fixture.sha256 !== job.pins.fixtureSha256
      ? 'Hash journey/oracle/fixture khác với bản đã pin khi tạo run'
      : checkStatuses(bundle, job.purpose);
  if (pinErr) {
    await report({ status: 'Completed', verdict: 'BLOCKED', error: pinErr, cases: [], assertions: [], steps: [], evidence: [] });
    return;
  }

  const policy = new PolicyExecutor(config.actionSchema, { ...job.environment, stepBudget: bundle.journey.data.step_budget });
  const result = await runJourney(bundle, policy);

  const evidence = [];
  for (const e of result.evidence) {
    const objectKey = `runs/${job.runId}/${job.attemptId}/${e.name}`;
    await minio.putObject(config.minio.bucket, objectKey, e.body, e.bytes, { 'Content-Type': e.contentType, 'x-amz-meta-sha256': e.sha256 });
    evidence.push({ name: e.name, caseId: e.caseId, objectKey, sha256: e.sha256, bytes: e.bytes, contentType: e.contentType });
  }
  const res = await report({ status: 'Completed', verdict: result.verdict, cases: result.cases, assertions: result.assertions, steps: result.steps, evidence, blockedRequests: result.blockedRequests });
  if (!res.ok) throw new Error(`report thất bại: ${res.status} ${await res.text()}`);
  console.log(`[worker] run ${job.runId} -> ${result.verdict}`);
}

async function connectWithRetry() {
  for (let i = 1; ; i++) {
    try {
      return await amqp.connect(config.rabbitUrl);
    } catch (err) {
      if (i >= 30) throw err;
      console.log(`[worker] chờ RabbitMQ (${i})...`);
      await new Promise((r) => setTimeout(r, 2000));
    }
  }
}

async function main() {
  if (!(await minio.bucketExists(config.minio.bucket).catch(() => false))) await minio.makeBucket(config.minio.bucket);
  const conn = await connectWithRetry();
  const ch = await conn.createChannel();
  await ch.assertQueue(config.queue, { durable: true });
  await ch.prefetch(1); // một browser job mỗi worker
  console.log(`[worker] đang nghe queue ${config.queue}`);
  await ch.consume(config.queue, async (msg) => {
    if (!msg) return;
    try {
      const raw = JSON.parse(msg.content.toString());
      // Control Plane gửi qua MassTransit: nội dung nằm trong trường "message" của envelope.
      await handle((raw.message ?? raw) as RunJob);
      ch.ack(msg);
    } catch (err) {
      console.error('[worker] lỗi xử lý job:', err);
      // Không requeue vô hạn; Control Plane có thể tạo attempt mới.
      ch.nack(msg, false, false);
    }
  });
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
