# SMART TECH STORE — bản phác thảo, đối chiếu và nghiệm thu V1.8.1

## A. Phác thảo UI mục tiêu (không phải ảnh chụp hoặc chức năng đã chạy)

**Header:** thanh ưu đãi tối giản → logo STS xanh/tím → tìm kiếm sản phẩm → tài khoản và giỏ hàng; thanh danh mục và trợ lý AI.

**Trang chủ:** hero 2 cột với thông điệp và CTA, danh mục thiết bị có icon, danh sách sản phẩm từ SQL Server, thông tin giao hàng/bảo hành, footer. Khi API lỗi cần hiển thị thông báo + nút tải lại, không giả lập sản phẩm.

**Danh sách / chi tiết sản phẩm:** ảnh thật và dự phòng, SKU, tồn khả dụng, giá, tìm kiếm, lọc, nút thêm giỏ; sản phẩm không tồn kho không được mua.

**Giỏ/checkout:** bảng SKU/số lượng/đơn giá; form nhận hàng; thanh toán COD; trạng thái tạo đơn; Idempotency-Key xử lý gửi lại.

**Tài khoản:** lịch sử đơn, trạng thái đơn, hủy đơn theo điều kiện và thông báo.

**Admin:** dashboard KPI thật, bảng sản phẩm/đơn/kho, bộ lọc ngày, báo cáo doanh thu và xuất Excel, khu AI dự báo → đề xuất nhập → mô phỏng → theo dõi sai số.

**AI khách hàng:** trợ lý sản phẩm hiện có; PC Builder/tìm ảnh chỉ hiển thị là chưa triển khai khi chưa có xử lý thực tế.

## B. Đối chiếu mục tiêu với source hiện hữu

| Khu vực | Source hiện có | Tình trạng xác nhận |
|---|---|---|
| STS logo và palette | Có | Đã có file/stylesheet; chưa render trên Windows tại lần kiểm toán này |
| Trang chủ + dải danh mục | Có | Chưa kiểm tra trình duyệt V1.8 |
| Danh sách/chi tiết SKU | Có | Phụ thuộc SQL/API, chưa kiểm thử tích hợp |
| Giỏ COD + hủy | Có | Backend build V1.7.1 theo log người dùng; chưa chạy integration |
| Dashboard + Excel | Có code | Chưa đối soát doanh thu/Excel với SQL thật |
| FastAPI dự báo | Có | 39 test Python đạt tại môi trường kiểm toán |
| Chatbot RAG, PC Builder, Visual Search | Chưa hoàn chỉnh | Không được đánh dấu hoàn thành |
| React build V1.8 | Chưa xác nhận | npm offline thiếu @types/node trong môi trường kiểm toán |
| .NET build V1.8.1 | Chưa xác nhận | Máy kiểm toán không có .NET SDK |

## C. SDLC + ADLC: điều kiện nghiệm thu

1. **Build:** `dotnet build backend/SmartTech.Api/SmartTech.Api.csproj` và trong `frontend`: `npm install`, `npm run build`. Bảo toàn output như bằng chứng.
2. **Start:** chạy `CHAY_SMART_TECH_STORE.ps1` trên Windows Development với instance SQL xác nhận. Dùng `tools/VERIFY_RUNTIME.ps1`; bốn kiểm tra Frontend, API liveness, SQL readiness, FastAPI phải đạt HTTP 200.
3. **Database:** sao lưu trước; seed chỉ dùng ở database Development; trang sản phẩm phải trả đúng dữ liệu; CORS không bị chặn trên `127.0.0.1:5173`.
4. **Nghiệp vụ:** đăng ký, đăng nhập, giỏ, checkout COD, retry không tạo trùng, hủy đơn và hoàn Reserved, Admin cập nhật trạng thái; thử trường hợp hai người mua SKU cuối.
5. **Báo cáo:** đối soát doanh thu hoàn tất, lợi nhuận gộp, top SKU theo số lượng/lợi nhuận và Excel theo kỳ.
6. **AI:** FastAPI health; dự báo dựa trên lịch sử hợp lệ, MAE/RMSE/WAPE, đề xuất nhập không tự động tạo phiếu.
7. **UX:** duyệt riêng desktop và điện thoại: header, sản phẩm, chi tiết, giỏ, đăng nhập, checkout, account, dashboard, báo cáo và workspace AI; chụp screenshot từ web chạy thật.
8. **Security:** rà soát `npm audit` và cảnh báo NuGet; loại bỏ secret khỏi ZIP; chỉ dùng dữ liệu demo có nhãn.

## D. Phát hiện và sửa mã nguồn trong V1.8.1

- **CORS development:** Vite được bật trên `127.0.0.1:5173` trong khi backend chỉ cho phép `localhost:5173`. Bổ sung origin loopback `127.0.0.1` trong **Development**, không nới CORS ở production.
- Thêm `tools/VERIFY_RUNTIME.ps1` phân biệt API đang sống và SQL Server readiness, in log rút gọn mà không đọc file secret.
- Giữ nguyên endpoint API và xử lý nghiệp vụ, không tạo dữ liệu giả trong frontend.

## E. Bằng chứng tại phiên rà soát

- Python FastAPI: **39/39 tests passed** (`python3 -m pytest -q`).
- npm frontend: **không chạy được `npm install --offline`** vì thiếu `@types/node` trong cache; không suy ra build pass.
- Backend: **không có dotnet SDK trong môi trường hiện tại**; log từ máy người dùng trước đó xác nhận V1.7.1 build thành công, không phải V1.8.1.
- Các HTTP endpoint/SQL Server/ảnh website chạy thật: **chưa nghiệm thu trong phiên này**.

**Không được gọi bản ZIP này là hoàn thiện 100% cho đến khi tất cả các điều kiện trên có kết quả chạy thật.**
