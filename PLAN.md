# PLAN.md – Kế hoạch 14 bước xây dựng chương trình (Nhóm 8)

Chương trình: **Hệ thống Quản lý hồ sơ phát triển Đảng**. Chạy trên .NET 8 ASP.NET Core MVC, EF Core 8, SQL Server LocalDB (`(localdb)\MSSQLLocalDB`, CSDL `QLHoSoPhatTrienDang`), kiến trúc 3 lớp, test bằng xUnit.

Môi trường đã kiểm tra (07/12/2026): .NET SDK 8.0.416 (có thêm 6.0, 10.0 preview), LocalDB 15.0.4382.1 (SQL Server 2019 **Express**), sqlcmd (ODBC 17), git 2.47, Python 3.14. **Không thiếu gì.** Lưu ý: thư mục chưa là kho git (sẽ `git init` ở bước 1); chạy `schema.sql` cần `sqlcmd -I`; Express không hỗ trợ `BACKUP … WITH ENCRYPTION` (xem MAU_THUAN F5).

## Bản đồ 12 mô đun → bước

| # | Mô đun (mục 5.1) | Chức năng | Bước |
|---|---|---|---|
| 1 | Đăng nhập – tài khoản | Đăng nhập, đăng xuất, đổi mật khẩu, quản lý tài khoản, lịch sử đăng nhập | 3 (nền: 2) |
| 2 | Phân quyền | Phân quyền nhóm × quyền, thực đơn theo nhóm, lọc phạm vi đơn vị | 3 |
| 3 | Danh mục học viên, đảng viên | Danh mục HV, danh mục ĐV | 4 |
| 4 | Nguồn phát triển Đảng | 1.1–1.4 | 5 |
| 5 | Hồ sơ xin vào Đảng | 1.5–1.8 | 6 |
| 6 | Thẩm tra lý lịch, tổng hợp ý kiến | 2.1–2.3 | 7 |
| 7 | Xét và quyết định kết nạp | 2.4–2.8 | 8 |
| 8 | Đảng viên dự bị, công nhận chính thức | 3.1–3.6 | 9 |
| 9 | Báo cáo, thống kê | 3.7, thống kê hồ sơ tồn | 10 |
| 10 | Hỗ trợ ra quyết định | Kế hoạch, kế hoạch–thực tế, cảnh báo thời hạn, đề xuất nguồn | 11 |
| 11 | Nhật ký, giám sát (ISR) | Nhật ký thao tác, kiểm tra toàn vẹn, giám sát, phân tích, trinh sát, sao lưu/phục hồi | 12 (nền: 2) |
| 12 | Quyền riêng tư | Hồ sơ của tôi, tiến trình, yêu cầu điều chỉnh, giả danh, giới hạn lưu trữ, ngoại tuyến | 13 (nền: 2) |

## Cấu trúc thư mục dự kiến

```
QuanLyHoSoPhatTrienDang.sln
src/QuanLyHoSoPhatTrienDang/      ứng dụng web
  Controllers/  Services/  Data/  Models/  Views/  wwwroot/lib/ (bootstrap, js – local)
tests/QuanLyHoSoPhatTrienDang.Tests/   xUnit
db/  schema.sql (không sửa)  bosung.sql  trigger.sql  seed.sql  seed_ra_quyet_dinh.sql  tao_csdl.ps1
docs/  BaoCao_Nhom8.md  BanChitiet.txt  MAU_THUAN.md  BO_SUNG.md  KET_QUA_DO_TAI.md  DUNG_LUONG.md
PLAN.md  STATUS.md  README.md
```

Khóa AES/HMAC: tệp cục bộ **ngoài** thư mục dự án (mặc định `%LOCALAPPDATA%\QLHoSoPhatTrienDang\keys\`), đường dẫn trong `appsettings.json`/User Secrets; `*.key` nằm trong `.gitignore`.

Quy ước chung mỗi bước: `dotnet build` + `dotnet test` xanh → cập nhật `STATUS.md` (Đầy đủ/Một phần/Chưa làm + lý do) → `git commit` → **dừng** chờ kiểm tra.

---

## Bước 1 – Khung dự án + CSDL
**Tạo:** `.gitignore`, `QuanLyHoSoPhatTrienDang.sln`, `src/QuanLyHoSoPhatTrienDang/` (MVC), `tests/QuanLyHoSoPhatTrienDang.Tests/`; `db/tao_csdl.ps1` (drop + create + schema + bosung + trigger + seed, dùng `sqlcmd -I`); `db/bosung.sql`; `db/trigger.sql`; `db/seed.sql`; `Models/*.cs` (33 + bảng bổ sung), `Data/AppDbContext.cs`; `appsettings.json` (chỉ chuỗi kết nối LocalDB); `docs/BO_SUNG.md`; `STATUS.md` (khung Bảng 11, tất cả "Chưa làm").
**Nội dung chính:**
- bosung.sql: sửa TyLeTanThanh (MAU_THUAN A1); YEUCAUDIEUCHINH thêm MaBanGhi, NguoiTao, LyDoTuChoi, NguonYeuCau, HanTraLoi, MaCB; DANGVIEN thêm MaHV (FK, UNIQUE có lọc – MAU_THUAN E4); bảng DANHMUCNGAYLE, THAMSO; nới cột chứa bản mã (F2); CHECK TrangThaiDuyet KEHOACHPTD; chỉ mục CANHBAO.NgayPhatSinh, SUKIENGIAMSAT.ThoiGian, KETQUAHTRL(MaHV, NamHoc).
- trigger.sql: khóa bản ghi `TrangThaiDuyet = 3` (THROW 50001 'Bản ghi đã khóa', trừ `SESSION_CONTEXT('MoKhoaTam') = 1`); khóa bảng con khi cha đã khóa (C5); cấm UPDATE/DELETE NHATKYTHAOTAC, SUKIENGIAMSAT, LICHSUDANGNHAP; role `role_ungdung` + login ứng dụng chỉ INSERT/SELECT trên các bảng nhật ký.
- seed.sql: 5 nhóm, ~45 quyền, PHANQUYEN theo Bảng 8 (+ Duyet), 1 tài khoản/nhóm + tài khoản HETHONG, 3.000 HV, 400 ĐV, KETQUAHTRL vài học kỳ, TIEUCHIXET, DANHMUCNGAYLE 2026–2027. Mật khẩu mẫu chỉ ghi ở README.
**Kiểm tra:** `db/tao_csdl.ps1` chạy từ đầu không lỗi; đếm 33 bảng + 2 bảng bổ sung; `UPDATE` bản ghi TrangThaiDuyet=3 bị chặn; chèn NQKETNAP 11/12 thành công (lỗi tràn số A1 đã sửa); `dotnet build` xanh.

## Bước 2 – Nền tảng dùng chung (kiểm soát K)
**Tạo:** `Services/Crypto/` (MatKhauService PBKDF2, BamService SHA-256/HMAC, MaHoaService AES-256-GCM `nonce.tag.cipher` Base64, KhoKhoa đọc/tạo tệp khóa), `Services/MaKiemTraService.cs` (danh sách trường theo thứ tự cố định cho từng bảng, quét toàn bảng), `Services/NhatKyService.cs` (chuỗi băm, KiemTraChuoi), `Services/NgayLamViecService.cs`, `Services/GiaoDichServiceBase.cs` (gán NguoiTao/NguoiSua/NgayTao/NgaySua, tăng SoPhienBan, tính MaKiemTra, ghi nhật ký, kiểm TrangThaiDuyet), công cụ tạo khóa (`dotnet run -- tao-khoa`).
**Test:** băm mật khẩu đúng/sai, độ dài 97; AES đúng/sai AAD (tráo bản mã LL0101 → LL0102 bị từ chối); chuỗi băm phát hiện dòng bị sửa; đếm ngày làm việc qua ngày lễ + tái hiện số ngày ở bảng 2 mục 7.3.
**Kiểm tra:** `dotnet test` xanh.

## Bước 3 – Mô đun 1, 2: Đăng nhập – tài khoản; Phân quyền
**Tạo:** `Controllers/TaiKhoanController` (đăng nhập/đăng xuất/đổi mật khẩu), `QuanTriTaiKhoanController`, `PhanQuyenController`, `LichSuDangNhapController`; `Services/XacThucService`, `PhanQuyenService`, `PhamViService` (lọc theo PhamViDonVi); bộ lọc `[Quyen("MA", HanhDong)]`; `Views/Shared/_Layout` + thực đơn động theo Bảng 6 (mục chưa làm hiện "đang xây dựng").
**Nội dung:** cookie HttpOnly, hết phiên 20 phút, chống CSRF; khóa sau 5 lần sai; ghi LICHSUDANGNHAP.
**Test:** Học viên gọi action của Chi ủy → 403; cán bộ đơn vị A không đọc được dữ liệu đơn vị B; khóa sau 5 lần sai.
**Kiểm tra:** đăng nhập 5 tài khoản mẫu, mỗi nhóm thấy đúng thực đơn.

## Bước 4 – Mô đun 3: Danh mục học viên, đảng viên
**Tạo:** `HocVienController`, `DangVienController`, `Services/HocVienService`, `DangVienService`, `Services/NhapLoCsvService` (dùng chung), Views CRUD + tìm kiếm + phân trang + nhập CSV.
**Test:** nhập lô CSV báo lỗi đúng từng dòng (mã trùng, giới tính sai, thiếu trường); không xóa học viên đã có hồ sơ.
**Kiểm tra:** nhập tệp CSV mẫu có dòng lỗi.

## Bước 5 – Mô đun 4: Nguồn phát triển Đảng (1.1–1.4)
**Tạo:** `KetQuaHocTapController` (1.1), `DanhSachNguonController` (1.2, 1.3), `BoiDuongController` (1.4); `Services/BieuThucTieuChi` (bộ phân tích biểu thức an toàn – không eval), `DeXuatNguonService`, `XepLoaiService` (ngưỡng ở THAMSO); mẫu in "Thông báo danh sách nguồn", "Danh sách đăng ký học bồi dưỡng". HinhThucKyLuat mã hóa.
**Test:** bộ phân tích biểu thức (hợp lệ/không hợp lệ/chèn mã), loại HV còn kỷ luật, miền điểm, duyệt 1.3 khóa danh sách.

## Bước 6 – Mô đun 5: Hồ sơ xin vào Đảng (1.5–1.8)
**Tạo:** `DonXinController` (1.5), `LyLichController` (1.6), `NqGioiThieuDoanController` (1.7), `GiayGioiThieuController` (1.8); `Services/TrangThaiHoSoService.ComputeTrangThaiHoSo(MaHV)` (13 trạng thái / 8 bước, MAU_THUAN G1).
**Test:** mã hóa/giải mã trường lý lịch; chặn đơn khi chưa có GIAYCNBD; người giới thiệu là ĐV dự bị hoặc chưa đủ 12 tháng bị từ chối.
**Kiểm tra:** truy vấn thẳng LYLICH bằng SSMS/sqlcmd chỉ thấy bản mã.

## Bước 7 – Mô đun 6: Thẩm tra lý lịch, tổng hợp ý kiến (2.1–2.3)
**Tạo:** `PhieuXacMinhController` (2.1, in phiếu HTML), `KetLuanThamTraController` (2.2), `TongHopYKienController` (2.3); `Services/CheDuLieuService` (R*).
**Test:** che KetLuanThamTra với học viên và người ngoài chi bộ.

## Bước 8 – Mô đun 7: Xét và quyết định kết nạp (2.4–2.8)
**Tạo:** `NqKetNapController` (2.4, 2.5, 2.8), `NqDangUyKnController` (2.6, 2.7); `Services/BieuQuyetService` (≥ 2/3), `TepQuetService` (tệp quét lưu ngoài wwwroot, kiểm loại + dung lượng); tạo DANGVIEN dự bị khi ghi lễ kết nạp.
**Test:** kịch bản 9.3 – UPDATE trực tiếp NQKETNAP đã khóa bị trigger chặn; sửa trực tiếp NHATKYTHAOTAC → KiemTraChuoi báo đúng dòng; 11/12 lưu được, dưới 2/3 bị chặn.

## Bước 9 – Mô đun 8: Đảng viên dự bị, công nhận chính thức (3.1–3.6)
**Tạo:** `BanTuKiemDiemController` (3.1), `BanNhanXetController` (3.2), `TongHopYKienDbController` (3.3), `NqChinhThucController` (3.4), `NqDangUyCtController` (3.5, 3.6).
**Test:** luồng đủ 13 trạng thái từ "Chưa vào nguồn" tới "Đảng viên chính thức" trên dữ liệu giả lập; chưa đủ 12 tháng bị chặn (tham số THAMSO cho demo).

## Bước 10 – Mô đun 9: Báo cáo, thống kê (3.7)
**Tạo:** `BaoCaoController`, `Services/BaoCaoService` (đếm theo đơn vị so với KEHOACHPTD, hồ sơ tồn theo khâu), `Services/GiaDanhService` (BiDanh = HMAC); xuất HTML in được + CSV (chỉ BiDanh).
**Test:** số liệu đếm đúng; tệp CSV không chứa MaHV/họ tên.

## Bước 11 – Mô đun 10: Hỗ trợ ra quyết định (Chương 7)
**Tạo:** `KeHoachController`, `KeHoachThucTeController`, `CanhBaoController`; view `V_LECH_KEHOACH` (bổ sung vào `db/bosung.sql`); `Services/CanhBaoService`, `Services/QuetCanhBaoHostedService` (06:00 hằng ngày + nút "Chạy ngay"); `db/seed_ra_quyet_dinh.sql`.
**Test:** tái hiện đúng 2 bảng mục 7.3 (độ lệch, mức cảnh báo; bảng 2 không trừ ngày lễ); không sinh cảnh báo trùng.
**Kiểm tra:** màn hình chính CBT và Quản trị hiện cảnh báo mức 3.

## Bước 12 – Mô đun 11: Nhật ký, giám sát (ISR) + sao lưu/phục hồi
**Tạo:** `NhatKyController` (lọc, kiểm tra chuỗi băm, kiểm tra MaKiemTra), `GiamSatController` + `Services/GiamSatService` (điểm rủi ro, giờ làm việc ở THAMSO), `PhanTichController` + view `V_TONGHOP_NGUON`, `ThuThapBoSungController` (R, dùng YEUCAUDIEUCHINH), `SaoLuuController` + `Services/SaoLuuHostedService`; `db/saoluu.sql`; hướng dẫn phục hồi trong README.
**Test:** quy tắc điểm rủi ro (> 50 lý lịch/10 phút = 80), sinh yêu cầu thu thập từ cảnh báo.

## Bước 13 – Mô đun 12: Quyền riêng tư + chịu lỗi/ngoại tuyến
**Tạo:** `HoSoCuaToiController` (xem hồ sơ, tiến trình, gửi yêu cầu), `YeuCauDieuChinhController` (xử lý 4 bước, mở khóa tạm bằng SESSION_CONTEXT trong một giao tác), `Services/GioiHanLuuTruHostedService` (24 tháng, THAMSO), `Services/DongBoService` + `wwwroot/js/ngoaituyen.js` (IndexedDB + WebCrypto), khóa lạc quan theo SoPhienBan cho mọi form sửa.
**Test:** chống tự duyệt, từ chối thiếu lý do; mô phỏng 10.3 (May_A 3→4 áp dụng, May_B xung đột, NQ002 0→1); test quét mã nguồn tìm truy vấn thiếu lọc phạm vi.

## Bước 14 – Kiểm thử tổng thể, đo tải, STATUS.md, README
**Tạo:** test end-to-end; `tests/.../DoTai` (3.000 dòng từng dòng vs SqlBulkCopy, 300.000 dòng KETQUAHTRL có/không chỉ mục, 8/16 luồng); `docs/KET_QUA_DO_TAI.md`, `docs/DUNG_LUONG.md`; `README.md` hoàn chỉnh; cập nhật cuối `STATUS.md`, `docs/MAU_THUAN.md`, `docs/BO_SUNG.md`.
**Kiểm tra:** `dotnet build` + `dotnet test` xanh; STATUS.md trung thực; đăng nhập 5 nhóm, chạy thử 12 mô đun.
