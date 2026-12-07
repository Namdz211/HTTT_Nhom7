# Hệ thống Quản lý hồ sơ phát triển Đảng – Nhóm 8

Ứng dụng web **ASP.NET Core 8 MVC + Entity Framework Core 8 + SQL Server LocalDB** phục vụ quản lý trọn vòng đời hồ sơ phát triển Đảng tại Học viện (từ rà soát nguồn quần chúng ưu tú, bồi dưỡng nhận thức về Đảng, xét kết nạp, theo dõi đảng viên dự bị, công nhận đảng viên chính thức đến thống kê, hỗ trợ ra quyết định, giám sát an ninh ISR, quyền riêng tư dữ liệu và đồng bộ ngoại tuyến).

## 1. Yêu cầu môi trường

- Hệ điều hành Windows 10/11
- **.NET 8 SDK** (`dotnet --version` >= `8.0`)
- **SQL Server LocalDB** (`(localdb)\MSSQLLocalDB`) và công cụ dòng lệnh `sqlcmd`
- Giao diện web sử dụng Bootstrap & jQuery cục bộ trong `wwwroot/lib` (hoạt động không cần Internet/CDN).

## 2. Khởi tạo cơ sở dữ liệu và khóa bảo mật

### Bước 1: Tạo & nạp CSDL `QLHoSoPhatTrienDang`
Chạy từ thư mục gốc `d:\WEBSITEEE\HTTT_Nhom7`:

```powershell
powershell -ExecutionPolicy Bypass -File db\tao_csdl.ps1
```

Lệnh trên sẽ tạo mới CSDL `QLHoSoPhatTrienDang` (collation `Vietnamese_100_CI_AS`, gồm 33 bảng theo báo cáo + 2 bảng bổ sung `YEUCAUDIEUCHINH`, `SUKIENGIAMSAT`, khung view, trigger khóa bản ghi đã duyệt / chống xóa nhật ký, dữ liệu mẫu 3.000 học viên, 400 đảng viên và kịch bản mục 7.3).

### Bước 2: Tạo khóa bảo mật (AES-256-GCM và HMAC)
```powershell
dotnet run --project src\QuanLyHoSoPhatTrienDang\QuanLyHoSoPhatTrienDang.csproj -- tao-khoa
```
Khóa được lưu ngoài thư mục mã nguồn (mặc định tại `%LOCALAPPDATA%\QLHoSoPhatTrienDang\khoa`), không commit lên Git.

## 3. Lệnh Build, Test và Chạy ứng dụng

```powershell
# Biên dịch toàn bộ solution
dotnet build QuanLyHoSoPhatTrienDang.slnx

# Chạy toàn bộ 34 kiểm thử tự động xUnit (tự dựng CSDL test QLHoSoPhatTrienDang_Test)
dotnet test QuanLyHoSoPhatTrienDang.slnx --logger "console;verbosity=normal"

# Khởi chạy ứng dụng web trên http://localhost:5199
dotnet run --project src\QuanLyHoSoPhatTrienDang\QuanLyHoSoPhatTrienDang.csproj --no-launch-profile --urls http://localhost:5199
```

## 4. Tài khoản mẫu (5 nhóm người dùng)

Mật khẩu chung của toàn bộ tài khoản mẫu: **`Nhom8@2026`** (chỉ dùng cho môi trường demo/kiểm thử).

| Tên đăng nhập | Nhóm người dùng (`MaNhom`) | Phạm vi dữ liệu | Mô tả quyền hạn chính |
|---|---|---|---|
| `cbq01` / `cbq02` | Cán bộ quản lý học viên (`CBQ`) | Đại đội 1 / Đại đội 2 | Quản lý học viên, kết quả HT-RL, đề xuất nguồn, chứng nhận bồi dưỡng |
| `chiuy01` / `chiuy02` | Chi ủy (`CUY`) | Đại đội 1 / Đại đội 2 | Thông qua DS nguồn, đơn/lý lịch, NQ kết nạp/chính thức, xử lý yêu cầu điều chỉnh |
| `cbt01` | Cán bộ tổ chức (`CBT`) | Toàn Học viện | Thẩm tra (đọc nguyên văn R*), thẩm định hồ sơ, QĐ Đảng ủy, báo cáo, kế hoạch, cảnh báo, ISR |
| `hocvien01` / `hocvien02` | Học viên (`HVI`) | `HV000001` / `HV000151` | Xem hồ sơ của tôi (che R*), theo dõi tiến trình 8 bước, gửi yêu cầu điều chỉnh |
| `quantri` | Quản trị hệ thống (`QTR`) | Toàn Học viện | Quản trị tài khoản, ma trận phân quyền, nhật ký, giám sát, sao lưu, tác vụ định kỳ, đồng bộ |

## 5. Cấu trúc thư mục dự án

```text
HTTT_Nhom7/
├── db/
│   ├── schema.sql               # 33 bảng chuẩn theo báo cáo (không chỉnh sửa tay)
│   ├── bosung.sql               # Các bổ sung BS01–BS14 (bảng phụ, view V_LECH_KEHOACH, V_TONGHOP_NGUON)
│   ├── trigger.sql              # Trigger khóa bản ghi TrangThaiDuyet=3 & chống xóa sửa nhật ký
│   ├── seed.sql                 # Dữ liệu mẫu 3.000 HV, 400 ĐV, 12.000 KQHTRL, 5 nhóm, 44 quyền
│   ├── seed_ra_quyet_dinh.sql   # Dữ liệu tái hiện Bảng 1 & Bảng 2 mục 7.3
│   ├── saoluu.sql               # Mẫu kịch bản sao lưu / phục hồi SQL Server
│   └── tao_csdl.ps1             # Script tạo lại CSDL hoàn chỉnh
├── docs/
│   ├── BO_SUNG.md               # Bảng ánh xạ đối chiếu các bổ sung BS01–BS14
│   ├── MAU_THUAN.md             # Danh mục mâu thuẫn đã chuẩn hóa
│   ├── KET_QUA_DO_TAI.md        # Số liệu đo hiệu năng thực tế trên LocalDB
│   └── DUNG_LUONG.md            # Số liệu đo dung lượng thực tế sp_spaceused
├── src/QuanLyHoSoPhatTrienDang/
│   ├── Controllers/             # 31 Controller phân quyền [Quyen] theo 44 mục nghiệp vụ
│   ├── Data/                    # AppDbContext + AppDbContext.Sinh.cs
│   ├── Filters/                 # QuyenAttribute (kiểm tra trạng thái khóa TK + PHANQUYEN động)
│   ├── Models/                  # Thực thể CSDL & ViewModel tiếng Việt
│   ├── Services/                # Nghiệp vụ 12 mô-đun, Bảo mật (AES-GCM, PBKDF2, HMAC), ISR, BackgroundServices
│   ├── Views/                   # Giao diện Razor + mẫu in HTML + menu 6 nhóm
│   └── wwwroot/                 # CSS, lib cục bộ & js/ngoaituyen.js (IndexedDB + WebCrypto)
├── tests/QuanLyHoSoPhatTrienDang.Tests/
│   └── Buoc01..Buoc14/          # 34 bài kiểm thử tự động xUnit bao phủ toàn bộ 14 bước
├── STATUS.md                    # Đối chiếu trạng thái 12 mô-đun và lịch sử 14 bước
└── QuanLyHoSoPhatTrienDang.slnx
```

## 6. Sao lưu và phục hồi cơ sở dữ liệu

- **Trên giao diện web:** Đăng nhập bằng tài khoản `quantri` → mục **Nhật ký & Giám sát → Sao lưu / Phục hồi** (`/SaoLuu`) để tạo bản sao lưu `.bak` tức thời (tệp lưu mặc định ở `%LOCALAPPDATA%\QLHoSoPhatTrienDang\saoluu`, có `SaoLuuHostedService` chạy định kỳ 02:00 hằng ngày) và ghi sự kiện vào `SUKIENGIAMSAT`.
- **Bằng T-SQL:** Tham khảo kịch bản chi tiết trong [db/saoluu.sql](db/saoluu.sql). *(Lưu ý: SQL Server Express/LocalDB không hỗ trợ `BACKUP ... WITH ENCRYPTION`, cần kết hợp mã hóa phân vùng lưu trữ khi triển khai).*

## 7. Gợi ý danh mục ảnh chụp màn hình cho mục 5.2 báo cáo

1. **Đăng nhập & Bảng điều khiển (`/TaiKhoan/DangNhap`, `/Home`):** Màn hình đăng nhập, tổng quan số lượng học viên/đảng viên, cảnh báo mức 3 và menu 6 nhóm động.
2. **Quản lý nguồn phát triển Đảng (`/KetQuaHocTap`, `/DanhSachNguon`, `/BoiDuong`):** Bộ lọc tiêu chí 1.1, danh sách nguồn đã duyệt khóa 1.3 và mẫu in quyết định/danh sách.
3. **Thẩm tra lý lịch & Che dữ liệu R* (`/LyLich`, `/PhieuXacMinh`, `/KetLuanThamTra`):** Hiển thị nguyên văn với `cbt01` và chuỗi đã che `[Ẩn theo quyền hạn]` với `chiuy02`/`hocvien01`.
4. **Quy trình kết nạp & Công nhận chính thức (`/NqKetNap`, `/NqDangUyKn`, `/ChinhThuc`):** Biểu quyết $\ge 2/3$, tệp quét minh chứng và tiến trình đủ 8 bước.
5. **Hỗ trợ ra quyết định (`/KeHoachThucTe`, `/CanhBao`):** Bảng độ lệch kế hoạch thực tế và danh sách cảnh báo 60/30/30 ngày làm việc.
6. **Giám sát ISR, Quyền riêng tư & Ngoại tuyến (`/GiamSat`, `/PhanTich`, `/HoSoCuaToi/TienTrinh`, `/YeuCauDieuChinh`, `/DongBo`):** Điểm rủi ro an ninh, tiến trình 8 bước của học viên, xử lý đính chính bản ghi khóa và mô phỏng xử lý xung đột đồng bộ ngoại tuyến.
