# STS V2.0 – Catalog 250 mẫu & minh họa sản phẩm

- 250 tên mẫu thiết bị để nhân viên kiểm duyệt (không xác nhận sẵn hàng hoặc SKU thương mại cụ thể).
- 17 tham chiếu ảnh thiết bị từ Wikimedia Commons thuộc V1.9 (chưa kiểm thử từng URL; cần kiểm giấy phép và ghi công ở `docs/REAL_PRODUCT_IMAGES.md`).
- 233 mẫu mới sử dụng ảnh minh họa nhóm thiết bị **có nhãn “Hình minh họa”**, KHÔNG phải ảnh chụp chính xác mẫu máy.
- Tất cả sản phẩm nạp vào Development ở trạng thái **giá = 0, tồn = 0**, chưa mở bán. Không bịa giá, chi phí, doanh số.
- Dữ liệu danh mục có thể xem ở `docs/PRODUCT_CATALOG_250.json` và mã seed ở `backend/SmartTech.Api/RealCatalogSeed.cs`.
- Script khởi động `CHAY_SMART_TECH_STORE.ps1 -SqlServer "LAPTOP-FGT2G759\SQLEXPRESS" -DemoData` sẽ nạp thêm nếu Backend có kết nối SQL thành công. Chạy lại không nhân đôi sản phẩm theo slug.
- Nếu dùng database có trước V1.9, ảnh và trạng thái cũ của sản phẩm trùng slug sẽ được giữ nguyên.
- Vẫn phải nghiệm thu: C# build, React build, SQL Server, image HTTP, dữ liệu SKU, mô hình AI và nghiệp vụ mua hàng trên máy Windows.
- Khi có quyền sử dụng ảnh chụp chính xác cho từng sản phẩm, cập nhật ImageUrl trong Admin; lưu nguồn, tác giả, giấy phép vào sổ quản trị tài sản truyền thông. Không nên lấy ảnh/giá từ CellphoneS và Thế Giới Di Động mà không xin phép.
