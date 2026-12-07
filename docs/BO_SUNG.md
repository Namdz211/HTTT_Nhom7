# BỔ SUNG NGOÀI BÁO CÁO

Danh sách mọi thứ chương trình có mà báo cáo Nhóm 8 chưa có (cột, bảng, trigger, quy ước, mục đơn chọn).
Nhóm dùng tài liệu này để sửa báo cáo cho khớp mã nguồn. Lý do chi tiết ở `docs/MAU_THUAN.md`.

## 1. CSDL (`db/bosung.sql`, `db/trigger.sql`)

| Mã | Thay đổi | Lý do | Mục báo cáo liên quan |
|---|---|---|---|
| BS01 | Tạo lại cột tính `TyLeTanThanh` (5 bảng nghị quyết) với `DECIMAL(9,4)` thay `DECIMAL(5,4)` | Lỗi tràn số khi số phiếu ≥ 10 (MAU_THUAN A1) | 4.3, 9.3 |
| BS02 | Tạo lại `CK_HOCVIEN_1` với `N'Nữ'` | `'Nữ'` không có tiền tố N bị đổi thành `'N?'` → nhập "Nữ" bị từ chối (MAU_THUAN A3) | 3.3 HOCVIEN |
| BS03 | YEUCAUDIEUCHINH thêm `MaBanGhi`, `NguoiTao`, `NgayTao`, `LyDoTuChoi`, `NguonYeuCau`, `HanTraLoi`, `MaCB` (FK CANHBAO), `KetQuaThuThap`; CHECK chống tự duyệt, CHECK từ chối phải có lý do | 4.1.4b, 6.4 cần mà từ điển thiếu (MAU_THUAN B1, B2) | 4.1.4, 6.4, Phụ lục B |
| BS04 | DANGVIEN thêm `MaHV` (FK HOCVIEN, UNIQUE có lọc) | Nhóm chốt MaDV khác MaHV; cần biết đảng viên dự bị là học viên nào (MAU_THUAN E4) | 3.2, 3.3 DANGVIEN, 2.8 |
| BS05 | Bảng `DANHMUCNGAYLE(Ngay, TenNgayLe)`, `THAMSO(Ma, GiaTri, MoTa)` | Ngày lễ và ngưỡng/thời hạn là tham số, không hard-code (7.2) | 7.2, 10 |
| BS06 | Nới cột chứa bản mã: `LYLICH.TonGiao` 200, `LYLICH.NoiO` 900, `CT_LYLICH.TonGiaoTN` 200, `CT_LYLICH.NoiO` 900, `CT_PHIEUXACMINH.NoiDungXM` MAX, `KETQUAHTRL.HinhThucKyLuat` 450 | Bản mã AES-GCM Base64 dài hơn bản rõ (MAU_THUAN F2) | 3.3, 3.4, 11.2 |
| BS07 | KEHOACHPTD: mặc định `TrangThaiDuyet = 1`, CHECK 0..3 | Thống nhất thang trạng thái duyệt (MAU_THUAN C3) | 7.1, Phụ lục B |
| BS08 | Chỉ mục: CANHBAO(NgayPhatSinh), CANHBAO(LoaiCB, MaHV, NgayPhatSinh), SUKIENGIAMSAT(ThoiGian), KETQUAHTRL(NamHoc, HocKy) INCLUDE(...), NHATKYTHAOTAC(MaND, ThoiGian), LICHSUDANGNHAP(MaND, ThoiGian), HOCVIEN(DonVi) | 6.3 nêu chỉ mục theo NgayPhatSinh, ThoiGian; 10.2 rà soát nguồn; giám sát theo người dùng; lọc theo đơn vị. Khóa chính KETQUAHTRL đã là chỉ mục theo (MaHV, NamHoc) | 6.3, 10.2 |
| BS09 | Trigger `TRG_KHOA_<bảng>` trên 15 bảng có TrangThaiDuyet: UPDATE/DELETE bản ghi `TrangThaiDuyet = 3` → `THROW 50001 'Bản ghi đã khóa'`, trừ khi `SESSION_CONTEXT('MoKhoaTam') = 1` | Bảng 7, 9.3, 4.1.4b bước 4 | 4.2, 9.3 |
| BS10 | Trigger khóa bảng con CT_DSNGUON, CT_LYLICH, CT_PHIEUXACMINH, CT_KEHOACHPTD khi bản ghi cha đã khóa | Bảng con không có TrangThaiDuyet (MAU_THUAN C5) | 4.3 |
| BS11 | Trigger `TRG_CHIGHI_*` cấm UPDATE/DELETE trên NHATKYTHAOTAC, SUKIENGIAMSAT, LICHSUDANGNHAP; vai trò `role_ungdung` (DENY UPDATE, DELETE trên 3 bảng này), người dùng CSDL `ungdung` | Bảng 7, 6.3 (MAU_THUAN D3) | 4.2, 6.3 |
| BS12 | Đổi `TIEUCHIXET.BieuThuc` sang `NVARCHAR(200) NULL` | Cột `VARCHAR(200)` làm `'Tốt'` biến thành `'T?t'` khi lưu | 3.3 TIEUCHIXET, 7.2 |
| BS13 | View chỉ đọc `V_LECH_KEHOACH` | Đối chiếu mốc kế hoạch và ngày thực tế theo G8 | 7.1, 7.2 |
| BS14 | View chỉ đọc `V_TONGHOP_NGUON` | Tổng hợp nguồn và tỷ lệ xác minh bổ sung theo đơn vị (ISR – I) | 6.2 |
| — | CSDL tạo với collation `Vietnamese_100_CI_AS` | Sắp xếp họ tên tiếng Việt đúng | 4.1.3 |

## 2. Quy ước (không đổi CSDL)

| Quy ước | Lý do |
|---|---|
| `PhamViDonVi = NULL` = toàn Học viện (chỉ CBT, Quản trị) | MAU_THUAN E2 |
| Tên chi bộ = tên đơn vị; DANGVIEN lọc theo `ChiBo = PhamViDonVi` | MAU_THUAN E3 |
| Tài khoản hệ thống `hethong` (ND00000000), bị khóa đăng nhập, dùng cho tác vụ nền ghi nhật ký | MAU_THUAN E7 |
| NGUOIDUNG.TrangThai: 0 hoạt động, 1 khóa, 2 tạm khóa (sai 5 lần); LICHSUDANGNHAP.KetQua: 1 thành công, 0 thất bại | MAU_THUAN E5, E8 |
| Mật khẩu PBKDF2-HMAC-SHA256, 600.000 vòng, `salt_hex(32)$hash_hex(64)` | MAU_THUAN E1 |
| Chuỗi băm nhật ký: `HashDong = SHA-256(nội dung dòng + HashTruoc)` theo Phụ lục B; dòng đầu HashTruoc = 64 số '0' | MAU_THUAN F1 (đã chốt) |
| AAD của AES-GCM = `TenBang|KhoaBanGhi|TenTruong` | MAU_THUAN F3 |
| Mã đơn chọn (QUYEN.MaQuyen): HT01, CBQ01–04, CUY01–13, CBT01–14, DC01, HVI01–03, QTR01–08 (44 quyền) | MAU_THUAN D7 |

## 3. Mục đơn chọn thêm ngoài Bảng 6 (đánh dấu "(BS)" trong QUYEN.TenQuyen)

| Mã | Mục | Nhóm | Căn cứ |
|---|---|---|---|
| CBT13 | Phân tích tổng hợp nguồn (ISR – I) | CBT | 6.2 |
| CBT14 | Yêu cầu thu thập bổ sung (ISR – R) | CBT | 6.4 |
| DC01 | Xử lý yêu cầu điều chỉnh dữ liệu | CBQ, Chi ủy, CBT | Bảng 8 (ER trên YEUCAUDIEUCHINH), 4.1.4b |
| QTR06 | Giám sát sự kiện (ISR – S) | Quản trị | 6.3 |
| QTR07 | Kiểm tra toàn vẹn dữ liệu | Quản trị | Bảng 7, 9.3 |
| QTR08 | Tác vụ định kỳ – chạy ngay | Quản trị | 6.3 |

## 4. Phân quyền khác Bảng 8

| Chỗ khác | Lý do |
|---|---|
| Chi ủy có Sua + Duyet ở mục 1.3 (DSNGUON) | MAU_THUAN D2 |
| Quản trị chỉ Xem (không C/E/D) NHATKYTHAOTAC, LICHSUDANGNHAP | MAU_THUAN D3 |
| Chi ủy có Duyet kế hoạch phát triển Đảng | MAU_THUAN D5 (đã chốt) |
| Cột Duyet gán theo người ra quyết định của từng chức năng | MAU_THUAN D1 |
