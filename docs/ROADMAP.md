# Kế hoạch hoàn thiện từ source ban đầu

| Sprint | Đầu việc | Điều kiện hoàn thành |
|---|---|---|
| 1 | Build trên Windows, kiểm tra NuGet/npm/pip, tạo migration EF, viết unit+integration test | `dotnet test`, `npm run build`, `pytest` xanh |
| 2 | CRUD sản phẩm/SKU, ảnh thật, upload, tìm kiếm và bộ lọc, audit logs | Admin CRUD và tồn kho không lệch |
| 3 | Payment sandbox, webhook signature, idempotency, hoàn tiền/hủy COD | Không trùng đơn và trừ hàng 1 lần |
| 4 | Nhà cung cấp, purchase orders, xuất/nhập kho, lead time, hàng đang về | Đề xuất số lượng nhập đúng công thức và đối soát |
| 5 | AI training riêng, import dữ liệu lịch sử có provenance, baseline/RandomForest/LightGBM, MAE RMSE WAPE | Có tập test theo thời gian, reproducible artifacts |
| 6 | Dashboard báo cáo nhiều biểu đồ, Excel biểu đồ/định dạng đầy đủ, lọc thời gian | Xuất dữ liệu khớp KPI cùng thời điểm |
| 7 | Nhắc giỏ hàng theo opt-in, outbox, email SMTP, mẫu bảo hành, liên kết Zalo OA hợp lệ | Tin gửi thật, không spam, có unsubscribe |
| 8 | LLM grounded retrieval, kiểm chứng giá/tồn, handoff nhân viên, đo accuracy | Không bịa giá/tồn, có bộ QA thử |
| 9 | Ảnh tìm sản phẩm qua embeddings, đánh giá Recall@5; collector API nguồn có phép; recommender | Có phép sử dụng nguồn và test khoa học |
| 10 | Kiểm thử security, responsive, UML/ERD, báo cáo và demo | Đóng gói ZIP, chứng cứ kiểm thử |

## Công thức nhập kho cần nâng cấp

`reorder_qty = max(0, forecast_demand_during_lead_time + safety_stock - on_hand + reserved - confirmed_inbound)`.

Phải chống âm, xử lý thời gian nhập hàng và phân biệt hàng đang về đã xác nhận với phiếu đề xuất. Đề xuất không được tự động tăng kho.

## Chính sách dữ liệu

- Dữ liệu thương mại điện tử bên ngoài: API hoặc dữ liệu được cấp phép. Không tự giả mạo nguồn.
- Dữ liệu tổng hợp cần trường `data_origin=synthetic` và cô lập khỏi báo cáo bán hàng thật.
- Dự báo có `model_version`, `training_cutoff`, `test_period`, mã dữ liệu, độ trễ và cảnh báo hết hàng.
