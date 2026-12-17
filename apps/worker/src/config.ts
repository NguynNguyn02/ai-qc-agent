import path from 'node:path';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(here, '../../..');

export const config = {
  rabbitUrl: process.env.RABBITMQ_URL ?? 'amqp://qc:qc-local-only@localhost:5672',
  queue: process.env.RUN_QUEUE ?? 'qc.runs',
  controlPlaneUrl: process.env.CONTROL_PLANE_URL ?? 'http://localhost:8080',
  workerToken: process.env.WORKER_TOKEN ?? 'dev-worker-token-change-me',
  assetsDir: process.env.QC_ASSETS_DIR ?? path.join(repoRoot, 'qc-assets'),
  actionSchema: process.env.ACTION_SCHEMA ?? path.join(repoRoot, 'schemas', 'action.schema.json'),
  minio: {
    endPoint: process.env.MINIO_ENDPOINT ?? 'localhost',
    port: Number(process.env.MINIO_PORT ?? 9000),
    useSSL: false,
    accessKey: process.env.MINIO_ACCESS_KEY ?? 'qcminio',
    secretKey: process.env.MINIO_SECRET_KEY ?? 'qcminio-local-only',
    bucket: process.env.MINIO_BUCKET ?? 'evidence',
  },
};
