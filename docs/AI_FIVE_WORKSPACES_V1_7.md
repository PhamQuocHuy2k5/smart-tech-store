# SMART TECH STORE V1.7 — AI được tổ chức thành 5 phân hệ

## Mục tiêu
Giảm menu trùng lặp, nhóm theo nghiệp vụ và phân quyền, **không đánh tráo việc có giao diện với việc đã có mô hình AI thực**. Đây là thay đổi điều hướng/UX trên nguồn V1.6; không thay đổi logic giao dịch, SQL Server hoặc mô hình Python.

| Workspace | Đối tượng | Chức năng thực tế trong source | Chưa triển khai / chưa nghiệm thu |
|---|---|---|---|
| STS AI Shopping Assistant | Customer | `/assistant` → `/api/ai/chat`: tra cứu catalog rule-based; LLM grounded chỉ khi có cấu hình, chưa phải RAG vector | Recommendation ML, Smart Compare đa tiêu chí, Smart Budget/Bundle |
| STS AI PC & Device Advisor | Customer | Duyệt sản phẩm và SKU hiện có từ API, chuyển sang catalog | PC Builder, Compatibility Checker, Visual Search, Device Match |
| STS AI Demand & Inventory Intelligence | Admin | Forecast, replenishment preview/approval, simulator, quality center, monitoring | Đánh giá tích hợp SQL Server, tối ưu nhập hàng liên nhà cung cấp, dự báo chất lượng thực tế |
| STS AI Customer & Risk Intelligence | Admin | Điểm truy cập đến đơn hàng hiện hữu để xem xét thủ công | Churn, fraud, warranty ML, sentiment classifier |
| STS AI Business Copilot | Admin | Liên kết đến báo cáo kinh doanh đang có API | LLM hỏi đáp báo cáo, dynamic pricing, content assistant |

## Nguyên tắc thiết kế
1. Grouping theo chức năng trong React; model, quyền truy cập và endpoint chuyên trách vẫn tách biệt.
2. Chức năng chưa có implementation chỉ có mô tả và link đến trang hoạt động, **không có nút thực thi AI giả**.
3. Xử lý gọi dữ liệu, dự báo, phê duyệt và báo cáo tiếp tục sử dụng API có phân quyền hiện hữu.
4. Mỗi yêu cầu AI mới cần dữ liệu đầu vào, test, đánh giá và UX xử lý lỗi trước khi ghi 'hoàn thành'.
5. Không dùng dữ liệu giả (ví dụ KPI minh họa) để giả làm kết quả AI.

## Kiến trúc UI và ánh xạ route
- `/ai-tools`: customer AI hub (Shopping Assistant + PC & Device Advisor).
- `/assistant`: chat thật qua `/api/ai/chat`, có fallback catalog.
- `/admin`: sidebar `AI Nhu cầu & Kho` với 5 trang con ở **cùng một nhóm**, `AI Khách hàng & Rủi ro`, `AI Business Copilot`.
- Dashboard báo cáo vẫn là `Admin → Báo cáo kinh doanh` và không được đổi tên thành kết quả AI.

## Trạng thái kiểm thử
- Python AI regression: chạy lại trong phiên nâng cấp, 39/39 PASS.
- Static contract analytics: 6/6 PASS.
- TSX parser từ TypeScript: 0 parse diagnostics.
- Build React: NOT RUN thành công; `npm install --offline` không tìm được `@types/node` trong cache; cần `npm install` có Internet, `npm run build`.
- ASP.NET Core + SQL Server + E2E: NOT RUN vì môi trường thiếu .NET SDK/SQL Server.

## Đề xuất nghiệm thu tiếp theo
A. Build frontend và backend bằng SDK đầy đủ. B. Kiểm thử SQL Server/API, CORS, JWT, timeout AI. C. Xây RAG/vector search hoặc PC compatibility thực tế *chỉ khi* hạ tầng ổn định. D. Bổ sung UML use-case/sequence bám chính xác implementation.
