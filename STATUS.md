# STATUS.md – Bảng đối chiếu chức năng – mô đun – trạng thái (theo cột của Bảng 11)

Mỗi ô chỉ ghi **Đầy đủ / Một phần / Chưa làm** kèm lý do trung thực theo kiểm thử và môi trường thực tế.
Cập nhật hoàn tất: Bước 14 (07/12/2026) — **34/34 kiểm thử xUnit đạt xanh**.

## Bảng 11 – theo mô đun

| Mô đun | Chức năng / mục đơn chọn | Bảng dữ liệu | Dữ liệu và xử lý | Giao diện | Ghi chú |
|---|---|---|---|---|---|
| 1. Đăng nhập – tài khoản | Đăng nhập, Đăng xuất, Đổi mật khẩu; Quản lý tài khoản, Lịch sử đăng nhập | NGUOIDUNG, LICHSUDANGNHAP | Đầy đủ: PBKDF2, khóa sau 5 lần sai, cookie HttpOnly 20 phút, chống CSRF, ghi LICHSUDANGNHAP & NHATKYTHAOTAC | Đầy đủ: `TaiKhoan`, `QuanTriTaiKhoan`, `LichSuDangNhap`, `_Layout` | Đã kiểm thử xanh (Bước 3) |
| 2. Phân quyền | Phân quyền | NHOMNGUOIDUNG, QUYEN, PHANQUYEN | Đầy đủ: 5 nhóm, 44 quyền, bộ lọc `[Quyen]`, `PhamViService` lọc theo `PhamViDonVi` | Đầy đủ: `PhanQuyen` ma trận nhóm × quyền + 44/44 mục thực đơn động | Đã kiểm thử 403, lọc đơn vị & reflection 100% Controller (Bước 3, 13) |
| 3. Danh mục học viên, đảng viên | Danh mục học viên, Danh mục đảng viên | HOCVIEN, DANGVIEN | Đầy đủ: CRUD, lọc phạm vi đơn vị, nhập CSV báo lỗi từng dòng, chặn xóa HV đã có hồ sơ | Đầy đủ: `HocVien`, `DangVien` (tìm kiếm, phân trang, nhập CSV) | Đã kiểm thử xanh (Bước 4) |
| 4. Nguồn phát triển Đảng | 1.1, 1.2, 1.3, 1.4 | KETQUAHTRL, DSNGUON, CT_DSNGUON, GIAYCNBD, TIEUCHIXET | Đầy đủ: `XepLoaiService`, `BieuThucTieuChi` an toàn, mã hóa `HinhThucKyLuat`, loại HV còn kỷ luật, duyệt 1.3 khóa DS, 1.4 đối chiếu DS nguồn | Đầy đủ: `TieuChi`, `KetQuaHocTap`, `DanhSachNguon`, `BoiDuong` + mẫu in | Lưu ý `MAU_THUAN.md` H3: `TIEUCHIXET` không có cột `TrangThaiDuyet` (Bước 5) |
| 5. Hồ sơ xin vào Đảng | 1.5–1.8 | DONXIN, LYLICH, CT_LYLICH, NQGIOITHIEUDOAN, GIAYGT | Đầy đủ: kiểm tra GIAYCNBD/nguồn duyệt, mã hóa AES-GCM `LYLICH` & `CT_LYLICH`, ĐV chính thức + 12 tháng, `TrangThaiHoSoService` 8 bước | Đầy đủ: `DonXin`, `LyLich`, `NqGioiThieuDoan`, `GiayGioiThieu` + mẫu in | Đã kiểm thử xanh (Bước 6) |
| 6. Thẩm tra lý lịch, tổng hợp ý kiến | 2.1, 2.2, 2.3 | LYLICH, PHIEUXACMINH, CT_PHIEUXACMINH, TONGHOPYKIEN | Đầy đủ: mã hóa `NoiDungXM`, kết luận thẩm tra, che R* (`CheDuLieuService`), tổng hợp ý kiến | Đầy đủ: `PhieuXacMinh` + mẫu in, `KetLuanThamTra`, `TongHopYKien` | Đã kiểm thử xanh (Bước 7) |
| 7. Xét và quyết định kết nạp | 2.4–2.8 | NQKETNAP, NQDANGUYKN | Đầy đủ: biểu quyết ≥ 2/3, thẩm định, tệp quét ngoài `wwwroot`, hạn 60 ngày làm việc, tạo ĐV dự bị ở lễ kết nạp | Đầy đủ: `NqKetNap`, `NqDangUyKn` | Đã kiểm thử xanh 9.3 (Bước 8) |
| 8. Đảng viên dự bị, công nhận chính thức | 3.1–3.6 | BANTUKD, BANNHANXET, TONGHOPYKIENDB, NQCHINHTHUC, NQDANGUYCT | Đầy đủ: kiểm tra đủ 12 tháng dự bị, quan hệ 1–1 NQ, ≥ 2/3, hạn 30/30 ngày làm việc, cập nhật `NgayChinhThuc` | Đầy đủ: `BanTuKiemDiem`, `BanNhanXet`, `TongHopYKienDb`, `NqChinhThuc`, `NqDangUyCt` | Đã kiểm thử đủ 8 bước trạng thái (Bước 9) |
| 9. Báo cáo, thống kê | 3.7 | CT_DSNGUON, NQDANGUYKN, NQDANGUYCT, KEHOACHPTD | Đầy đủ: tổng hợp theo đơn vị vs chỉ tiêu, hồ sơ tồn 4 khâu, giả danh hóa HMAC (`GiaDanhService`) | Đầy đủ: `BaoCao` + mẫu in HTML + xuất CSV giả danh | Đã kiểm thử xanh (Bước 10) |
| 10. Hỗ trợ ra quyết định | Kế hoạch PTĐ, Theo dõi KH–thực tế, Cảnh báo – thời hạn | KEHOACHPTD, CT_KEHOACHPTD, TIEUCHIXET, CANHBAO, DANHMUCNGAYLE, THAMSO | Đầy đủ: `V_LECH_KEHOACH`, đối chiếu KH–thực tế, hạn 60/30/30, `QuetCanhBaoHostedService` chống trùng, `seed_ra_quyet_dinh.sql` | Đầy đủ: `KeHoach`, `KeHoachThucTe`, `CanhBao` (chạy quét ngay & xác nhận xử lý) | Tái hiện đúng 2 bảng 7.3 (Bước 11) |
| 11. Nhật ký, giám sát (ISR) | Nhật ký thao tác, Kiểm tra toàn vẹn, Giám sát, Phân tích nguồn (I), Thu thập bổ sung (R), Sao lưu/phục hồi, Tác vụ định kỳ | NHATKYTHAOTAC, SUKIENGIAMSAT, YEUCAUDIEUCHINH, THAMSO | **Một phần** về mã hóa tệp sao lưu: `NhatKyService` chuỗi băm, `MaKiemTraService`, `GiamSatService` (quy tắc >50 lý lịch/10p = 80đ, sai ĐN, ngoài giờ), `PhanTichIsrService` (I & R), `SaoLuuService` + `SaoLuuHostedService` + `TacVuDinhKy` chạy tốt; riêng `BACKUP ... WITH ENCRYPTION` bị giới hạn trên SQL Server Express/LocalDB (`db/saoluu.sql`) | Đầy đủ: `NhatKy` (Index, ToanVen), `GiamSat`, `PhanTich`, `ThuThapBoSung` (kèm mẫu in), `SaoLuu`, `TacVuDinhKy` | Đã kiểm thử quy tắc ISR 80đ & luồng R (Bước 12) |
| 12. Quyền riêng tư & Ngoại tuyến | Hồ sơ của tôi, Tiến trình 8 bước, Gửi & Xử lý yêu cầu điều chỉnh, Giới hạn lưu trữ 24 tháng, Đồng bộ ngoại tuyến | HOCVIEN, LYLICH, CT_LYLICH, CT_PHIEUXACMINH, YEUCAUDIEUCHINH, NQKETNAP, SUKIENGIAMSAT | Đầy đủ: chỉ đọc che R*, chống tự duyệt, từ chối bắt buộc lý do, `MoKhoaTamThucThiAsync` mở khóa tạm sửa bản ghi khóa & tính lại `MaKiemTra`, `GioiHanLuuTruService` xóa trường nhạy cảm quá 24 tháng, `DongBoService` xử lý xung đột theo `SoPhienBan` & IndexedDB/WebCrypto | Đầy đủ: `HoSoCuaToi` (`Index`, `TienTrinh`, `GuiYeuCau`, `KhongLienKet`), `YeuCauDieuChinh` (`Index`, `Tao`, `XuLy`), `DongBo` + `wwwroot/js/ngoaituyen.js` | Đã kiểm thử đầy đủ điều chỉnh khóa, xóa 24 tháng, xung đột 10.3 Máy A/B & E2E (Bước 13, 14) |

## Lịch sử các bước

| Bước | Nội dung | Build | Test |
|---|---|---|---|
| 0 | Đọc tài liệu, MAU_THUAN.md, PLAN.md | — | — |
| 1 | Khung dự án, CSDL (schema + bosung + trigger + seed), Models, AppDbContext | Xanh | 6/6 xanh |
| 2 | Nền tảng bảo mật (PBKDF2, AES-256-GCM, HMAC), chuỗi băm nhật ký, MaKiemTra, Ngày làm việc, GiaoDichServiceBase | Xanh | 11/11 xanh |
| 3 | Mô đun 1 & 2: Đăng nhập, Tài khoản, Phân quyền `[Quyen]`, `PhamViService`, `_Layout` + thực đơn động | Xanh | 15/15 xanh |
| 4 | Mô đun 3: Danh mục học viên, đảng viên (CRUD, phân trang, lọc đơn vị, nhập CSV báo lỗi từng dòng) | Xanh | 17/17 xanh |
| 5 | Mô đun 4: Nguồn PTĐ 1.1–1.4 (`BieuThucTieuChi` an toàn, mã hóa kỷ luật, đề xuất nguồn, thông qua khóa 1.3, bồi dưỡng 1.4, mẫu in) | Xanh | 20/20 xanh |
| 6 | Mô đun 5: Hồ sơ xin vào Đảng 1.5–1.8 (mã hóa AES-GCM `LYLICH` & `CT_LYLICH`, ĐV chính thức 12 tháng, 8 bước trạng thái) | Xanh | 21/21 xanh |
| 7 | Mô đun 6: Thẩm tra lý lịch & tổng hợp ý kiến 2.1–2.3 (mã hóa `NoiDungXM`, che R*, mẫu in phiếu xác minh) | Xanh | 22/22 xanh |
| 8 | Mô đun 7: Xét & quyết định kết nạp 2.4–2.8 (≥ 2/3, tệp quét ngoài wwwroot, hạn 60 ngày, kịch bản 9.3, tạo ĐV dự bị) | Xanh | 23/23 xanh |
| 9 | Mô đun 8: Đảng viên dự bị & công nhận chính thức 3.1–3.6 (12 tháng dự bị, luồng 8 bước/13 trạng thái) | Xanh | 24/24 xanh |
| 10 | Mô đun 9: Báo cáo thống kê 3.7 (tổng hợp đơn vị, hồ sơ tồn 4 khâu, xuất CSV giả danh HMAC) | Xanh | 25/25 xanh |
| 11 | Mô đun 10: Hỗ trợ ra quyết định (`V_LECH_KEHOACH`, cảnh báo chống trùng, `QuetCanhBaoHostedService`, tái hiện 7.3) | Xanh | 26/26 xanh |
| 12 | Mô đun 11 ISR: Nhật ký, kiểm tra chuỗi băm & MaKiemTra, giám sát quy tắc/rủi ro, phân tích `V_TONGHOP_NGUON`, thu thập bổ sung, sao lưu & tác vụ định kỳ | Xanh | 28/28 xanh |
| 13 | Mô đun 12 Quyền riêng tư & Ngoại tuyến: Hồ sơ của tôi, quy trình yêu cầu điều chỉnh (chống tự duyệt + mở khóa tạm), xóa trường nhạy cảm 24 tháng, đồng bộ ngoại tuyến IndexedDB + AES-GCM, kiểm tra 100% Controller | Xanh | 32/32 xanh |
| 14 | Kiểm thử E2E toàn chu trình + Đo tải LocalDB + Đo dung lượng `sp_spaceused` + Tài liệu hoàn chỉnh (`KET_QUA_DO_TAI.md`, `DUNG_LUONG.md`, `STATUS.md`, `README.md`) | Xanh | **34/34 xanh** |
