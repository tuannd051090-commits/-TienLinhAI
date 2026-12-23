# Hệ thiết kế Tiên Linh AI

## Ảnh chuẩn
Hai ảnh 1672 × 941 gồm 3 cửa sổ độc lập mỗi ảnh. Mỗi cửa sổ có cùng kiểu khung. Ảnh mô tả **trạng thái lý tưởng**; không phải ảnh sản phẩm đã build. Các ví dụ lịch có thể không đúng thứ/ngày; lịch thật lấy theo ngày đã chọn của hệ thống.
| Ảnh | Trái | Giữa | Phải |
|---|---|---|---|
| 01 | Linh Lịch | Việc hôm nay | Đả tọa tập trung |
| 02 | Linh Chung | Ghi chú | Nhật ký tu luyện |

Khung tham chiếu trên ảnh xấp xỉ x=50–566, x=592–1081, x=1113–1623, y=148–813; chỉ dùng để xem tỷ lệ hình, không áp dụng cứng tọa độ ảnh vào ứng dụng.

## Ngôn ngữ thiết kế
- Ấm áp, tu tiên chibi, thanh lịch, nhẹ. Nền panel tím than với lớp tím lavender nhẹ; nền giữ đủ tối để chữ trắng ngà rõ trên mọi wallpaper.
- Viền vàng mỏng, bo 22 DIP, ánh sáng ngoại vi rất nhẹ. Họa tiết mây và hoa đào dùng vector/asset tĩnh, ở góc, không chồng hit-test lên input.
- Hoa sen tông hồng/tím/vàng ở cạnh trái tiêu đề. Tiêu đề 24 DIP semibold; chữ chính 15–16 DIP, phụ 12–13 DIP; đồng hồ 48–52 DIP; Segoe UI dự phòng. Tiếng Việt hiển thị đúng dấu.
- Nút chính tím lavender gradient, viền vàng, chữ sáng. Nút phụ tím phẳng/viền lavender, trạng thái hover/pressed/disabled rõ. Nút đóng/thu nhỏ có vùng bấm đủ rộng và tooltip. Không phụ thuộc chỉ vào màu.
- Nội dung card tối hơn hoặc sáng hơn nền một mức; viền nhẹ; khoảng cách nhất quán. Checkbox có dấu tích rõ, toggle hiện trạng thái thật. Focus ring vàng nhạt.
- Ornament rải vừa phải, không biến UI thành game HUD rực rỡ. Tránh hiệu ứng sáng liên tục.

## Bố cục tham khảo theo DIP, không phải px screenshot
- Rộng chuẩn 400, min width 320, max tùy view; cao nội dung tự điều chỉnh; header 56, padding 20, nhịp 8–12, hàng interactive cao tối thiểu 40; nút chính 44–48. Hạn chế chiều cao để vẫn dùng được ở 720p và DPI lớn.
- Khung: header trái logo hoa sen + tiêu đề / phải controls, content scroll khi cần, divider hoa sen tùy view, footer CTA. Ngày/thời gian nằm kèm header hoặc subheader; tránh chèn chữ vào title bị cắt.
- Chỉ dùng một cửa sổ nổi cho từng view. Có entry point chung từ menu Thanh Y, nhớ vị trí cửa sổ theo monitor và reset vị trí nếu màn hình đã tháo.
- Trạng thái nền đặc hỗ trợ Windows 10, high contrast, "giảm hiệu ứng"; decorations không bắt chuột; vùng cửa sổ UI vẫn tương tác bình thường.

## Chi tiết từng bảng
**Linh Lịch:** tuần 7 ô cùng chiều rộng, ngày chọn glow vàng tím; list hàng giờ | nội dung; footer + Thêm lịch. Dialog form đơn giản.  
**Việc hôm nay:** summary x/y, tiến độ, hàng checkbox, tag ưu tiên cuối hàng, footer + Thêm việc.  
**Đả tọa:** tab 2 lựa chọn, vòng timer và lotus trung tâm, chibi đả tọa ở phía dưới; 2 chọn thời lượng, CTA Bắt đầu/Tạm dừng/Tiếp tục.  
**Linh Chung:** hàng biểu tượng chuông + 07:00 + tên + nút bật; recurrence pill nhỏ; footer + Báo thức.  
**Ghi chú:** tiêu đề note / ghim / bút sửa, editor vùng rộng, footer lưu hoặc trạng thái đã lưu; điều hướng ghi chú không làm mất bản nháp.  
**Nhật ký:** 3 chỉ số dễ đọc, chibi nhỏ (nếu có đủ chỗ), biểu đồ 7 ngày có tooltip giá trị/đơn vị, lịch sử; dữ liệu rỗng hiển thị trung thực.

## Lời thoại ví dụ
Chỉ dùng khi có sự kiện phù hợp: “Đạo hữu đang làm việc à? Cố lên nhé!”, “Thanh Y sẽ giữ yên lặng để đạo hữu tập trung.”, “Đến giờ giãn gân cốt rồi đó!”, “Hoan hô! Đạo hữu thật lợi hại!”. Không dùng hứa hẹn/khẳng định nhận biết học tập tự động.

## Giá trị triển khai
Xem design-tokens JSON. Đây là các token **ước lượng theo ảnh mẫu**, có thể tinh chỉnh khi đối chiếu native. Không cần tái tạo chính xác màu pixel vì ảnh có ánh sáng và nền khác nhau; ưu tiên nhận diện thương hiệu và tương phản. Không dùng 2 PNG làm nền cố định hoặc phần đồ họa chứa text. Mọi text/số liệu phải là dữ liệu thật, có thể thay đổi và dịch.
