# AoE Tips Mod

Mod cho **Age of Empires: Rise of Rome HD (bản XArena)**. Mod hiện gợi ý ngay trong trận, ở góc trên bên phải màn hình:

- Dân tộc bạn đang chơi (mod tự nhận ra) và đặc điểm của dân đó
- Đời 3, đời 4 nên đánh quân gì (tên quân theo cách gọi của cộng đồng: cung R, sọc đơn, Y, phù thủy...)
- Nên nâng cấp gì, ở nhà nào (BM, BC, BS, BP...)
- Tự bật F4 và F11 của game khi vào trận
- 3 cấp độ hướng dẫn: **Người mới** (ngắn gọn, ghi rõ nhà ra quân), **Cơ bản**, **Nâng cao** (thêm đời 2 và cách khắc chế)
- Tùy chỉnh font, cỡ chữ, màu, vị trí, tự ẩn sau N phút, có khung xem trước. Lưu khi game đang mở thì mod áp dụng ngay.

Tips chỉ hiện trong trận.

## Tải về

[![Tải AoE-Tips-Mod-Setup.exe](https://img.shields.io/badge/T%E1%BA%A3i%20v%E1%BB%81-AoE--Tips--Mod--Setup.exe-dea94c?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/pytago02/aoe-tips/releases/latest/download/AoE-Tips-Mod-Setup.exe)

**[⬇ Tải AoE-Tips-Mod-Setup.exe (bản mới nhất)](https://github.com/pytago02/aoe-tips/releases/latest/download/AoE-Tips-Mod-Setup.exe)**. Các bản cũ có ở trang [Releases](https://github.com/pytago02/aoe-tips/releases).

## Cài đặt

1. Chạy `AoE-Tips-Mod-Setup.exe`, rồi chọn **Yes** khi Windows hỏi quyền Administrator.
   Nếu SmartScreen chặn, bấm **More info**, rồi **Run anyway** (file chưa có chữ ký số).
2. Kiểm tra ô *Thư mục game*. Bộ cài đã tự tìm thư mục; nếu sai, bấm **Chọn...** và chọn thư mục AoE-HD (thư mục có `EMPIRESX.EXE`).
3. Bấm **CÀI MOD**, rồi mở game và vào trận.

Muốn gỡ mod: thoát game, chạy lại bộ cài và bấm **Gỡ mod**.

| Tab Cài mod | Tab Tùy chỉnh |
|---|---|
| ![Bộ cài - tab Cài mod](docs/images/installer-install.png) | ![Bộ cài - tab Tùy chỉnh](docs/images/installer-settings.png) |

Tab **TÙY CHỈNH** gồm:

| Nhóm | Tùy chọn |
|---|---|
| Cấp độ hướng dẫn | Người mới · Cơ bản · Nâng cao |
| Chữ | Font, cỡ chữ (tự động hoặc 9–24 px), độ rộng khung, chữ đậm, viền đen |
| Màu chữ | Bảng màu dựng sẵn, hoặc tự chọn màu cho từng loại dòng |
| Hiển thị | Góc màn hình, tự ẩn sau N phút, ẩn/hiện dòng đặc điểm và dòng nâng cấp |
| Phím game | Tự bật F4 / F11 khi vào trận |

Tab **CÀI MOD** còn có các nút mở thư mục game, sửa nội dung tips bằng Notepad và xem log của mod.

## Phím tắt trong trận

| Phím | Chức năng |
|---|---|
| F7 | Ẩn / hiện tips |
| F9 | Đổi góc hiển thị |
| Shift+F9 | Đổi cấp độ hướng dẫn |
| F8 / Shift+F8 | Xem tips dân tộc khác |
| F6 | Về tips dân tộc của bạn |

## Cách hoạt động

`mod/aoetips.c` được biên dịch thành `dsound.dll` (proxy DLL) và thay file `data\dsound.dll` của game. File gốc được đổi tên thành `dsound_o.dll`, và mọi hàm DirectSound đều được chuyển tiếp sang nó. Mod hook `DirectDrawCreate` để vẽ chữ thẳng lên primary surface, nhờ đó chữ là một phần khung hình của game. Mod đọc màn hình hiện tại và dân tộc người chơi từ bộ nhớ của `EMPIRESX.EXE`.

| Thư mục | Nội dung |
|---|---|
| `mod/` | Mã nguồn mod; nội dung tips 3 cấp độ (`aoe_tips_nguoimoi.txt`, `aoe_tips.txt`, `aoe_tips_nangcao.txt`); các script cài/cập nhật dùng khi phát triển |
| `installer/` | Bộ cài giao diện (WinForms, C# 5): `Installer.cs` (cài/gỡ, hướng dẫn), `Settings.cs` (tab tùy chỉnh) |

Mod đọc cài đặt từ `aoe_tips.ini` trong thư mục game, và tự nạp lại khi file này hoặc file tips thay đổi.
| `tools/reh.py` | Script hỗ trợ dịch ngược `EMPIRESX.EXE` (pefile + capstone) |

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
