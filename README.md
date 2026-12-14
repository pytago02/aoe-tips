# AoE Tips Mod

Mod cho **Age of Empires: Rise of Rome HD (bản XArena)**. Mod hiện gợi ý ngay trong trận, ở góc trên bên phải màn hình:

- Dân tộc bạn đang chơi (mod tự nhận ra) và đặc điểm của dân đó
- Đời 3, đời 4 nên đánh quân gì (tên quân theo cách gọi của cộng đồng: cung R, sọc đơn, Y, phù thủy...)
- Nên nâng cấp gì, ở nhà nào (BM, BC, BS, BP...)
- Tự bật F4 và F11 của game khi vào trận

Tips chỉ hiện trong trận.

## Cài đặt

Tải `AoE-Tips-Mod-Setup.exe` ở mục Releases, chạy file, rồi bấm **CÀI MOD**. Hướng dẫn chi tiết có trong tab *HƯỚNG DẪN* của bộ cài.

Phím tắt trong trận: **F7** ẩn/hiện, **F9** đổi góc, **F8 / Shift+F8** xem dân tộc khác, **F6** về dân tộc của bạn.

## Cách hoạt động

`mod/aoetips.c` được biên dịch thành `dsound.dll` (proxy DLL) và thay file `data\dsound.dll` của game. File gốc được đổi tên thành `dsound_o.dll`, và mọi hàm DirectSound đều được chuyển tiếp sang nó. Mod hook `DirectDrawCreate` để vẽ chữ thẳng lên primary surface, nhờ đó chữ là một phần khung hình của game. Mod đọc màn hình hiện tại và dân tộc người chơi từ bộ nhớ của `EMPIRESX.EXE`.

| Thư mục | Nội dung |
|---|---|
| `mod/` | Mã nguồn mod, nội dung tips `aoe_tips.txt`, các script cài/cập nhật dùng khi phát triển |
| `installer/` | Bộ cài giao diện (WinForms, C# 5) |
| `tools/reh.py` | Script hỗ trợ dịch ngược `EMPIRESX.EXE` (pefile + capstone) |

## Biên dịch

Biên dịch mod (cần [zig](https://ziglang.org/), ví dụ `pip install ziglang`):

```
cd mod
python -m ziglang cc -target x86-windows-gnu -shared -O2 -s -o dsound.dll aoetips.c dsound.def -lgdi32 -luser32 -lkernel32
```

Biên dịch bộ cài (dùng `csc.exe` có sẵn trong .NET Framework 4):

```
cd installer
copy ..\mod\dsound.dll aoetips_mod.dll
copy ..\mod\aoe_tips.txt .
C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:icon.ico /resource:aoetips_mod.dll,aoetips_mod.dll /resource:aoe_tips.txt,aoe_tips.txt /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32manifest:app.manifest /out:AoE-Tips-Mod-Setup.exe Installer.cs
```
