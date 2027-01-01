# AoE Tips Mod

Mod cho **Age of Empires: Rise of Rome HD (bản XArena)**. Mod hiện gợi ý ngay trong trận, ở một góc màn hình:

- Dân tộc bạn đang chơi (mod tự nhận ra), **điểm mạnh và điểm yếu** của dân đó
- Quân nên đánh ở **đời hiện tại** (tên quân theo cách gọi của cộng đồng: cung R, sọc đơn, Y, phù thủy...)
- Nên nâng cấp gì, ở nhà nào (BM, BC, BS, BP...). Nâng cấp đã nghiên cứu tự biến mất
- **Đối thủ** là dân gì và cách đánh với họ
- Mẹo riêng khi chơi **bản đồ nước** (đảo, ven biển, Địa Trung Hải...)
- Hai bộ hướng dẫn: theo luật **D3KT** (Đời 3 KHÔNG Thành) chuẩn Việt Nam, lấy từ bài chia sẻ của cộng đồng (ego-play, GameTV, aoe.vn, xArena...), hoặc theo **luật tự do** (có thành, chòi). Bật/tắt luật D3KT ở trang Tính năng, mặc định là bật. Mỗi bộ có 3 mức: **Chi tiết** (mạnh/yếu, quân Đời 3-4 và vì sao, nâng cấp, cách khắc chế; bộ D3KT có thêm chia dân), **Trung bình** (mạnh/yếu, quân Đời 3-4, nâng cấp chính, một mẹo), **Tóm tắt** (mạnh/yếu và quân Đời 3-4, mỗi thứ một dòng). Bản tiếng Anh cùng nội dung với bản tiếng Việt
- Nội dung tips bằng **tiếng Việt hoặc tiếng Anh**; bộ cài cũng có giao diện tiếng Anh
- Nội dung lấy chủ yếu từ [ego-play.com](https://ego-play.com) và cây công nghệ của bản HD
- Tự bật F4 và F11 của game khi vào trận
- **Sửa lỗi mất click chuột phải**: click phải nhanh liên tục, hoặc vừa rê chuột vừa click (đi quân, cắm cờ), KHÔNG còn bị game bỏ lệnh
- Chọn **chế độ cửa sổ** cho game: cửa sổ vừa màn hình hoặc toàn màn hình KHÔNG viền, phóng to hình game mà **KHÔNG đổi độ phân giải của máy**; chọn **độ phân giải của game** (1366×768, 1600×900, 1920×1080)
- Tùy chỉnh font, cỡ chữ, màu, vị trí, phím tắt, tự ẩn sau N phút, có khung xem trước. Mỗi tính năng đều bật/tắt được. Lưu khi game đang mở thì mod áp dụng ngay.

Tips chỉ hiện trong trận.

## Tải về

[![Tải AoE-Tips-Mod-Setup-v1.5.3.exe](https://img.shields.io/badge/T%E1%BA%A3i%20v%E1%BB%81-AoE--Tips--Mod--Setup--v1.5.3.exe-dea94c?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/pytago02/aoe-tips/releases/download/v1.5.3/AoE-Tips-Mod-Setup-v1.5.3.exe)

**[⬇ Tải AoE-Tips-Mod-Setup-v1.5.3.exe (bản mới nhất)](https://github.com/pytago02/aoe-tips/releases/download/v1.5.3/AoE-Tips-Mod-Setup-v1.5.3.exe)**. Các bản cũ có ở trang [Releases](https://github.com/pytago02/aoe-tips/releases).

## Cài đặt

1. Chạy `AoE-Tips-Mod-Setup-v1.5.3.exe`, rồi chọn **Yes** khi Windows hỏi quyền Administrator.
   Nếu SmartScreen chặn, bấm **More info**, rồi **Run anyway** (file chưa có chữ ký số).
2. Kiểm tra ô *Thư mục game*. Bộ cài tự tìm thư mục (qua registry, game đang chạy và các đường dẫn XArena thường gặp); nếu sai, bấm **Chọn...** và chọn thư mục AoE-HD (thư mục có `EMPIRESX.EXE`). Chọn nhầm thư mục `data`, `XArena` hay file `EMPIRESX.EXE` cũng được, bộ cài tự chuyển về đúng thư mục game.
3. Bấm **Cài đặt** (đã cài bản cũ thì nút này là **Cập nhật**), rồi bấm **Mở game** ở cột trái (hoặc mở game như bình thường) và vào trận.

Muốn gỡ mod: thoát game, chạy lại bộ cài và bấm **Gỡ mod**.

Bộ cài có giao diện kiểu Windows 11, tự theo chế độ sáng/tối và màu nhấn của Windows.

| Trang Cài mod | Trang Tùy chỉnh |
|---|---|
| ![Bộ cài - trang Cài mod](docs/images/installer-install.png) | ![Bộ cài - trang Tùy chỉnh](docs/images/installer-settings.png) |
| **Trang Tính năng** | **Trang Thống kê** (số liệu mẫu) |
| ![Bộ cài - trang Tính năng](docs/images/installer-features.png) | ![Bộ cài - trang Thống kê](docs/images/installer-stats.png) |
| **Trang Hướng dẫn** | **Popup khi có bản mới** |
| ![Bộ cài - trang Hướng dẫn](docs/images/installer-guide.png) | ![Popup báo có bản cập nhật](docs/images/installer-update.png) |

Trang **Tùy chỉnh** gồm:

| Nhóm | Tùy chọn |
|---|---|
| Mức hướng dẫn | Chi tiết · Trung bình · Tóm tắt |
| Chữ | Font, cỡ chữ (tự động hoặc 9–24 px), độ rộng khung, chữ đậm, viền đen |
| Màu chữ | Bảng màu dựng sẵn, hoặc tự chọn màu cho từng loại dòng |
| Hiển thị | Góc màn hình, tự ẩn sau N phút, ẩn/hiện dòng điểm mạnh/yếu và dòng nâng cấp |
| Phím game | Tự bật F4 / F11 khi vào trận |
| Cửa sổ game | Toàn màn hình (đổi độ phân giải) · Cửa sổ nhỏ (bằng game) · Cửa sổ vừa màn hình · Toàn màn hình KHÔNG viền; giữ tỉ lệ khung hình. Hai chế độ cuối kéo giãn hình game mà KHÔNG đổi độ phân giải của máy. Ghi vào `ddraw.ini` của cnc-ddraw có sẵn trong bản XArena; Alt+Enter trong game chuyển cửa sổ ↔ KHÔNG viền. Độ phân giải của game: 1366×768 · 1600×900 · 1920×1080 (3 mức bản HD có; ghi vào khoá `Screen Size` trong `HKCU\Software\Microsoft\Games\Age of Empires\1.00`) |

Trang **Tính năng** (mỗi mục đều bật/tắt được):

| Tính năng | Mô tả |
|---|---|
| Chỉ hiện đời hiện tại | Đang Đời 3 thì chỉ hiện mục Đời 3; chưa tới đời có tips thì hiện mục sắp tới |
| Ẩn nâng cấp đã làm | Mod đọc cây công nghệ trong game, nâng cấp đã nghiên cứu thì bỏ khỏi dòng nâng cấp |
| Thông tin đối thủ | Tên, dân tộc của từng đối thủ và cách đánh với dân đó |
| Mẹo bản đồ nước | Mục "Bản đồ nước" chỉ hiện khi bản đồ có nhiều nước |
| Sửa lỗi mất click chuột phải | Click phải nhanh hoặc vừa rê chuột vừa click vẫn ra lệnh đủ (xem [Sửa lỗi click chuột phải](#sửa-lỗi-click-chuột-phải)) |
| Tắt phím F1 | Bấm nhầm F1 KHÔNG còn mở bảng trợ giúp của game (mặc định bật; `block_f1=0` để dùng lại F1) |
| Luật D3KT | Bật: hướng dẫn theo luật Đời 3 KHÔNG Thành (mặc định), và tự đặt trận **chơi offline** theo luật mỗi khi mở màn hình lập trận: Hill Country, Conquest, tài nguyên và đời bắt đầu Default, dân số 200 (game gốc là 250), KHÔNG lộ bản đồ, KHÔNG full công nghệ (vẫn chỉnh lại được; cỡ bản đồ để nguyên). Phòng chơi mạng XArena, Death Match và màn dựng sẵn thì mod KHÔNG đụng vào. Tắt: hướng dẫn theo luật tự do, game tự đặt như cũ |
| Ngôn ngữ của tips | Tiếng Việt hoặc English |
| Phím tắt | Chọn phím cho từng việc trong F1, F2, F6–F9, F12 |

Trang **Cài mod** còn có các nút mở thư mục game, sửa nội dung tips bằng Notepad, xem log của mod và kiểm tra bản mới. Bộ cài tự hỏi GitHub khi mở xem có bản mới KHÔNG (tắt được). Có bản mới thì hiện popup tóm tắt nội dung mới (lấy từ mô tả bản phát hành trên GitHub); bấm **Cập nhật ngay** là bộ cài tự tải bản mới, đối chiếu mã SHA-256 do GitHub công bố, mở bản mới và cài mod, giữ lại cài đặt của bạn (có từ v1.5.3). Ô **Tiếng Việt | English** ở góc dưới bên trái đổi ngôn ngữ giao diện.

## Phím tắt trong trận (mặc định, đổi được ở trang Tính năng)

| Phím | Chức năng |
|---|---|
| F7 | Ẩn / hiện tips |
| F9 | Đổi góc hiển thị |
| Shift+F9 | Đổi mức hướng dẫn (Chi tiết → Trung bình → Tóm tắt) |
| F8 / Shift+F8 | Xem tips dân tộc khác |
| F6 | Về tips dân tộc của bạn |

Phím Shift dùng chung với phím Đổi góc và phím Dân khác, kể cả khi bạn đổi sang phím khác.

## Cách hoạt động

`mod/aoetips.c` được biên dịch thành `dsound.dll` (proxy DLL) và thay file `data\dsound.dll` của game. File gốc được đổi tên thành `dsound_o.dll`, và mọi hàm DirectSound đều được chuyển tiếp sang nó. Mod hook `DirectDrawCreate` để vẽ chữ thẳng lên primary surface, nhờ đó chữ là một phần khung hình của game. Mod đọc từ bộ nhớ của `EMPIRESX.EXE`: màn hình hiện tại, dân tộc, đời, loại bản đồ, ngoại giao (để biết đối thủ) và trạng thái nghiên cứu công nghệ.

| Thư mục | Nội dung |
|---|---|
| `mod/` | Mã nguồn mod (`aoetips.c`, `dsound.def`) và các script cài/cập nhật dùng khi phát triển |
| `mod/<luật>/<ngôn ngữ>/` | Nội dung tips: 3 mức (Chi tiết, Trung bình, Tóm tắt) và file đối thủ. Luật: `d3kt` (Đời 3 KHÔNG Thành), `tudo` (luật tự do); ngôn ngữ: `vi`, `en`. Ví dụ `mod/d3kt/vi/` có `aoe_tips_chitiet.txt`, `aoe_tips.txt`, `aoe_tips_tomtat.txt`, `aoe_tips_doithu.txt`. Khi cài, các file được chép phẳng vào thư mục game |
| `installer/` | Bộ cài giao diện (WinForms, C# 5): `Installer.cs` (cài/gỡ, hướng dẫn, kiểm tra bản mới), `Settings.cs` (trang tùy chỉnh và tính năng), `Fluent.cs` (các điều khiển tự vẽ kiểu Windows 11), `Stats.cs` (trang thống kê và các quy tắc nhận xét) |
| `tools/reh.py` | Script hỗ trợ dịch ngược `EMPIRESX.EXE` (pefile + capstone) |

Mod đọc cài đặt từ `aoe_tips.ini` trong thư mục game (`d3kt=1` là luật D3KT, `d3kt=0` là luật tự do), và tự nạp lại khi file này hoặc file tips thay đổi.

Trong file tips, mục `## Đời N:` / `## Age N:` được lọc theo đời hiện tại, mục `## Bản đồ nước:` / `## Water map:` chỉ hiện trên bản đồ nước, và dòng bắt đầu bằng `Nâng cấp` / `Upgrades` được lọc bỏ nâng cấp đã nghiên cứu.

## Thống kê trận

Mod ghi số liệu của mỗi trận dài hơn 1 phút vào `stats\YYYYMMDD_HHMMSS.txt` trong thư mục game. File chỉ nằm trên máy, KHÔNG gửi đi đâu; gỡ mod KHÔNG xoá thư mục này. Trang **Thống kê** của bộ cài đọc các file này để vẽ biểu đồ và chỉ ra điểm cần cải thiện.

- Mỗi 2 giây (giờ trong game, tạm dừng thì KHÔNG tính) mod lấy một mẫu: thực, gỗ, đá, vàng, chỗ trống trong nhà, đời, dân, quân giết được, số công nghệ, % bản đồ đã khám phá. Mỗi 30 giây ghi thêm toàn bộ 48 ô thuộc tính (mục `[raw]`) để đối chiếu.
- Mục `[tech]` ghi mỗi lần một công nghệ đổi trạng thái (`3` = xong), dùng để biết lúc nghiên cứu Bánh xe.
- Kết quả: `won` / `lost` khi game hiện màn hình thắng/thua, `unknown` khi thoát giữa chừng.
- Trong trận, khung tips hiện mốc lên đời so với trung bình 10 trận trước cùng luật và mục tiêu của đời kế; hết trận hiện bảng tổng kết.
- Bật/tắt ở trang **Tính năng**, hoặc bằng `stats=1` / `0` (ghi số liệu) và `stats_overlay=1` / `0` (hiện trong trận) trong `aoe_tips.ini`.

Địa chỉ bộ nhớ dùng thêm: `world+4` = giờ trận (ms); `player+0x80` = kết quả (0 đang chơi, 1 thắng; màn hình tổng kết `0x478c2c` / `0x47945a` đọc ô này để chọn `viccheck.slp` hay `defcheck.slp`). Ý nghĩa các ô thuộc tính ngoài ô đời (`[6]`) theo cách đánh số tài nguyên chuẩn của AoE và cần kiểm tra lại bằng mục `[raw]` sau vài trận.

## Sửa lỗi click chuột phải

**Hiện tượng.** Khi chọn quân rồi click phải để đi quân hoặc cắm cờ, click nhanh liên tục thì nhiều lần game KHÔNG nhận lệnh, nhất là khi vừa rê chuột vừa click. Đặt chuột một chỗ rồi click, hoặc click chậm, thì KHÔNG sao.

**Nguyên nhân.** Lỗi nằm trong `EMPIRESX.EXE`, có hai phần:

1. **Game ra lệnh lúc nhả chuột, và bỏ lệnh nếu chuột lệch quá 10 pixel.** Lệnh đi/cắm cờ được ra lúc *nhả* chuột phải (hàm `0x51ca10` của bản đồ chính), KHÔNG phải lúc nhấn. Trong lúc giữ nút, nếu chuột đi quá 10 pixel so với chỗ nhấn (hàm `0x454990`), game chuyển trạng thái nút (`[view+0xec]`) sang 3, nghĩa là đang "kéo chuột phải". Lúc nhả, game chỉ ra lệnh khi trạng thái là 1 hoặc 2, nên lệnh bị bỏ. Khi vừa rê vừa click, chỉ cần giữ nút khoảng 0,1 giây là chuột đã đi quá 10 pixel. Đây là nguyên nhân chính.
2. **Windows gộp hai click nhanh thành double-click.** Cửa sổ game đăng ký kiểu `CS_DBLCLKS`, nên click phải lần hai trong thời gian double-click (mặc định 0,5 giây) và gần chỗ click trước bị Windows đổi thành `WM_RBUTTONDBLCLK`. Bộ phân phối chuột của game (`0x453f00`) đưa thông điệp này sang hàm xử lý double-click thay vì hàm "nhấn chuột", nên cú click đó KHÔNG được tính.

Đứng yên mà click nhanh thì lần click bị mất cũng ra lệnh tới đúng chỗ đó, nên KHÔNG nhìn thấy khác biệt. Vừa rê vừa click thì mỗi lệnh trỏ tới một chỗ khác, mất lệnh là thấy ngay.

**Cách xử lý.** Lúc game chạy, mod vá hai chỗ trong bộ nhớ. File `EMPIRESX.EXE` trên ổ đĩa KHÔNG bị sửa.

| Chỗ vá | Gốc | Sau khi vá | Tác dụng |
|---|---|---|---|
| `0x51cade` (nhả chuột phải ở bản đồ chính) | `cmp al,1 / je / cmp al,2 / je` | `dec al / cmp al,2 / jbe` | Nhận cả trạng thái 3: đang chọn quân mà chuột lệch lúc giữ nút thì lệnh vẫn ra tại chỗ nhả chuột |
| `0x45427c + 6*4` (bảng nhảy của bộ phân phối chuột, ô `WM_RBUTTONDBLCLK`) | `0x45416d` (xử lý double-click) | `0x454123` (xử lý nhấn chuột) | Double-click chuột phải được tính như một click phải thường |

- Trước khi vá, mod so sánh từng byte với bản gốc. Nếu KHÔNG khớp (KHÔNG phải bản AoE-HD của XArena), mod bỏ qua và ghi vào `aoe_tips.log`.
- Kéo chuột phải khi KHÔNG chọn quân vẫn như cũ. Double-click chuột **trái** (chọn tất cả quân cùng loại) KHÔNG đổi.
- Bật/tắt ở trang **Tính năng** của bộ cài, hoặc bằng `fix_rclick=1` / `0` trong `aoe_tips.ini`. Mặc định là bật. Đổi khi game đang mở thì mod áp dụng trong khoảng 1 giây.
- Khi bản vá chạy, `aoe_tips.log` có các dòng `fix_rclick=1 @0051cade` và `fix_rclick=1 @00454294`.

## Biên dịch

Biên dịch mod (cần [zig](https://ziglang.org/), ví dụ `pip install ziglang`, chạy được với Python 3.12):

```
cd mod
python -m ziglang cc -target x86-windows-gnu -shared -O2 -s -o dsound.dll aoetips.c dsound.def -lgdi32 -luser32 -lkernel32
```

Biên dịch bộ cài (dùng `csc.exe` có sẵn trong .NET Framework 4). Script tự chép `mod\dsound.dll` và các file tips vào để nhúng:

```
powershell -ExecutionPolicy Bypass -File installer\build.ps1
```
