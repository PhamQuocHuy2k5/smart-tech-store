# STS V1.9 — Danh mục thiết bị thật và ảnh tham chiếu

Đây là **17 mẫu thiết bị có thật**, không phải SKU đã xác thực của cửa hàng. Ảnh dẫn qua Wikimedia Commons Special:Redirect/file và **cần Internet** để hiện trên trình duyệt. URL nguồn ảnh có thể thay đổi hoặc bị chặn. Không sao chép ảnh hãng khi chưa được cấp phép.

Giá, giá vốn, tồn kho **không được giả lập**: seed đặt giá 0 và tồn kho 0, nút mua bị khóa đến khi quản trị viên xác nhận. Không sử dụng để quảng cáo hàng đang có hoặc bán hàng khi chưa nhập đúng thông tin.

## Danh sách hình ảnh và nguồn ghi công

| Thiết bị | Tệp nguồn Wikimedia Commons |
|---|---|
| Apple MacBook Air M2 13-inch (Midnight) | [Wikimedia Commons: M2 Macbook Air Midnight model - 1.jpg](https://commons.wikimedia.org/wiki/File:M2_Macbook_Air_Midnight_model_-_1.jpg) |
| Apple MacBook Air M2 13-inch (Starlight) | [Wikimedia Commons: M2 Macbook Air Starlight model.jpg](https://commons.wikimedia.org/wiki/File:M2_Macbook_Air_Starlight_model.jpg) |
| Dell XPS 13 9350 | [Wikimedia Commons: Dell XPS 13 9350.jpg](https://commons.wikimedia.org/wiki/File:Dell_XPS_13_9350.jpg) |
| Lenovo ThinkPad X1 Carbon Gen 7 | [Wikimedia Commons: ThinkPad X1 Carbon gen7 (0).jpg](https://commons.wikimedia.org/wiki/File:ThinkPad_X1_Carbon_gen7_%280%29.jpg) |
| Apple MacBook Air 15-inch | [Wikimedia Commons: Macbook Air 15 inch - 1.jpg](https://commons.wikimedia.org/wiki/File:Macbook_Air_15_inch_-_1.jpg) |
| Apple iPhone 15 | [Wikimedia Commons: Apple iPhone 15.jpg](https://commons.wikimedia.org/wiki/File:Apple_iPhone_15.jpg) |
| Apple iPhone 15 Pink | [Wikimedia Commons: Apple iPhone 15 Pink (November 1, 2024).jpg](https://commons.wikimedia.org/wiki/File:Apple_iPhone_15_Pink_%28November_1%2C_2024%29.jpg) |
| Samsung Galaxy S24 | [Wikimedia Commons: Samsung Galaxy S24.jpg](https://commons.wikimedia.org/wiki/File:Samsung_Galaxy_S24.jpg) |
| Samsung Galaxy S24 Ultra | [Wikimedia Commons: Samsung Galaxy S24 Ultra.jpg](https://commons.wikimedia.org/wiki/File:Samsung_Galaxy_S24_Ultra.jpg) |
| Samsung Galaxy S23 | [Wikimedia Commons: Samsung Galaxy S23 Series.jpg](https://commons.wikimedia.org/wiki/File:Samsung_Galaxy_S23_Series.jpg) |
| Logitech MX Master 3S | [Wikimedia Commons: Logitech MX Master 3S HS09.jpg](https://commons.wikimedia.org/wiki/File:Logitech_MX_Master_3S_HS09.jpg) |
| Logitech G502 HERO | [Wikimedia Commons: Logitech G502 Hero.jpg](https://commons.wikimedia.org/wiki/File:Logitech_G502_Hero.jpg) |
| Apple AirPods Pro (2nd generation) | [Wikimedia Commons: AirPods Pro (2nd generation).jpg](https://commons.wikimedia.org/wiki/File:AirPods_Pro_%282nd_generation%29.jpg) |
| Sony PlayStation 5 | [Wikimedia Commons: Playstation 5.jpg](https://commons.wikimedia.org/wiki/File:Playstation_5.jpg) |
| Nintendo Switch OLED | [Wikimedia Commons: Nintendo Switch OLED Model.jpg](https://commons.wikimedia.org/wiki/File:Nintendo_Switch_OLED_Model.jpg) |
| Valve Steam Deck | [Wikimedia Commons: Steam Deck (front).jpg](https://commons.wikimedia.org/wiki/File:Steam_Deck_%28front%29.jpg) |
| Apple iPad Pro 12.9-inch (2020) | [Wikimedia Commons: 12.9-inch iPad Pro (2020).jpg](https://commons.wikimedia.org/wiki/File:12.9-inch_iPad_Pro_%282020%29.jpg) |

Mỗi trang nguồn có tác giả và giấy phép riêng (thường Creative Commons). Phải mở từng trang để kiểm tra **tác giả, giấy phép, yêu cầu ghi công và quyền sử dụng** trước khi phát hành thương mại. Không được ngầm hiểu ảnh do Apple/Samsung cung cấp hoặc ảnh render chính thức.

## Cách nạp vào SQL Server

Khi chạy Development với tham số `-DemoData`, seed sẽ bổ sung các sản phẩm thực chưa tồn tại theo `Slug`, không xóa đơn, không ghi đè sản phẩm hoặc tồn kho. Nếu DB đã tồn tại, danh mục cũ được giữ nguyên.

Sau khi tạo Admin, mở **Admin → Sản phẩm → Xác nhận giá** để cập nhật giá bán và giá vốn ĐÃ ĐƯỢC XÁC THỰC. Hoặc dùng API bảo vệ `PUT /api/admin/variants/{id}/pricing`, ví dụ body `{"price":15990000,"cost":14000000}` (chỉ là **cấu trúc ví dụ**, KHÔNG phải giá thật), sau đó nhập kho qua Admin → Kho hàng và xác thực hàng thực.

## Kiểm tra chất lượng

- Không xác nhận ảnh thực sự tải trên máy Windows trước khi có HTTP test ngoài mạng.
- Không xác nhận model/cấu hình chi tiết theo serial vì từng biến thể khác nhau.
- Không có chứng cứ cho giá bán/cost/stock thực tế nên chúng không được đưa vào seed.
- Nếu ảnh Commons bị lỗi, UI hiển thị thông báo ảnh không khả dụng, không tự thay ảnh thiết bị khác.
