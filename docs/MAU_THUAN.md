# MÂU THUẪN VÀ THIẾU SÓT GIỮA CÁC PHẦN CỦA BÁO CÁO NHÓM 8

Tài liệu này ghi các chỗ báo cáo (`docs/BaoCao_Nhom8.md`) tự mâu thuẫn, mâu thuẫn với `db/schema.sql`, hoặc chưa đủ rõ để lập trình. Mỗi mục ghi: **nơi** xảy ra, **chọn gì** trong chương trình, **vì sao**, và **đề nghị sửa báo cáo**.

Nguyên tắc chung (theo CLAUDE.md): khi hai nơi trong báo cáo mâu thuẫn thì **từ điển dữ liệu (mục 3.3 + Phụ lục B) thắng**. Mọi cột/bảng thêm ngoài từ điển nằm trong `db/bosung.sql` và được liệt kê ở `docs/BO_SUNG.md`.

Trạng thái: lập ở Bước 0 (07/12/2026). Các mục đánh dấu **[CẦN NHÓM CHỐT]** là chỗ tôi đã chọn phương án mặc định nhưng nhóm nên xác nhận.

---

## A. Lỗi trong lược đồ CSDL

### A1. Cột tính `TyLeTanThanh` bị tràn số khi số phiếu ≥ 10 (lỗi nghiêm trọng)
- **Nơi:** `db/schema.sql`, cột `TyLeTanThanh` của NQGIOITHIEUDOAN, NQKETNAP, NQDANGUYKN, NQCHINHTHUC, NQDANGUYCT: `CAST(SoTanThanh AS DECIMAL(5,4)) / NULLIF(...)`.
- **Vấn đề:** DECIMAL(5,4) chỉ chứa giá trị tối đa 9,9999. Đã thử trên LocalDB: chèn 8/9 thành công; chèn 11/12 báo lỗi `Arithmetic overflow error converting smallint to data type numeric`. Vì cột là PERSISTED nên **mọi nghị quyết có từ 10 phiếu tán thành trở lên đều không lưu được**, kể cả tình huống 11/12 của mục 9.3.
- **Chọn:** trong `db/bosung.sql` xóa rồi tạo lại cột **cùng tên** với công thức `CAST(SoTanThanh AS DECIMAL(9,4)) / NULLIF(Tong,0)` (không đổi tên trường, không sửa `schema.sql`).
- **Đề nghị sửa báo cáo:** mục 4.3 ghi rõ kiểu của TyLeTanThanh là DECIMAL(9,4) hoặc "tỷ lệ 0..1, 4 chữ số thập phân".

### A3. CHECK giới tính từ chối "Nữ"
- **Nơi:** `schema.sql`, `CK_HOCVIEN_1 CHECK (GioiTinh IN ('Nam','Nữ'))` – chuỗi không có tiền tố `N`.
- **Vấn đề:** đã thử với cả collation `SQL_Latin1_General_CP1_CI_AS` và `Vietnamese_100_CI_AS`: `'Nữ'` bị đổi thành `'N?'`, nên giá trị `N'Nữ'` không khớp → **không nhập được học viên nữ**.
- **Chọn:** `bosung.sql` (BS02) tạo lại ràng buộc cùng tên với `N'Nam', N'Nữ'`.
- **Đề nghị sửa báo cáo:** khi in lược đồ T-SQL kèm báo cáo, dùng `N'...'` cho chuỗi tiếng Việt.

### A2. Chạy `schema.sql` cần bật QUOTED_IDENTIFIER
- Cột tính PERSISTED đòi hỏi `SET QUOTED_IDENTIFIER ON`. `sqlcmd` mặc định tắt → phải chạy `sqlcmd -I`. Script `db/tao_csdl.ps1` sẽ dùng `-I`. (Không phải mâu thuẫn báo cáo, ghi để nhóm biết khi chạy tay.)

---

## B. Bảng YEUCAUDIEUCHINH

### B1. Tên trường ở mục 4.1.4b khác từ điển (Phụ lục B)
- **Nơi:** mục 4.1.4b ghi `TenBang, MaBanGhi, NoiDungDeNghi, TrangThai`, `NguoiDuyet ≠ NguoiTao`, "bắt buộc nhập lý do". Từ điển chỉ có `MaYC, MaHV, BangDuLieu, TruongDuLieu, NoiDungDeNghi, TrangThai, MaNDXuLy, NgayXuLy`.
- **Chọn:**
  - `TenBang` → dùng `BangDuLieu` (từ điển thắng). `NguoiDuyet` → dùng `MaNDXuLy`.
  - **Thêm** (ở `bosung.sql`): `MaBanGhi`, `NguoiTao` (không có thì không chặn tự duyệt được), `LyDoTuChoi` (không có thì không lưu được lý do bắt buộc).
- **Đề nghị sửa báo cáo:** mục 4.1.4b dùng đúng tên từ điển; Phụ lục B bổ sung 3 trường trên.

### B2. Mục 6.4 (R) thêm trường nhưng từ điển chưa có
- **Nơi:** 6.4 ghi "thêm trường NguonYeuCau (cảnh báo / học viên / cán bộ) và HanTraLoi; liên kết CANHBAO.MaCB". Phụ lục B không có.
- **Chọn:** thêm `NguonYeuCau`, `HanTraLoi`, `MaCB` (FK CANHBAO) ở `bosung.sql`.
- **Đề nghị sửa báo cáo:** Phụ lục B bổ sung.

### B3. Giá trị đề nghị lẫn với minh chứng **[CẦN NHÓM CHỐT]**
- `NoiDungDeNghi` = "Giá trị đề nghị và minh chứng" trong một ô 500 ký tự. Bước 4 của 4.1.4b yêu cầu hệ thống **tự cập nhật bảng gốc** khi đồng ý → cần giá trị mới tách riêng.
- **Chọn mặc định:** không thêm cột; khi duyệt "Đồng ý", người duyệt nhập lại giá trị áp dụng trên màn hình duyệt (đã đọc minh chứng), giá trị đó được ghi vào nhật ký. Phương án khác: thêm cột `GiaTriDeNghi`.

### B4. `TrangThai` 0/1/2
- Từ điển: 0 Chờ / 1 Chấp nhận / 2 Từ chối. Khớp 4.1.4b. Không mâu thuẫn, chỉ ghi để dùng thống nhất.

---

## C. Trường kiểm soát (mục 4.3) và SoPhienBan

### C1. `SoPhienBan` có ở mục 10.1, 10.3 và `schema.sql` nhưng không có ở mục 4.3
- **Nơi:** mục 4.3 liệt kê **6** trường kiểm soát (TrangThaiDuyet, NguoiTao, NgayTao, NguoiSua, NgaySua, MaKiemTra); Bảng 10 ghi "Thêm 6 trường kiểm soát". Mục 10.1 ("khóa lạc quan theo số phiên bản") và 10.3 ("mỗi bản ghi có số phiên bản", "phiên bản 3 → 4") cần số phiên bản. `schema.sql` đã có `SoPhienBan INT NOT NULL DEFAULT 0` → **7** trường.
- **Chọn:** giữ `SoPhienBan` (theo schema.sql, CLAUDE.md).
- **Đề nghị sửa báo cáo:** mục 4.3 và Bảng 10 sửa thành 7 trường, có SoPhienBan.

### C2. Bảng không có `SoPhienBan` nhưng vẫn có form sửa
- HOCVIEN, DANGVIEN, KETQUAHTRL, GIAYGT, các bảng CT_*, KEHOACHPTD, TIEUCHIXET không có SoPhienBan. Bước 13 yêu cầu "khóa lạc quan cho mọi form sửa".
- **Chọn:** với các bảng này dùng khóa lạc quan theo **giá trị gốc** (EF Core concurrency token trên các cột nghiệp vụ), không thêm cột.

### C3. Giá trị `TrangThaiDuyet` chưa được báo cáo định nghĩa
- Mục 4.3 không nêu miền giá trị; 4.1.4a chỉ nói "Đã duyệt"; Phụ lục B (KEHOACHPTD) nói "Dự thảo / đã duyệt" (2 giá trị).
- **Chọn:** thống nhất 0 nháp, 1 đã nhập (mặc định), 2 đã thẩm định, 3 đã duyệt – khóa (theo schema.sql CHECK 0..3 và CLAUDE.md). KEHOACHPTD: 0/1 = dự thảo, 3 = đã duyệt (khóa). Thêm CHECK 0..3 cho KEHOACHPTD ở bosung.sql.
- **Đề nghị sửa báo cáo:** mục 4.3 thêm bảng giá trị TrangThaiDuyet.

### C4. GIAYGT không có trường kiểm soát **[ĐÃ CHỐT 07/12/2026: giữ theo báo cáo]**
- Mục 4.3 không liệt kê "giấy giới thiệu" trong các bảng giao dịch (schema.sql cũng không có), nhưng GIAYGT là chứng từ nghiệp vụ, là một điều kiện của luồng 4.1.4a bước 3, và có thể bị sửa sau khi lập.
- **Chọn:** **không** thêm (giữ đúng báo cáo). GIAYGT vẫn ghi nhật ký thao tác đầy đủ nhưng không có MaKiemTra/khóa → sửa trực tiếp trong CSDL không bị phát hiện; ghi rõ giới hạn này ở STATUS.md.

### C5. Bảng chi tiết (CT_DSNGUON, CT_LYLICH, CT_PHIEUXACMINH) không có TrangThaiDuyet
- Khi bản ghi cha đã khóa, bản ghi con vẫn sửa được → lỗ hổng (ví dụ đổi danh sách học viên trong danh sách nguồn đã duyệt).
- **Chọn:** trigger trên bảng con từ chối INSERT/UPDATE/DELETE nếu bản ghi cha có TrangThaiDuyet = 3 (không thêm cột). MaKiemTra của bản ghi cha tính gộp cả các dòng con.

### C6. MaKiemTra tính trên giá trị rõ hay bản mã
- Báo cáo không nói. **Chọn:** tính trên **giá trị đang lưu** (với trường mã hóa là bản mã), để chức năng quét toàn vẹn chạy được mà không cần giải mã.

---

## D. Phân quyền (Bảng 8) và hệ thống đơn chọn (Bảng 6)

### D1. Bảng 8 dùng C/E/R/D theo **bảng**, còn PHANQUYEN có Xem/Them/Sua/Xoa/**Duyet** theo **quyền = mục đơn chọn**
- **Chọn:** ánh xạ C→Them, E→Sua, R→Xem, D→Xoa. Mỗi mục đơn chọn (QUYEN) gắn với các bảng nó ghi; PHANQUYEN của mục đó lấy từ Bảng 8 của bảng chính. `Duyet` (Bảng 8 không có) gán cho người ra quyết định theo chương 2:
  - Chi ủy: Duyet ở 1.3 (DSNGUON), 2.4 (NQKETNAP), 3.4 (NQCHINHTHUC), các mục 1.5–1.8, 2.3, 3.1–3.3.
  - Cán bộ tổ chức: Duyet ở 2.1/2.2 (phiếu xác minh, kết luận), 2.6–2.7 (NQDANGUYKN), 3.5–3.6 (NQDANGUYCT).
  - Cán bộ quản lý HV: Duyet ở 1.4 (GIAYCNBD).
- **Đề nghị sửa báo cáo:** mục 4.2.1 thêm cột "Duyệt" hoặc chú thích cách ánh xạ.

### D2. Chi ủy chỉ có R trên DSNGUON nhưng chức năng 1.3 phải ghi
- 1.3 (Chi ủy) ghi `YKienChiBo`, `NgayThongQua` và khóa danh sách, nhưng Bảng 8 cho Chi ủy chỉ **R** trên DSNGUON.
- **Chọn:** Chi ủy có **E + Duyet** trên mục 1.3 (chỉ được sửa 2 trường YKienChiBo, NgayThongQua và duyệt).
- **Đề nghị sửa báo cáo:** Bảng 8 dòng DSNGUON cột Chi ủy: "R, E (1.3)".

### D3. Quản trị có CERD trên NHATKYTHAOTAC, LICHSUDANGNHAP — trái với Bảng 7 và 6.3
- Bảng 7, mục 6.3: "tài khoản ứng dụng không được sửa, xóa nhật ký". Bảng 8 lại cho Quản trị C, E, D trên NHATKYTHAOTAC, LICHSUDANGNHAP.
- **Chọn:** hai bảng này chỉ **R** cho Quản trị; dòng mới do hệ thống tự ghi; trigger + quyền SQL chặn UPDATE/DELETE. Áp dụng tương tự cho SUKIENGIAMSAT.
- **Đề nghị sửa báo cáo:** Bảng 8 sửa thành R cho NHATKYTHAOTAC, LICHSUDANGNHAP.

### D4. SUKIENGIAMSAT không có trong Bảng 8
- **Chọn:** Quản trị R. Các nhóm khác "--".

### D5. Ai duyệt KEHOACHPTD **[ĐÃ CHỐT 07/12/2026: theo mục 7.1 – cấp ủy duyệt]**
- Mục 7.1: "cán bộ tổ chức lập, cấp ủy duyệt". Hệ thống không có nhóm người dùng "cấp ủy/đảng ủy"; Bảng 8 cho Chi ủy chỉ R trên KEHOACHPTD.
- **Chọn:** cán bộ tổ chức lập (C/E), **Chi ủy (cấp ủy) có quyền Duyet** trên mục "Kế hoạch phát triển Đảng", chỉ với kế hoạch thuộc đơn vị mình; người duyệt ≠ người lập. Bảng 8 giữ R cho Chi ủy (Bảng 8 không có cột Duyệt).

### D6. Bảng 6 thiếu các mục đơn chọn mà các chương khác yêu cầu
| Mục cần thêm | Căn cứ | Nhóm |
|---|---|---|
| Xử lý yêu cầu điều chỉnh | Bảng 8 (CBQ, Chi ủy, CBT có ER trên YEUCAUDIEUCHINH), 4.1.4b | CBQ, Chi ủy, CBT |
| Xác nhận xử lý cảnh báo | 6.3 | CBT (và Chi ủy xem) |
| Cảnh báo trên màn hình chính | 6.3 (chi ủy, CBT, quản trị) | Chi ủy, CBT, Quản trị |
| Giám sát (sự kiện, điểm rủi ro) | 6.3 | Quản trị |
| Phân tích tổng hợp nguồn (I) | 6.2 | CBT |
| Yêu cầu thu thập bổ sung (R) | 6.4 | CBT |
| Kiểm tra toàn vẹn (chuỗi băm, MaKiemTra) | Bảng 7, 9.3 | Quản trị |
| Quét cảnh báo – chạy ngay | 6.3 (tác vụ định kỳ) | Quản trị |
- **Chọn:** thêm các mục trên vào thực đơn, ghi ở BO_SUNG.md. Không thay 40 mục gốc của Bảng 6.

### D7. Mã quyền "C..." chưa được định nghĩa
- Phụ lục B: `MaQuyen` = "mã đơn chọn (C...)"; mục 11.2 nhắc "C5" nhưng báo cáo không có bảng mã đơn chọn.
- **Chọn:** tự đặt mã theo dạng `HT01` (dùng chung), `CBQ01..`, `CUY01..`, `CBT01..`, `HVI01..`, `QTR01..` (≤ 10 ký tự); danh sách ở `db/seed.sql` và BO_SUNG.md.
- **Đề nghị sửa báo cáo:** thêm bảng mã đơn chọn vào 4.1.2; sửa "C5" ở 11.2 thành mã thật.

### D8. Tham chiếu mục không tồn tại
- 11.2 RT3 tham chiếu "Mục 4.2.2.1 (R*)" → thực tế là 4.2.1. Phụ lục B tham chiếu "mục 4.3.1 và 4.3.2.3" → báo cáo chỉ có 4.3. Đề nghị sửa số mục.

---

## E. Người dùng, phạm vi đơn vị, đăng nhập

### E1. `MatKhauHash CHAR(97)` ghi "Argon2id/PBKDF2"
- **Chọn:** PBKDF2-HMAC-SHA256 (có sẵn trong .NET, không cần thư viện ngoài), định dạng `salt_hex(32)$hash_hex(64)` = đúng 97 ký tự (salt 16 byte, băm 32 byte). Định dạng này **không lưu số vòng lặp** → số vòng lặp là hằng cấu hình (mặc định 600.000 theo khuyến nghị OWASP cho SHA-256); đổi số vòng lặp sau này sẽ làm mất hiệu lực mật khẩu cũ.
- **Đề nghị sửa báo cáo:** Phụ lục B bỏ "Argon2id/", ghi rõ định dạng.

### E2. `PhamViDonVi` chỉ chứa một đơn vị; cán bộ cấp Học viện cần xem toàn bộ
- **Chọn:** `PhamViDonVi = NULL` nghĩa là toàn Học viện (chỉ dành cho CBT, Quản trị); các nhóm khác bắt buộc có giá trị. Ghi BO_SUNG.md.

### E3. DANGVIEN không có `DonVi`, chỉ có `ChiBo` → không lọc theo đơn vị được **[CẦN NHÓM CHỐT]**
- **Chọn mặc định:** quy ước mỗi đơn vị (đại đội) có một chi bộ cùng tên; lọc DANGVIEN theo `ChiBo = PhamViDonVi`. Dữ liệu mẫu tuân theo quy ước này.

### E4. Không có liên kết giữa HOCVIEN và DANGVIEN **[ĐÃ CHỐT 07/12/2026]**
- Chức năng 2.8 "tự tạo bản ghi DANGVIEN dự bị"; BANTUKD, BANNHANXET, TONGHOPYKIENDB lại dùng `MaHV` cho đảng viên dự bị. DANGVIEN không có `MaHV` → không biết đảng viên nào là học viên nào.
- **Nhóm chốt: MaDV khác MaHV** (mã đảng viên là mã riêng, không dùng lại mã học viên).
- **Chọn:** `bosung.sql` thêm `DANGVIEN.MaHV CHAR(10) NULL`, FK → HOCVIEN, UNIQUE có lọc (`WHERE MaHV IS NOT NULL`: một học viên ứng với tối đa một đảng viên). Đảng viên không phải học viên (cán bộ, giảng viên) để NULL. Khi ghi lễ kết nạp (2.8), hệ thống sinh MaDV mới theo dạng `DV` + số thứ tự và ghi MaHV tương ứng.
- **Đề nghị sửa báo cáo:** mục 3.2 (mô hình quan hệ) và 3.3 (từ điển DANGVIEN) thêm trường MaHV (khóa ngoại); ERD thêm liên kết HỌC VIÊN 1 – 0..1 ĐẢNG VIÊN.

### E5. `TrangThai` NGUOIDUNG 0/1/2 = hoạt động / khóa / tạm khóa
- **Chọn:** sai 5 lần → 2 (tạm khóa, quản trị mở); quản trị khóa hẳn → 1.

### E6. Đăng nhập sai với tên không tồn tại
- `LICHSUDANGNHAP.MaND` NOT NULL + FK → không ghi được lần thử với tên đăng nhập không tồn tại. **Chọn:** ghi vào SUKIENGIAMSAT (MaND = NULL) để giám sát.

### E7. Tác vụ hệ thống cần MaND
- `NHATKYTHAOTAC.MaND` NOT NULL, nhưng tác vụ nền (quét cảnh báo, xóa dữ liệu sau 24 tháng) không có người dùng. **Chọn:** tạo tài khoản hệ thống `HETHONG` (nhóm QTR, TrangThai = 1, không đăng nhập được) trong seed.

### E8. `LICHSUDANGNHAP.KetQua`: 1 thành công, 0 thất bại (từ điển không nêu giá trị số).

---

## F. Nhật ký và mã hóa

### F1. Thứ tự ghép chuỗi băm nhật ký **[ĐÃ CHỐT 07/12/2026: theo từ điển]**
- Phụ lục B: `HashDong = SHA-256(nội dung dòng + HashTruoc)`. CLAUDE.md/PROMPT bước 2: `SHA256(HashTruoc + nội dung)`.
- **Chọn:** theo **từ điển** (Phụ lục B) (nội dung + HashTruoc), nội dung = `MaND|ThoiGian(ISO 8601, 7 số lẻ)|BangDuLieu|KhoaBanGhi|HanhDong|GiaTriCu|GiaTriMoi`. Dòng đầu tiên: HashTruoc = 64 ký tự '0'. Độ an toàn hai cách như nhau.

### F2. Bản mã AES-GCM không vừa độ rộng cột
- Bản mã lưu dạng Base64 `nonce.tag.cipher`: thêm ≈ 42 ký tự và tăng 4/3 độ dài (UTF-8 tiếng Việt 1–3 byte/ký tự).
  - `LYLICH.TonGiao`, `CT_LYLICH.TonGiaoTN` NVARCHAR(30) → không chứa nổi cả "Không" (≈ 50 ký tự bản mã).
  - `LYLICH.NoiO`, `CT_LYLICH.NoiO` NVARCHAR(200), `CT_PHIEUXACMINH.NoiDungXM` NVARCHAR(1000), `KETQUAHTRL.HinhThucKyLuat` NVARCHAR(100) → tràn khi nội dung dài.
  - `LichSuBanThan`, `LichSuChinhTri` NVARCHAR(MAX) → đủ.
- **Chọn:** `bosung.sql` nới các cột trên thành NVARCHAR(MAX) (hoặc độ dài tính sẵn); ứng dụng vẫn kiểm tra độ dài **bản rõ** theo từ điển (30, 200, 1000, 100). Giữ nguyên tên.
- **Đề nghị sửa báo cáo:** mục 3.3/4.3 ghi kiểu lưu bản mã; mục 3.4 tính lại dung lượng các cột này.

### F3. AAD của AES-GCM
- 11.2: "AAD là số lý lịch". Nếu chỉ dùng số lý lịch thì tráo bản mã giữa hai thân nhân trong **cùng** lý lịch, hoặc giữa TonGiao ↔ NoiO, vẫn giải mã được.
- **Chọn:** AAD = `TenBang|KhoaBanGhi|TenTruong` (khóa bản ghi chứa số lý lịch; CT_LYLICH dùng `SoLyLich|STT`; KETQUAHTRL dùng `MaHV|NamHoc|HocKy`). Vẫn đáp ứng thử nghiệm 11.3 (tráo LL0101 ↔ LL0102 bị từ chối) và chặt hơn.

### F4. Danh sách trường mã hóa ở Bảng 7 và 11.2 khác nhau
- Bảng 7 chỉ nêu LYLICH, CT_LYLICH; 11.2 thêm CT_PHIEUXACMINH.NoiDungXM và KETQUAHTRL.HinhThucKyLuat. **Chọn:** theo 11.2 (đầy đủ hơn). Đề nghị Bảng 7 bổ sung.

### F5. Sao lưu mã hóa trên LocalDB
- 11.2 RT1 yêu cầu "sao lưu mã hóa". LocalDB là bản **Express** (đã kiểm tra: `Express Edition (64-bit)`, 15.0.4382.1); `BACKUP ... WITH ENCRYPTION` không được hỗ trợ trên Express. **Chọn:** sẽ thử ở bước 12; nếu không được thì mã hóa tệp .bak bằng AES-GCM ở lớp ứng dụng sau khi sao lưu, và ghi giới hạn vào STATUS.md.

### F6. Nhật ký chỉ giữ trực tuyến 12 tháng (mục 3.4) nhưng không ai được xóa nhật ký
- **Chọn:** chương trình không xóa nhật ký. Lưu trữ/di chuyển nhật ký cũ là việc của quản trị CSDL ngoài ứng dụng (ghi trong README).

---

## G. Luồng trạng thái hồ sơ, thời hạn, cảnh báo

### G1. "8 trạng thái" thực chất là 13 trạng thái trong 8 bước chuyển
- 4.1.4a có 8 bước nhưng liệt kê 13 trạng thái: Chưa vào nguồn, Trong nguồn, Đã bồi dưỡng, Đã nộp hồ sơ, Đang thẩm tra, Hoàn tất thẩm tra, Chi bộ đề nghị kết nạp, Đảng ủy CS đề nghị kết nạp, Đảng viên dự bị, Đang xét chính thức, Chi bộ đề nghị chính thức, Đảng ủy CS đề nghị chính thức, Đảng viên chính thức.
- **Chọn:** cài đủ 13 trạng thái, nhóm theo 8 bước để hiển thị tiến trình.

### G2. "Đang thẩm tra" khi không có phiếu xác minh bổ sung
- Phiếu xác minh là **bổ sung** (không bắt buộc) nhưng 4.1.4a coi việc lập phiếu là điều kiện "Đang thẩm tra". **Chọn:** Đang thẩm tra = đã nộp đủ hồ sơ, có ≥ 1 phiếu nhưng chưa có KetLuanThamTra; có KetLuanThamTra thì Hoàn tất thẩm tra (kể cả không có phiếu).

### G3. Mốc bắt đầu 12 tháng dự bị
- NQKETNAP.NgayLeKetNap: "bắt đầu 12 tháng dự bị"; PROMPT bước 9: "tính từ ngày kết nạp". **Chọn:** tính từ `NgayLeKetNap`; `DANGVIEN.NgayVaoDang` = NgayLeKetNap.

### G4. Cách đếm ngày làm việc
- Đã kiểm tra lại bảng thứ hai mục 7.3: số liệu khớp khi đếm các ngày làm việc trong khoảng **(ngày bắt đầu, ngày tính]** (không tính ngày bắt đầu) và **không trừ ngày lễ** (76, 45, 51, 24, 36 — đúng cả 5 dòng).
- Nếu trừ ngày lễ 01–02/9/2026 thì HV000006 còn 74 chứ không phải 76.
- **Chọn:** hàm đếm theo (bắt đầu, kết thúc], có trừ ngày lễ trong DANHMUCNGAYLE. Test tái hiện 7.3 chạy với danh sách ngày lễ rỗng (đúng như báo cáo ghi "chưa trừ ngày lễ"), thêm một test khác có ngày lễ.
- "Còn ≤ 10 ngày": còn = hạn − đã qua; 0..10 → mức 2; đã qua > hạn → quá hạn, mức 3.

### G5. Độ lệch kế hoạch khi chưa làm và chưa tới mốc
- 7.2: độ lệch = ngày thực tế (hoặc hôm nay) − mốc. Bảng 7.3: HV000007 (mốc 15/12/2026, chưa xét, ngày tính 04/12/2026) ghi **0** chứ không phải −11; còn hồ sơ đã làm sớm vẫn ghi số âm (−2, −5).
- **Chọn:** chưa làm → `max(0, hôm nay − mốc)`; đã làm → `ngày thực tế − mốc` (có thể âm).
- **Đề nghị sửa báo cáo:** 7.2 ghi rõ quy tắc này.

### G6. Hai bảng thử nghiệm 7.3 dùng cùng mã học viên với trạng thái không tương thích
- Bảng 1: HV000006–HV000010 "chưa xét kết nạp". Bảng 2: HV000006–HV000008 đã có nghị quyết chi bộ từ 08–10/2026, HV000009–HV000010 đã ở giai đoạn công nhận chính thức. Không thể có cùng lúc trong một CSDL.
- **Chọn:** test xUnit tái hiện **từng bảng như một kịch bản riêng** (giữ đúng mã như báo cáo). Seed `db/seed_ra_quyet_dinh.sql` dùng mã HV000001–HV000012 cho bảng 1 và mã khác (HV000106–HV000110) cho bảng 2 để demo cùng lúc trên một CSDL.
- **Đề nghị sửa báo cáo:** đổi mã học viên ở bảng 2.

### G7. Mức cảnh báo 0 trong khi CHECK của CANHBAO là 1..3
- **Chọn:** mức 0 không sinh dòng CANHBAO. Khâu **đã hoàn thành** có lệch chỉ hiện trong thống kê (V_LECH_KEHOACH), không sinh CANHBAO ("mức 1, chỉ thống kê" ở 7.3). Khâu **chưa hoàn thành** sinh CANHBAO mức 1–3.
- `CANHBAO.TrangThai`: 0 mới, 1 đã xử lý (từ điển không nêu số).

### G8. Ánh xạ mốc kế hoạch ↔ ngày thực tế
| Mốc (CT_KEHOACHPTD) | Ngày thực tế dùng |
|---|---|
| MocBoiDuong | GIAYCNBD.DenNgay (nếu rỗng thì NgayCap) |
| MocNopHoSo | DONXIN.NgayTiepNhan |
| MocThamTra | LYLICH.NgayThamTra |
| MocXetKetNap | NQKETNAP.NgayHop |
| MocQuyetDinh | NQDANGUYKN.NgayQDKetNap |
- NQKETNAP.NgayLeKetNap, NQCHINHTHUC.NgayHop, NQDANGUYCT.NgayQDChinhThuc (7.1) không có mốc kế hoạch tương ứng → chỉ dùng cho **cảnh báo thời hạn theo quy định**.

### G9. Biểu quyết: SoTanThanh so với SoCoMat; ngưỡng 2/3 **[ĐÃ CHỐT 07/12/2026: giữ theo báo cáo]**
- Từ điển: `SoCoMat ≤ Tổng`, `SoTanThanh ≤ Tổng` (không có `SoTanThanh ≤ SoCoMat`). PROMPT bước 6 nhắc `SoTanThanh ≤ SoCoMat`.
- **Chọn:** CHECK trong CSDL giữ đúng từ điển (`SoCoMat ≤ Tong`, `SoTanThanh ≤ Tong`), **không thêm CHECK 2/3**. Ngưỡng ≥ 2/3 kiểm ở lớp chương trình, đúng Bảng 7 ("kiểm tra ở chức năng 2.4, 2.6, 3.4, 3.5"), so sánh bằng số nguyên `SoTanThanh*3 >= Tong*2`. Lớp chương trình kiểm thêm `SoTanThanh ≤ SoCoMat`. Giới hạn: sửa trực tiếp CSDL trước khi bản ghi bị khóa không bị CHECK chặn (chỉ MaKiemTra phát hiện) – ghi ở STATUS.md.

---

## H. Khác

### H1. Mã học viên mẫu 8 ký tự trong cột CHAR(10)
- Báo cáo dùng "HV000001" (8 ký tự) cho `MaHV CHAR(10)` → SQL Server đệm thêm 2 khoảng trắng; so sánh trong C# sẽ sai nếu không cắt. **Chọn:** giữ mã như báo cáo, EF Core cắt khoảng trắng cuối (value converter) cho mọi cột CHAR.

### H2. Ngưỡng xếp loại học tập chưa có
- 1.1 "xếp loại" nhưng báo cáo không nêu ngưỡng. **Chọn:** đặt ngưỡng trong THAMSO (bước 5), ghi BO_SUNG.md.

### H3. TIEUCHIXET không có trạng thái duyệt
- 8.3: "Sửa tiêu chí (TIEUCHIXET) phải được cấp ủy duyệt, có nhật ký" nhưng TIEUCHIXET không có TrangThaiDuyet. **Chọn mặc định:** chỉ ghi nhật ký mọi thay đổi, không thêm trạng thái duyệt; ghi rõ ở STATUS.md là "Một phần".

### H4. Số liệu thử nghiệm (mục 4.1.1, 5.2, 10.2, 11.3) đo trên SQLite
- Báo cáo thiết kế SQL Server nhưng số liệu đo/kiểm thử bằng kịch bản Python trên SQLite; Bảng 11 ghi "Đầy đủ … đã kiểm thử" cho lớp dữ liệu dựa trên SQLite. Chương trình này đo lại trên SQL Server LocalDB (bước 14); nhóm cần cập nhật 5.2, 10.2, 11.3 theo kết quả mới.

### H5. Bảng 8: NQKETNAP – Chi ủy "CER" nhưng 2.8 (Chi ủy) cũng ghi NgayLeKetNap và tạo DANGVIEN
- Khớp (Chi ủy có E trên NQKETNAP, CERD trên DANGVIEN). Không mâu thuẫn; ghi để đối chiếu.
