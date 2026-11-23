> **V2.2 incremental update:** A real, deterministic PC compatibility form is available at `/pc-compatibility`; see `docs/CHANGELOG_V2_2.md` and `docs/QA_EVIDENCE_V2_2.md`. This release is **not** the 100% acceptance-ready ecommerce system.

# SMART TECH STORE V2.1 — catalog + saved/compare + verification

**START ON WINDOWS (PowerShell from extracted project directory):**

```powershell
powershell -ExecutionPolicy Bypass -File .\CHAY_TAT_CA.ps1 -SqlServer "LAPTOP-FGT2G759\SQLEXPRESS" -DemoData
```

On other machines replace the instance name. Requires .NET 10 SDK, Node.js/npm, Python 3.11/3.12 and SQL Server. The script validates builds and shows separate service errors; it does **not** install SQL Server. **Never run -DemoData on your production database.**

For actual acceptance status see `docs/REVIEW_AND_ACCEPTANCE_V2_1.md`. New saved/compare controls use browser-local storage and are not account-synced. 233 of 250 catalog assets remain **category illustrations**, not real product photographs.

---

> **V1.5 Business Analytics:** Xem `docs/CHANGELOG_V1_5_ANALYTICS.md`. Admin → Báo cáo kinh doanh; có bộ lọc, biểu đồ và Excel theo kỳ. Chưa kiểm thử build .NET/React hoặc SQL Server trên máy đích.

# SMART TECH STORE – Đồ án II

> **Tình trạng: bản source khởi đầu có luồng nghiệp vụ chạy được theo thiết kế, CHƯA phải đồ án hoàn thiện và CHƯA được build end-to-end trong môi trường hiện tại.** Môi trường tạo mã nguồn không có .NET SDK, SQL Server hay quyền tải npm packages. Không được trình bày mã nguồn này là sản phẩm đã kiểm thử đạt.

## 1. Công nghệ

- Frontend: React 18 + TypeScript + Vite, CSS responsive, Recharts.
- Backend: C# ASP.NET Core 10 Minimal API + EF Core 10 + SQL Server.
- AI: Python FastAPI + pandas + scikit-learn; Random Forest theo tuần, baseline moving average 4 tuần.
- Excel: ClosedXML, nhiều sheet, công thức, bộ lọc và định dạng.

## 2. Tính năng **đã được viết mã** (cần kiểm thử trên Windows)

| Phân hệ | Có source | Giới hạn |
|---|---|---|
| Danh sách, chi tiết sản phẩm, danh mục | Có | Dữ liệu demo cần bật rõ ràng |
| Đăng ký, đăng nhập, JWT, phân vai trò | Có | Cần audit bảo mật trước môi trường công khai |
| Giỏ hàng, cập nhật số lượng, xóa | Có | Chỉ dành cho tài khoản đăng nhập |
| Đặt đơn COD, giữ hàng trong transaction | Có | Chưa kết nối cổng thanh toán online |
| Admin chuyển trạng thái đơn, xuất kho | Có | Chưa có xử lý hoàn trả, hoàn tiền |
| Kho SKU và phiếu nhập đơn giản | Có | Chưa có nhà cung cấp/PO đầy đủ |
| Dashboard doanh thu/giá vốn/lợi nhuận | Có | Giá vốn theo snapshot SKU, không phải kế toán toàn diện |
| Xuất Excel | Có | 4 sheet + công thức, bao gồm kết quả đánh giá AI; biểu đồ Excel chưa có |
| AI dự báo, baseline, MAE/WAPE | Có | Cần ít nhất 20 tuần liên tục/1 SKU, đã có RMSE; chưa có model registry |
| Đề xuất nhập kho | Có | Công thức sơ khởi; chưa dùng lead time và hàng đang về |
| Trợ lý tra cứu sản phẩm từ DB | Có | Rule-based mặc định, có nhánh LLM khi cấu hình API key, chưa kiểm thử với tài khoản LLM thật |
| Thông báo trong tài khoản | Có | Worker nhắc giỏ theo opt-in khi bật cấu hình; chưa tích hợp Zalo |
| Bảo hành sau khi hoàn tất đơn | Có | Tạo bản ghi bảo hành và email outbox; chưa quản lý serial/IMEI và hồ sơ yêu cầu bảo hành |

**Chưa có:** kết nối Zalo, giao diện nhân viên chuyển tiếp, xác thực SMTP gửi thật chưa được kiểm thử, thanh toán sandbox/thật, email SMTP, Zalo OA, chatbot LLM/RAG, tìm bằng ảnh, nhập dữ liệu thị trường đa nguồn, recommendation engine, CRM giỏ hàng bỏ dở, CRUD admin sản phẩm, kiểm thử backend tự động, bảng thống kê nâng cao và tài liệu UML đầy đủ. Các phần này không được mô phỏng là đã hoạt động.

## 3. Cài đặt trên Windows bằng VS Code và SQL Server

### Yêu cầu

- Visual Studio Code, SQL Server (Express/Developer), SQL Server Management Studio.
- .NET **10 SDK**, Node.js 22 LTS, Python 3.11 hoặc 3.12 (khuyên dùng 3.11 để cài scipy/scikit-learn dễ hơn).
- Internet để tải NuGet, npm, pip dependencies ở lần cài đầu.

### SQL Server và backend

1. Mở cả thư mục `SMART_TECH_STORE` bằng VS Code.
2. Vào `backend/SmartTech.Api/appsettings.json`, chỉnh `ConnectionStrings:Default` cho SQL Server Windows của bạn, ví dụ `Server=localhost\\SQLEXPRESS;Database=SmartTechStore;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true`. Trong JSON cần dùng `\\` để biểu diễn một dấu backslash thực tế.
3. **Không viết JWT secret vào source**. Mở terminal:

```powershell
cd backend/SmartTech.Api
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "THAY-BANG-CHUOI-NGAU-NHIEN-TREN-32-KY-TU-RIENG-CUA-BAN"
dotnet user-secrets set "AI:InternalKey" "THAY-BANG-MAT-KHAU-DICH-VU-AI-RIENG"
dotnet restore
# Chạy API và tạo cấu trúc SQL Server (EnsureCreated chỉ được dùng cho bản demo)
dotnet run
```

4. Với DB hoàn toàn mới, bật `Demo:Seed=true` **chỉ ở Development** trong `appsettings.Development.json` (file này bị gitignore), rồi chạy API lần đầu để tạo database và 3 sản phẩm **giả lập được đánh dấu Demo**. Tắt cờ khi đã tạo xong.

`appsettings.Development.json` ví dụ:

```json
{"Demo":{"Seed":true}}
```

5. Tạo tài khoản Admin từ terminal riêng sau khi đã có database (dừng API đang chạy trước):

```powershell
dotnet run -- --create-admin admin@local.test "CHON-MAT-KHAU-ADMIN-DAI-VA-KHAC-BIET" "Quản trị viên"
```

Chạy lại `dotnet run` để phục vụ API ở **http://localhost:5000**. Swagger Development ở `/swagger`.

> Giới hạn: `EnsureCreated` không sinh migration lịch sử. Trước khi mở rộng/production, chuyển sang EF Core Migrations; không dùng `EnsureCreated` trên cơ sở dữ liệu đã quản trị bằng migration.

### AI Service

```powershell
cd ai-service
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
pip install -r requirements.txt
$env:AI_INTERNAL_KEY="THAY-BANG-MAT-KHAU-DICH-VU-AI-RIENG"
uvicorn app.main:app --reload --port 8000
```

Dùng **cùng** giá trị `AI_INTERNAL_KEY` với `AI:InternalKey` của ASP.NET Core.

### Frontend

```powershell
cd frontend
npm install
npm run dev
```

Mở **http://localhost:5173**. Dùng `npm run build` kiểm tra TypeScript production build.

## 4. Demo từng bước

1. Đăng nhập tài khoản khách được đăng ký trong UI.
2. Xem laptop/điện thoại, chọn biến thể, thêm vào giỏ.
3. Checkout COD và thấy mã đơn thực tế.
4. Đăng nhập Admin trên trình duyệt khác; xác nhận đơn → đánh dấu xuất giao → hoàn thành.
5. Kiểm tra kho SKU thay đổi đúng lúc chuyển `Shipped`.
6. Kiểm tra dashboard chỉ nhận doanh thu `Completed`, đăng nhập khách kiểm tra thông báo và bảo hành.
7. Xuất Excel, đối chiếu số tiền với bảng đơn hàng.
8. Nếu muốn demo ML bằng dữ liệu tổng hợp **được ghi nhãn**, chạy `database/OPTIONAL_SYNTHETIC_AI_DATA.sql` trên database demo, sau đó vào Admin → Dự báo AI → Chạy dự báo. **Đây chỉ chứng minh pipeline chạy, không thể lấy số đo này khẳng định chất lượng mô hình thực tế.**
9. Khi chạy AI với lịch sử quá ngắn, hệ thống trả thông báo không đủ dữ liệu thay vì tạo kết quả giả.

## 5. An toàn và kiểm thử cần hoàn tất

- Kiểm thử race condition khi 2 khách mua SKU cuối cùng, nhất là mức cô lập SQL Server và deadlock retry.
- Thêm idempotency key cho checkout và xử lý callback thanh toán trước khi kết nối nhà cung cấp thật.
- Di chuyển JWT ở frontend từ localStorage sang giải pháp cookie HttpOnly + CSRF để giảm rủi ro XSS.
- Không mở tài khoản Admin demo ra Internet, sử dụng HTTPS.
- Viết integration tests, migration, transaction rollback, và test permissions.
- Mô-đun dự báo có leakage checks, thêm RMSE, holdout cuối cùng và rolling-origin nhiều mốc.
- Viết PlantUML theo luồng đã được code, không vẽ sơ đồ khác logic.

## 6. Mở rộng theo yêu cầu Đồ án II

Xem `docs/ROADMAP.md` và `docs/UML_MAPPING.md`. Trọng tâm bắt buộc: AI dự báo nhu cầu + baseline + đánh giá + đề xuất nhập kho. Chatbot LLM, tìm ảnh, Zalo và thị trường đa nguồn là extension không nên công bố hoàn thành trước khi kết nối/kiểm thử thật.

## 7. Email & cart reminders (tùy chọn)

Backend có bảng `MailOutbox` để lưu email giao dịch khi đặt hàng/hoàn tất bảo hành. Worker chỉ thực sự gửi nếu `Email:Enabled=true` và cấu hình SMTP đúng bằng **user-secrets hoặc biến môi trường** (không commit mật khẩu). Ví dụ `dotnet user-secrets set "Email:Password" "YOUR_SMTP_APP_PASSWORD"`, `Email:Host`, `Email:FromAddress`, `Email:Username` và `Email:Enabled`. Không có cấu hình SMTP, email nằm trong outbox nhưng **không được gửi**. Hệ thống không tuyên bố đã gửi khi chưa có `Status=Sent`.

Nhắc giỏ đang tắt mặc định (`Notifications:CartReminderEnabled=false`). Khi bật, chỉ tạo notification trong tài khoản cho khách chủ động bật opt-in, giỏ bỏ dở ít nhất 1 giờ và tối đa 1 lần/ngày. Không tự gửi qua Zalo hay email marketing.

## 8. Cấu hình Chatbot LLM tùy chọn

Mặc định `LLM:Enabled=false` và chat trả lời tra cứu catalog. Để bật LLM, thêm qua `dotnet user-secrets set "LLM:ApiKey" "YOUR_API_KEY"`, `dotnet user-secrets set "LLM:Enabled" "true"`. Mô hình và BaseUrl cấu hình trong appsettings, backend gửi tối đa danh sách sản phẩm đã lọc cho provider và sử dụng prompt không bịa thông tin. **Chưa có hội thoại dài/RAG vector hay handoff**. Nếu provider lỗi, chế độ tra cứu catalog vẫn hoạt động.

## 6. Bổ sung V0.2 – Business Scenario Simulator (2026-11-04)

- **Đã viết mã**: endpoint FastAPI `POST /internal/simulation/run` có `x-internal-key`; backend proxy chỉ dành cho Admin `POST /api/admin/simulation/run`; tab **Mô phỏng kho** trong Admin; mô hình Monte Carlo độc lập với đơn hàng thật và có ngân sách, độ biến động nhu cầu, lead time, giá vốn, chi phí lưu kho/thiếu hàng.
- **Đã kiểm thử trong môi trường tạo source**: 6 Python tests PASS (1 test forecast có sẵn + 5 test mô phỏng), gồm tính lặp lại, giới hạn ngân sách, chậm giao hàng, xác thực API và dữ liệu đầu vào.
- **Chưa kiểm thử end-to-end**: frontend build và backend .NET build trên Windows/SQL Server, do môi trường không có .NET SDK và frontend dependencies chưa được cài. Không được hiểu giao diện mới là đã được xác nhận chạy thực tế.
- **Giới hạn mô hình**: đây là mô phỏng WHAT-IF theo giả định, chưa đủ dữ liệu/hệ thống cập nhật liên tục để gọi là Digital Twin doanh nghiệp được kiểm định. Chưa có supplier constraints đầy đủ, thuế, hoàn hàng, chi phí vận chuyển cố định hay lịch nhập hàng nhiều đợt.
- UML ban đầu: `docs/uml/Simulation_Sequence.puml` và `docs/uml/Forecast_Activity.puml`. Cần rà soát lại khi backend được build và chạy tích hợp.

## V0.4 - verified scope and limitations (2026-11-04)

See `docs/CHANGELOG_V0_4.md`. The AI forecast service now validates weekly data gaps and stockout-contaminated history, and uses walk-forward metrics to pick a simple baseline when it beats Random Forest. **13 Python tests passed locally.** This is not a substitute for C# / SQL Server / browser integration testing. Browser npm dependencies could not be installed in the present runtime. Do not present V0.4 as a completed 20-module AI platform.

When using Windows + VS Code, complete dependency installation and verify `npm run build`, `dotnet build`, API-to-SQL tests and a full COD order flow before claiming the website is ready for demonstration. For AI test setup install `pytest` and `httpx` in addition to the listed runtime dependencies.


## V0.5 – Xem trước nhập hàng theo AI

Trang Admin có tab **Nhập kho AI** sau khi đã có dữ liệu dự báo. Kết quả chỉ tính toán và giải thích, không tự động tạo phiếu nhập. Xem `docs/CHANGELOG_V0_5.md` và `docs/uml/Replenishment_Preview_Sequence.puml` để biết endpoint, giới hạn kỹ thuật và kiểm thử.

## V0.8 – Bảo vệ checkout trước yêu cầu gửi lặp

Bản V0.8 yêu cầu header `Idempotency-Key` ở endpoint `POST /api/orders`. Frontend lưu UUID cho một lần checkout trong `sessionStorage`, dùng lại khi retry và xóa khi đặt hàng thành công. Backend lưu khóa theo đơn và có unique index trên `(UserId, ClientRequestId)`.

**Nếu đang sử dụng database V0.7:** Sao lưu database, chạy `database/UPGRADE_V0_8.sql` trong SQL Server Management Studio trước khi chạy V0.8. Database tạo mới bằng mô hình V0.8 sẽ có trường mới. `EnsureCreated` **không tự cập nhật schema cũ**.

Xem `docs/CHANGELOG_V0_8.md` để biết giới hạn và bộ test phải thực hiện trên Windows. Python regression suite 29/29 PASS; thay đổi C# chưa kiểm thử build/integration do môi trường hiện tại thiếu .NET SDK, SQL Server và không tải được npm packages. **Không được coi V0.8 là bản nghiệm thu hoàn chỉnh.**


## V0.9 – Hủy đơn hàng COD bởi khách hàng

Từ trang Tài khoản, khách có thể hủy đơn của chính mình trong trạng thái `AwaitingConfirmation`. Server kiểm tra ownership và trạng thái trước khi trả lại số lượng `Reserved` trong transaction. Không cho hủy các đơn đã xử lý hoặc đã giao. Xem `docs/CHANGELOG_V0_9.md` và `docs/uml/Customer_Cancel_Order_Sequence.puml`. **Cần chạy build và kiểm thử SQL Server trên Windows trước khi đưa vào demo.**

## V1.0 – Checkout hardening & operational smoke test

See `docs/CHANGELOG_V1_0.md`. This version rejects reuse of the same checkout idempotency key with changed shipping details and validates inventory before admin stock decrements. Execute `tools/smoke-cod.ps1` against a running local SQL Server-backed API to validate the COD happy path; it has **not** been run in the source-generation environment. The only completed runtime tests for this release are 29 Python tests. No claim is made that the website passes end-to-end testing.

## Nâng cấp V1.1 – Giám sát chất lượng dự báo sau triển khai

Có thêm API nội bộ `POST /internal/forecast/monitor` và API Admin `GET /api/admin/forecast/monitor` cùng trang **Quản trị → Giám sát AI**. Chỉ đối chiếu kỳ đã kết thúc và có số liệu bán hàng quan sát được; cảnh báo là ngưỡng kiểm tra, không phải bằng chứng thống kê xác định data drift. Không yêu cầu thay đổi schema SQL Server ở phiên bản này. Chi tiết và giới hạn kiểm thử tại `docs/CHANGELOG_V1_1.md`.


## V1.2 – SDLC + ADLC / kiểm chứng thực tế

- Kiểm thử các thành phần có môi trường: `pwsh -File tools/verify.ps1` (Windows PowerShell: `powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1`) hoặc `bash tools/verify.sh`. Nếu thiếu SDK/dependencies, script ghi **NOT RUN** và trả mã lỗi.
- Sau khi SQL Server và backend chạy: `powershell -ExecutionPolicy Bypass -File .\tools\smoke-readiness.ps1`. Endpoint `/api/health/ready` kiểm tra kết nối SQL Server, trả 503 khi chưa sẵn sàng.
- Đọc `docs/SDLC_ADLC_EXECUTION_V1_2.md` và `docs/CHANGELOG_V1_2.md` trước khi công bố trạng thái nghiệm thu.
- Lưu ý: source backend hiện có `TargetFramework=net10.0`, cần .NET 10 SDK; không tự suy diễn dùng .NET 8.

## V1.3 – Windows launcher và kiểm tra readiness

Xem **`BAT_DAU_O_DAY.md`** và chạy `CHAY_SMART_TECH_STORE.ps1`. Phiên bản này bổ sung quá trình khởi động Development kiểm soát được (không phải xác nhận mọi tính năng chạy hoàn chỉnh). Khóa development được tạo ở `.local/development-secrets.json` không đưa vào ZIP hoặc Git. `Demo:AutoCreate` chỉ bật bằng launcher ở Development. **Bắt buộc có SQL Server và các SDK trên máy.**

## Bản thương hiệu V1.4

Trang web sử dụng logo STS xanh–tím, file tại `frontend/public/brand`, hướng dẫn màu sắc tại `docs/BRAND_GUIDE_V1_4.md`. Logic API và database không đổi.

## V1.7 – Gom 5 phân hệ AI và minh bạch trạng thái

- **Khách hàng:** `/ai-tools` → STS AI Shopping Assistant (truy cập chatbot hiện hữu) và STS AI PC & Device Advisor (đường đến catalog; PC Builder/Visual Search chưa có).
- **Quản trị:** Admin sidebar gom Forecast, Replenishment, Simulation, Quality, Monitoring vào `AI Nhu cầu & Kho`; thêm các workspace `AI Khách hàng & Rủi ro`, `AI Business Copilot` với link đến nghiệp vụ thật và ghi rõ hạng mục AI chưa triển khai.
- Không thay đổi hợp đồng API, nghiệp vụ bán hàng, schema SQL Server, mô hình AI hiện có.
- Xem `docs/AI_FIVE_WORKSPACES_V1_7.md` để biết giới hạn và bằng chứng kiểm thử.


## V1.9 — Danh mục sản phẩm có thật
- Thêm 17 model thiết bị có thật và ảnh tham chiếu từ Wikimedia Commons vào database Development khi dùng `-DemoData`.
- Không khai báo giá, giá vốn hoặc tồn kho giả: tất cả mặt hàng mới ở trạng thái CHƯA MỞ BÁN cho tới khi quản trị xác minh giá và nhập kho.
- Cơ chế seed an toàn: bổ sung theo slug, không ghi đè danh mục/đơn hàng hiện có.
- Xem `docs/REAL_PRODUCT_IMAGES.md` để kiểm tra bản quyền/nguồn ảnh và giới hạn.
- Chưa coi đây là bản hoàn thiện 100%; phải kiểm thử Backend + SQL Server + browser end-to-end trên máy đích.
