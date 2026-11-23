# Hướng dựng UML bám source

Giảng viên chuyên UML: mỗi sơ đồ phải khớp mã nguồn. Source này mới là bản bước đầu, UML cuối cùng cần cập nhật sau khi triển khai đầy đủ.

| Mã UC | Actor | Ý nghĩa | Endpoint | Domain |
|---|---|---|---|---|
| UC-01 | Customer | Đăng ký/đăng nhập | POST /api/auth/register, /login | AppUser |
| UC-02 | Customer | Xem/chọn biến thể sản phẩm | GET /api/products | Product, ProductVariant |
| UC-03 | Customer | Quản lý giỏ | /api/cart/* | CartItem |
| UC-04 | Customer | Đặt hàng COD | POST /api/orders | Order, OrderItem, InventoryBalance |
| UC-05 | Admin | Xử lý vòng đời đơn | POST /api/admin/orders/{id}/status | Order, StockMovement |
| UC-06 | Admin | Nhận hàng vào kho | POST /api/admin/inventory/{variantId}/receive | InventoryBalance, StockMovement |
| UC-07 | Admin | Phân tích kinh doanh | GET /api/admin/dashboard | Order, OrderItem |
| UC-08 | Admin | Chạy dự báo nhu cầu | POST /api/admin/forecast/run | ForecastRun, DemandForecast |
| UC-09 | Admin | Duyệt đề xuất nhập | POST /api/admin/replenishment/{id}/approve | ReplenishmentSuggestion |
| UC-10 | Customer | Hỏi thông tin danh mục | POST /api/ai/chat | Product (rule based, chưa LLM) |

## Activity flow UC-04

Khách đăng nhập → thêm SKU vào giỏ → điền địa chỉ → chọn COD → API xác thực → mở transaction Serializable → đọc giỏ → kiểm tra `Available = OnHand-Reserved` → tạo order + items → giữ kho → xóa giỏ → tạo notification → commit → trả order ID. Thiếu kho/giỏ trống → rollback và trả lỗi.

## Sequence flow UC-08

Admin UI → ASP.NET /forecast/run → SQL DailySales → FastAPI /internal/forecast/run (X-Internal-Key) → aggregation + backtesting → RandomForest+moving-average → metrics+predictions → ASP.NET lưu ForecastRun/Forecasts/Replenishments → UI GET latest. FastAPI lỗi hoặc dữ liệu thiếu → trả lỗi, không ghi forecast giả.

## State machine Order (phiên bản hiện thực trong code)

- `AwaitingConfirmation` → `Processing` hoặc `Cancelled`
- `Processing` → `Shipped` hoặc `Cancelled`
- `Shipped` → `Completed`

`Cancelled` và `Completed` kết thúc trong MVP. `Shipped` trừ kho một lần, `Completed` tạo bản ghi DailySales và Warranty. Chưa có payment sandbox/return/refund.

## UML phân tích nâng cao cần có sau khi hoàn thiện

Use Case với boundary và actor; Sequence với `alt`/`opt`/`loop`; Activity với guard và rollback; Class với multiplicity, aggregate root; State Order/Payment/Warranty; Component và Deployment; ERD (ERD không phải Class Diagram); ma trận truy vết FR→UC→SD→Class→API→TC.
