# AI QC Agent — khung dự án v0.1

Bộ khung chạy được của nền tảng AI QC theo **Đề xuất v6.5** (Mục 5, 6, 7, 11, 13, 14, 22). Phạm vi là **v0.1 / Phase 1**: Shadow và DEV Preview, chạy hoàn toàn cục bộ trên **mock shop**, không dùng domain thật.

Nguyên tắc giữ đúng theo đề xuất:

- **AI đề xuất, hệ thống kiểm soát, QC quyết định.** Mọi action (từ journey đã duyệt hoặc do AI đề xuất) phải hợp schema Action DSL và qua Policy Executor rồi mới được Playwright thực thi.
- **Oracle là trọng tài.** Expected lấy từ fixture đã duyệt, không lấy từ màn hình. AI không được sửa oracle/fixture. Thiếu căn cứ thì `INCONCLUSIVE`, thiếu quyền thì `BLOCKED`, không bao giờ tự `PASS`.
- **Claude Code CLI qua Gateway, không dùng API.** v0.1 có interface `IAiProvider`, `FakeAiProvider` cho CI và `ClaudeCliProvider` **mặc định tắt** cho tới khi qua gate C0/C1 (Mục 22).

## Cấu trúc

```
ai-qc-agent/
├─ apps/
│  ├─ control-plane/   ASP.NET Core 8, dựng trên base csharp-base-api (đổi tên BaseApi -> AiQc)
│  ├─ worker/          Browser Worker: TypeScript + Playwright, Policy Executor, Oracle Engine
│  ├─ portal/          Vue 3: tạo run, xem tiến độ, verdict, evidence
│  └─ mock-shop/       Cửa hàng giả lập (Node, không thư viện) để kiểm thử
├─ qc-assets/          Tài sản QC đã duyệt (review qua Git, AI chỉ đọc)
│  ├─ specs/           qc-spec ORDER-001 (Mục 7)
│  ├─ oracles/         Oracle Registry: binding có kiểu + assertion AST
│  ├─ fixtures/        Fixture với expected độc lập (350.000đ)
│  └─ journeys/        JourneyVersion đã duyệt (Action DSL)
├─ schemas/            action.schema.json — Action DSL giới hạn
├─ docker-compose.yml
└─ .env.example
```

### Control Plane (theo base của bạn)

Giữ nguyên kiến trúc base: Controller → Command/Query (MediatR) → Repository → `AppDbContext` (EF Core SQL Server), FluentValidation, JWT, Serilog, MassTransit RabbitMQ. Phần thêm cho AI QC:

| Lớp | Thêm mới |
|---|---|
| Domain | `Models/Qc/*` (QcProject, QcEnvironment, TestRun, TestAttempt, Evidence, QcAuditEvent, ModelInvocationAudit), `Interfaces/Qc/*` |
| Application | `Commands/Qc/*` (tạo project/môi trường/run, hủy run, worker nhận lease, worker báo kết quả), `Queries/Qc/*` |
| Infrastructure | `Repository/Qc/*`, `Qc/QcAssetCatalog` (đọc YAML + SHA-256), `Qc/RunDispatcher` (MassTransit), `Qc/MinioEvidenceStore`, `Ai/*` (AI Gateway) |
| Api | `QcProjectController`, `RunController`, `WorkerController` (nội bộ), `AiController`, `DevAuthController` (chỉ local) |
| database | `000_create_databases.sql`, `002_create_tables_qc.sql`, `003_seed_demo.sql`, `events/001_create_table_StoredEvent.sql`, `init-db.sh` |

Sửa vào code base: thêm `modelBuilder.Ignore<Event>()` trong `AppDbContext` (nếu không EF coi `Entity.DomainEvents` là navigation và báo lỗi thiếu khóa), và đặt `NameClaimType="name"`, `RoleClaimType="role"` trong JWT để `[Authorize(Roles=...)]` dùng được.

## Chạy thử

Yêu cầu: Docker Desktop (cấp tối thiểu 4 GB RAM, SQL Server cần khoảng 2 GB).

```bash
cp .env.example .env          # đổi mật khẩu nếu muốn
docker compose up -d --build
```

Mở **http://localhost:8080**, đăng nhập thử với role `qc` + `operator`, rồi chạy journey `ORDER-001` trên hai môi trường:

| Môi trường | Ứng dụng | Kết quả mong đợi |
|---|---|---|
| `local-mock` | mock shop đúng | **PASS**: 2 × 100.000đ + 3 × 50.000đ = 350.000đ |
| `local-mock-buggy` | mock shop lưu đơn giá A = 125.000đ | **FAIL**: tổng 400.000đ, dù vẫn báo "Tạo đơn thành công" và tổng vẫn khớp các dòng |

Ca thứ hai chính là ví dụ ở Mục 6.3.1: assertion "nhất quán nội bộ" vẫn PASS, nhưng assertion so với expected độc lập từ fixture thì FAIL, nên verdict chung là FAIL.

Địa chỉ khác: Swagger http://localhost:5080/swagger, RabbitMQ http://localhost:15672, MinIO console http://localhost:9001, mock shop http://localhost:3000 và http://localhost:3001.

### Gọi API trực tiếp

```bash
TOKEN=$(curl -s -X POST localhost:5080/api/auth/dev-token -H 'content-type: application/json' \
  -d '{"username":"qc.demo","roles":["qc","operator"]}' | jq -r .token)

curl -X POST localhost:5080/api/runs -H "authorization: Bearer $TOKEN" -H 'content-type: application/json' \
  -H 'Idempotency-Key: demo-1' \
  -d '{"projectId":"11111111-1111-1111-1111-111111111111","environmentName":"local-mock-buggy","journeyId":"ORDER-001","purpose":"Shadow"}'

curl localhost:5080/api/runs/<id> -H "authorization: Bearer $TOKEN"
```

### Chạy từng phần khi phát triển

```bash
# Mock shop
node apps/mock-shop/server.mjs                     # BUG_MODE=price_a_125k để bật lỗi

# Worker: test đơn vị (oracle engine + policy), không cần browser
cd apps/worker && npm install && npm test

# Worker: chạy journey trực tiếp, không cần queue/DB (DEV Preview)
npx playwright install chromium
npm run local -- --journey ORDER-001 --base-url http://localhost:3000

# Control Plane: cần SQL Server + RabbitMQ (có thể chỉ bật 2 service này bằng compose)
cd apps/control-plane && dotnet run --project src/AiQc.Api

# Portal
cd apps/portal && npm install && npm run dev        # http://localhost:5173, proxy /api -> :5080
```

## Luồng một run

1. QC/Operator gọi `POST /api/runs` (có `Idempotency-Key`). Control Plane kiểm tra trạng thái journey/oracle/fixture theo purpose (Shadow chỉ nhận `Approved`, DevPreview nhận thêm `Provisional`), **pin SHA-256** ba file, ghi audit, gửi job vào queue `qc.runs`.
2. Worker kéo job, gọi `start` để nhận lease (job giao lại lần hai bị 409 và bỏ qua), **tính lại hash** và từ chối nếu file đã đổi.
3. Mỗi case chạy trong browser context riêng. Policy Executor kiểm tra schema, ngân sách bước, allowlist host, quyền ghi. Mọi request ra ngoài allowlist bị chặn và ghi lại.
4. Bước `observe` đọc binding có kiểu từ `data-testid` (tiền là số nguyên đơn vị nhỏ nhất, không dùng float).
5. Oracle Engine chấm từng assertion, gộp verdict `FAIL > BLOCKED > INCONCLUSIVE > PASS`.
6. Ảnh chụp lên MinIO kèm checksum; kết quả về Control Plane. Hết lease thì worker cũ không ghi được kết quả.

Hai mạng Docker tách biệt: `control` (DB, queue, MinIO, Control Plane, Portal) và `target` (mock shop). Chỉ worker nằm ở cả hai, nên Control Plane không tự truy cập ứng dụng được kiểm thử.

## Thêm một journey mới

1. BA viết AC trong `qc-assets/specs/`.
2. Khai báo fixture với expected độc lập trong `qc-assets/fixtures/`.
3. Khai báo binding và assertion trong `qc-assets/oracles/` (toán tử: `equals`, `not_equals`, `greater_than`, `sum`, `count`, `contains`, `matches`, `exists`).
4. Viết các bước trong `qc-assets/journeys/` theo `schemas/action.schema.json`, dùng `data-testid` hoặc role/name.
5. BA/QC review qua pull request rồi mới đổi `status` sang `Approved`.

## Chưa có trong v0.1 (theo lộ trình Mục 14)

- Bug Inbox, duyệt lỗi, retest thủ công: v0.2a.
- Đồng bộ tracker (outbox), import kết quả CI: v0.2b.
- Discovery, graph màn hình, journey proposal: v0.3.
- AI điều khiển UI từng bước: chỉ bật sau benchmark và gate C1/C2. Khi bật, action do AI đề xuất vẫn đi qua đúng Policy Executor và schema ở trên.
- Redaction DOM/ảnh trước khi gửi model, vault cho secret, CLI Runner Pool cô lập (non-root, rootfs read-only, egress riêng): cần DevOps/Security trước khi nối môi trường thật.

## Lưu ý

- `DevAuthController` chỉ để chạy demo cục bộ, bật bằng `DevAuth:Enabled=true`. Môi trường thật dùng IdP của tổ chức.
- Image `minio/minio` trên Docker Hub đã ngừng phát hành, nên compose dùng `bitnamilegacy/minio`. Có thể thay bằng MinIO/S3 nội bộ.
- SQL Server image chỉ có cho x86_64. Trên Mac Apple Silicon, bật Rosetta trong Docker Desktop.
