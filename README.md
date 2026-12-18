# AoE Tips Mod

Mod cho **Age of Empires: Rise of Rome HD (bản XArena)**. Mod hiện gợi ý ngay trong trận, ở một góc màn hình:

- Dân tộc bạn đang chơi (mod tự nhận ra), đặc điểm và điểm yếu của dân đó
- Quân nên đánh ở **đời hiện tại** (tên quân theo cách gọi của cộng đồng: cung R, sọc đơn, Y, phù thủy...)
- Nên nâng cấp gì, ở nhà nào (BM, BC, BS, BP...). Nâng cấp đã nghiên cứu tự biến mất
- **Đối thủ** là dân gì và cách đánh với họ
- Mẹo riêng khi chơi **bản đồ nước** (đảo, ven biển, Địa Trung Hải...)
- Tips tiếng Việt theo luật **D3KT** (Đời 3 Không Thành) chuẩn Việt Nam, lấy từ bài chia sẻ của cộng đồng (ego-play, GameTV, aoe.vn, xArena...), 3 cấp độ: **Người mới** (chia dân từng bước, ghi rõ nhà ra quân), **Cơ bản** (bài ép đời, quân và nâng cấp từng đời), **Nâng cao** (mốc giờ ép đời, tranh đồ ăn, chiến thuật và khắc chế)
- Nội dung tips bằng **tiếng Việt hoặc tiếng Anh**; bộ cài cũng có giao diện tiếng Anh
- Nội dung lấy chủ yếu từ [ego-play.com](https://ego-play.com) và cây công nghệ của bản HD
- Tự bật F4 và F11 của game khi vào trận
- Chọn **chế độ cửa sổ** cho game: cửa sổ vừa màn hình hoặc toàn màn hình không viền, phóng to hình game mà **không đổi độ phân giải của máy**
- Tùy chỉnh font, cỡ chữ, màu, vị trí, phím tắt, tự ẩn sau N phút, có khung xem trước. Mỗi tính năng đều bật/tắt được. Lưu khi game đang mở thì mod áp dụng ngay.

Tips chỉ hiện trong trận.

## Tải về

[![Tải AoE-Tips-Mod-Setup.exe](https://img.shields.io/badge/T%E1%BA%A3i%20v%E1%BB%81-AoE--Tips--Mod--Setup.exe-dea94c?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/pytago02/aoe-tips/releases/latest/download/AoE-Tips-Mod-Setup.exe)

**[⬇ Tải AoE-Tips-Mod-Setup.exe (bản mới nhất)](https://github.com/pytago02/aoe-tips/releases/latest/download/AoE-Tips-Mod-Setup.exe)**. Các bản cũ có ở trang [Releases](https://github.com/pytago02/aoe-tips/releases).

## Cài đặt

1. Chạy `AoE-Tips-Mod-Setup.exe`, rồi chọn **Yes** khi Windows hỏi quyền Administrator.
   Nếu SmartScreen chặn, bấm **More info**, rồi **Run anyway** (file chưa có chữ ký số).
2. Kiểm tra ô *Thư mục game*. Bộ cài tự tìm thư mục (qua registry, game đang chạy và các đường dẫn XArena thường gặp); nếu sai, bấm **Chọn...** và chọn thư mục AoE-HD (thư mục có `EMPIRESX.EXE`). Chọn nhầm thư mục `data`, `XArena` hay file `EMPIRESX.EXE` cũng được, bộ cài tự chuyển về đúng thư mục game.
3. Bấm **CÀI MOD**, rồi mở game và vào trận.

Muốn gỡ mod: thoát game, chạy lại bộ cài và bấm **Gỡ mod**.

Bộ cài có giao diện kiểu Windows 11, tự theo chế độ sáng/tối và màu nhấn của Windows.

| Trang Cài mod | Trang Tùy chỉnh |
|---|---|
| ![Bộ cài - trang Cài mod](docs/images/installer-install.png) | ![Bộ cài - trang Tùy chỉnh](docs/images/installer-settings.png) |
| **Trang Tính năng** | **Trang Hướng dẫn** |
| ![Bộ cài - trang Tính năng](docs/images/installer-features.png) | ![Bộ cài - trang Hướng dẫn](docs/images/installer-guide.png) |

Trang **Tùy chỉnh** gồm:

| Nhóm | Tùy chọn |
|---|---|
| Cấp độ hướng dẫn | Người mới · Cơ bản · Nâng cao |
| Chữ | Font, cỡ chữ (tự động hoặc 9–24 px), độ rộng khung, chữ đậm, viền đen |
| Màu chữ | Bảng màu dựng sẵn, hoặc tự chọn màu cho từng loại dòng |
| Hiển thị | Góc màn hình, tự ẩn sau N phút, ẩn/hiện dòng đặc điểm và dòng nâng cấp |
| Phím game | Tự bật F4 / F11 khi vào trận |
| Cửa sổ game | Toàn màn hình (đổi độ phân giải) · Cửa sổ nhỏ (bằng game) · Cửa sổ vừa màn hình · Toàn màn hình không viền; giữ tỉ lệ khung hình. Hai chế độ cuối kéo giãn hình game mà không đổi độ phân giải của máy. Ghi vào `ddraw.ini` của cnc-ddraw có sẵn trong bản XArena; Alt+Enter trong game chuyển cửa sổ ↔ không viền |

Trang **Tính năng** (mỗi mục đều bật/tắt được):

| Tính năng | Mô tả |
|---|---|
| Chỉ hiện đời hiện tại | Đang Đời 3 thì chỉ hiện mục Đời 3; chưa tới đời có tips thì hiện mục sắp tới |
| Ẩn nâng cấp đã làm | Mod đọc cây công nghệ trong game, nâng cấp đã nghiên cứu thì bỏ khỏi dòng nâng cấp |
| Thông tin đối thủ | Tên, dân tộc của từng đối thủ và cách đánh với dân đó |
| Mẹo bản đồ nước | Mục "Bản đồ nước" chỉ hiện khi bản đồ có nhiều nước |
| Ngôn ngữ của tips | Tiếng Việt hoặc English |
| Phím tắt | Chọn phím cho từng việc trong F1, F2, F6–F9, F12 |

Trang **Cài mod** còn có các nút mở thư mục game, sửa nội dung tips bằng Notepad, xem log của mod và kiểm tra bản mới. Bộ cài tự hỏi GitHub khi mở xem có bản mới không (tắt được). Ô **Tiếng Việt | English** ở góc dưới bên trái đổi ngôn ngữ giao diện.

## Phím tắt trong trận (mặc định, đổi được ở trang Tính năng)

| Phím | Chức năng |
|---|---|
| F7 | Ẩn / hiện tips |
| F9 | Đổi góc hiển thị |
| Shift+F9 | Đổi cấp độ hướng dẫn |
| F8 / Shift+F8 | Xem tips dân tộc khác |
| F6 | Về tips dân tộc của bạn |

Phím Shift dùng chung với phím Đổi góc và phím Dân khác, kể cả khi bạn đổi sang phím khác.

## Cách hoạt động

`mod/aoetips.c` được biên dịch thành `dsound.dll` (proxy DLL) và thay file `data\dsound.dll` của game. File gốc được đổi tên thành `dsound_o.dll`, và mọi hàm DirectSound đều được chuyển tiếp sang nó. Mod hook `DirectDrawCreate` để vẽ chữ thẳng lên primary surface, nhờ đó chữ là một phần khung hình của game. Mod đọc từ bộ nhớ của `EMPIRESX.EXE`: màn hình hiện tại, dân tộc, đời, loại bản đồ, ngoại giao (để biết đối thủ) và trạng thái nghiên cứu công nghệ.

| Thư mục | Nội dung |
|---|---|
| `mod/` | Mã nguồn mod; nội dung tips 3 cấp độ tiếng Việt (`aoe_tips_nguoimoi.txt`, `aoe_tips.txt`, `aoe_tips_nangcao.txt`) và tiếng Anh (`aoe_tips_en_beginner.txt`, `aoe_tips_en.txt`, `aoe_tips_en_advanced.txt`); cách đánh từng dân khi là đối thủ (`aoe_tips_doithu.txt`, `aoe_tips_en_enemy.txt`); các script cài/cập nhật dùng khi phát triển |
| `installer/` | Bộ cài giao diện (WinForms, C# 5): `Installer.cs` (cài/gỡ, hướng dẫn, kiểm tra bản mới), `Settings.cs` (trang tùy chỉnh và tính năng), `Fluent.cs` (các điều khiển tự vẽ kiểu Windows 11) |
| `tools/reh.py` | Script hỗ trợ dịch ngược `EMPIRESX.EXE` (pefile + capstone) |

Mod đọc cài đặt từ `aoe_tips.ini` trong thư mục game, và tự nạp lại khi file này hoặc file tips thay đổi.

Trong file tips, mục `## Đời N:` / `## Age N:` được lọc theo đời hiện tại, mục `## Bản đồ nước:` / `## Water map:` chỉ hiện trên bản đồ nước, và dòng bắt đầu bằng `Nâng cấp` / `Upgrades` được lọc bỏ nâng cấp đã nghiên cứu.

## Biên dịch

Biên dịch mod (cần [zig](https://ziglang.org/), ví dụ `pip install ziglang`):

```
cd mod
python -m ziglang cc -target x86-windows-gnu -shared -O2 -s -o dsound.dll aoetips.c dsound.def -lgdi32 -luser32 -lkernel32
```

Biên dịch bộ cài (dùng `csc.exe` có sẵn trong .NET Framework 4). Script tự chép `mod\dsound.dll` và các file tips vào để nhúng:

```
powershell -ExecutionPolicy Bypass -File installer\build.ps1
```
