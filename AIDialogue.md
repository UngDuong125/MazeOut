# Nhật ký làm việc với AI

| Việc | Công cụ | AI làm gì | Bạn phải sửa gì |
|--------------------|--------|-------------------------------------------------------------|-----------------------------------------------------------------------------|
| Sinh level | Claude | Tạo file JSON cho level 1 tới level 5 (kích thước bảng 3x3 → 10x10, 3 → 18 mũi tên) | Sửa lại level 1 để giảm độ khó (đổi các mũi tên thành đường thẳng, 3 mũi tên song song) |
| Tạo prefab cho mũi tên | Claude | Viết script Editor `ArrowPrefabBuilder` để tạo prefab mũi tên | Chỉnh lại màu, kích thước và độ dày của mũi tên cho khớp với bảng |
| Logic game | Claude | Viết `ArrowGame`: kiểm tra đường đi của mũi tên, chặn khi có mũi tên khác, trừ mạng, chuyển màn, lưu tiến trình | Chạy thử từng màn, kiểm tra các trường hợp mũi tên cong và chỉnh lại các thông số (số mạng, độ trễ chuyển màn) |
| Hiển thị mũi tên và bảng | Claude | Viết `ArrowView`, `ArrowBoardView` (vẽ thân mũi tên, animation bay ra, rung khi bị chặn) | Test trên màn hình thực tế, chỉnh tốc độ và hiệu ứng |
| Giao diện (HUD) | Claude | Viết `GameHUD`: hiển thị số màn, số mạng, nút Chơi lại, bảng Game Over | Chỉnh lại màu sắc và bố cục cho dễ nhìn |
| Soạn README | Claude | Gợi ý bố cục và chỉnh câu chữ | Tự viết nội dung trả lời, kiểm tra lại số liệu các màn |


