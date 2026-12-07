# PROMPT.md – 14 bước xây dựng chương trình cho báo cáo Nhóm 8

Cách dùng: mở thư mục `QuanLyHoSoPhatTrienDang` trong VS Code → mở Terminal → chạy `claude` → dán **từng bước** dưới đây (mỗi lần một bước). Claude Code tự đọc `CLAUDE.md`. Sau mỗi bước làm phần "Bạn kiểm tra" rồi mới sang bước tiếp.

Yêu cầu cài sẵn: .NET 8 SDK, SQL Server LocalDB (đi kèm Visual Studio hoặc SQL Server Express), Git. Kiểm tra: `dotnet --list-sdks` và `sqllocaldb info`.

---
## Bước 0 – Đọc tài liệu, lập kế hoạch
```
Đọc CLAUDE.md, docs/BanChitiet.txt (mục 4.5), docs/BaoCao_Nhom8.md (chương 2, 3.3, 4, 5, 6, 7, 10, 11, Phụ lục B) và db/schema.sql.
Chưa viết code. Làm:
1) Tóm tắt trong 15 dòng: 12 mô đun, 23 chức năng, 5 nhóm người dùng, những quy tắc kiểm soát bắt buộc.
2) Kiểm tra môi trường: dotnet --list-sdks, sqllocaldb info. Báo thiếu gì.
3) Liệt kê mâu thuẫn/thiếu sót bạn thấy giữa các phần của báo cáo (ví dụ: tên trường YEUCAUDIEUCHINH ở mục 4.1.4 khác từ điển dữ liệu; SoPhienBan ở mục 10.3 nhưng không có trong mục 4.3; Bảng 8 dùng CERD còn PHANQUYEN có cột Xem/Them/Sua/Xoa/Duyet; CHAR(97) của MatKhauHash) → ghi vào docs/MAU_THUAN.md, nêu cách bạn đề xuất xử lý.
4) Tạo PLAN.md: 14 bước, mỗi bước nêu tệp sẽ tạo và cách kiểm tra.
Chờ tôi duyệt rồi mới làm bước 1.
```
**Bạn kiểm tra:** PLAN.md đủ 12 mô đun; MAU_THUAN.md có các điểm nêu trên.

## Bước 1 – Khung dự án + CSDL
```
Làm bước 1:
1) git init; tạo solution QuanLyHoSoPhatTrienDang (ASP.NET Core MVC .NET 8) + tests (xUnit). Thêm .gitignore (bin, obj, *.key, appsettings.Development.json, secrets).
2) Tạo CSDL QLHoSoPhatTrienDang trên (localdb)\MSSQLLocalDB và chạy db/schema.sql. Viết script db/tao_csdl.ps1 (hoặc .cmd) chạy lại được từ đầu (drop + create + schema + bosung + seed).
3) Tạo db/bosung.sql cho các cột/bảng phải bổ sung ngoài từ điển, TỐI THIỂU: YEUCAUDIEUCHINH thêm MaBanGhi, NguoiTao, LyDoTuChoi, NguonYeuCau (CanhBao/HocVien/CanBo), HanTraLoi, MaCB (FK CANHBAO); bảng DANHMUCNGAYLE(Ngay DATE PK, TenNgayLe) và THAMSO(Ma, GiaTri) cho tham số hệ thống; chỉ mục theo CANHBAO.NgayPhatSinh, SUKIENGIAMSAT.ThoiGian, KETQUAHTRL(MaHV, NamHoc). Mỗi mục bổ sung ghi vào docs/BO_SUNG.md (lý do + mục báo cáo liên quan).
4) Trigger khóa: trên mọi bảng có TrangThaiDuyet, UPDATE/DELETE bản ghi TrangThaiDuyet=3 bị THROW 50001 'Bản ghi đã khóa' (trừ khi SESSION_CONTEXT('MoKhoaTam')=1 do giao tác duyệt yêu cầu điều chỉnh đặt). Trigger bảo vệ NHATKYTHAOTAC/SUKIENGIAMSAT: cấm UPDATE/DELETE cho tài khoản ứng dụng (tạo SQL login/role ứng dụng chỉ có INSERT/SELECT trên hai bảng này).
5) Seed db/seed.sql: 5 nhóm NHOMNGUOIDUNG (CBQ Cán bộ quản lý học viên, CUY Chi ủy, CBT Cán bộ tổ chức, HVI Học viên, QTR Quản trị), QUYEN (khoảng 45 quyền, mã theo từng mục đơn chọn ở Bảng 6), PHANQUYEN theo Bảng 8 (+ Duyet cho người có quyền duyệt), 1 tài khoản mỗi nhóm (mật khẩu mẫu ghi ở README, KHÔNG ở code), 3.000 học viên + 400 đảng viên giả lập, KETQUAHTRL cho vài học kỳ, TIEUCHIXET mẫu, DANHMUCNGAYLE 2026–2027.
6) Models + AppDbContext (EF Core, ánh xạ đúng tên bảng/cột, cột tính TyLeTanThanh là computed). appsettings.json chỉ có chuỗi kết nối LocalDB.
Chạy dotnet build. Cập nhật STATUS.md (khung bảng Bảng 11, tất cả "Chưa làm"). Commit.
```
**Bạn kiểm tra:** chạy `db/tao_csdl` thành công, đếm được 33 + bảng bổ sung; UPDATE thử bản ghi có TrangThaiDuyet=3 bị chặn.

## Bước 2 – Nền tảng dùng chung (kiểm soát K)
```
Làm bước 2: lớp dịch vụ dùng chung, chưa có giao diện nghiệp vụ.
1) Services/Crypto: PBKDF2 (salt_hex32$hash_hex64 = 97 ký tự), SHA-256 hex, HMAC-SHA256, AES-256-GCM (nonce ngẫu nhiên, tag, AAD) lưu dạng Base64 'nonce.tag.cipher'; khóa đọc từ tệp ngoài thư mục web (đường dẫn trong cấu hình); công cụ tạo khóa lần đầu.
2) Services/MaKiemTra: tính SHA-256 trên các trường nghiệp vụ theo thứ tự cố định (liệt kê rõ từng bảng), hàm kiểm tra toàn bộ bảng, trả danh sách bản ghi sai.
3) Services/NhatKy: ghi NHATKYTHAOTAC với chuỗi băm HashDong = SHA256(HashTruoc + MaND + ThoiGian + BangDuLieu + KhoaBanGhi + HanhDong + GiaTriCu + GiaTriMoi); hàm KiemTraChuoi() trả dòng sai đầu tiên. GiaTriCu/GiaTriMoi KHÔNG chứa trường nhạy cảm dạng rõ.
4) Services/NgayLamViec: cộng/đếm ngày làm việc (bỏ T7, CN, DANHMUCNGAYLE).
5) Lớp cơ sở Repository/Service cho bản ghi giao dịch: mỗi lần tạo/sửa tự gán NguoiTao/NguoiSua/NgayTao/NgaySua, tăng SoPhienBan, tính lại MaKiemTra, ghi nhật ký, kiểm tra TrangThaiDuyet.
6) Test xUnit: băm mật khẩu đúng/sai, AES đúng/sai AAD (hoán đổi bản mã giữa hai hồ sơ phải thất bại), chuỗi băm phát hiện sửa dòng, đếm ngày làm việc qua ngày lễ.
Commit, cập nhật STATUS.md.
```
**Bạn kiểm tra:** `dotnet test` xanh; có test hoán đổi bản mã bị từ chối.

## Bước 3 – Mô đun 1 và 2: Đăng nhập – tài khoản; Phân quyền
```
Làm bước 3 (mô đun 1 và 2):
1) Đăng nhập, đăng xuất, đổi mật khẩu; khóa sau 5 lần sai (SoLanSai, TrangThai); mỗi lần đăng nhập ghi LICHSUDANGNHAP (DiaChiMay, KetQua). Cookie auth, chống CSRF, cookie HttpOnly, hết phiên 20 phút.
2) Quản lý tài khoản (nhóm Quản trị): thêm/sửa/khóa/mở khóa, gán MaNhom, PhamViDonVi, liên kết MaHV cho tài khoản học viên; xem Lịch sử đăng nhập.
3) Phân quyền: màn hình nhóm × quyền (Xem/Them/Sua/Xoa/Duyet) lưu PHANQUYEN; thực thi bằng policy/filter: kiểm tra quyền theo MaQuyen của từng action + lọc dữ liệu theo PhamViDonVi ở tầng Service (không chỉ ẩn nút).
4) Layout + thực đơn động theo nhóm, ĐÚNG Bảng 6 (6 mục thực đơn: dùng chung, CBQ, Chi ủy, CBT, Học viên, Quản trị). Mục nào chưa làm hiện ở trạng thái "đang xây dựng" (không dead link).
5) Test: nhóm Học viên không vào được action của Chi ủy (403); cán bộ đơn vị A không xem dữ liệu đơn vị B.
Commit, STATUS.md (mô đun 1, 2).
```
**Bạn kiểm tra:** đăng nhập từng tài khoản mẫu, mỗi nhóm thấy đúng thực đơn; nhập sai 5 lần bị khóa.

## Bước 4 – Mô đun 3: Danh mục học viên, đảng viên
```
Làm bước 4 (mô đun 3): CRUD HOCVIEN và DANGVIEN theo từ điển (ràng buộc GioiTinh, NOT NULL...), tìm kiếm + phân trang, lọc theo PhamViDonVi, nhập theo lô từ CSV (báo lỗi từng dòng, đúng cơ chế "nhập theo lô báo lỗi từng dòng" ở Bảng 7), không xóa học viên đã có hồ sơ (báo lỗi rõ). Ghi nhật ký mọi thao tác. Test đơn vị cho nhập lô. Commit, STATUS.md.
```

## Bước 5 – Mô đun 4: Nguồn phát triển Đảng (1.1–1.4)
```
Làm bước 5 (mô đun 4), đọc mục 2.3 nhóm 1 và 7.2 "Đề xuất danh sách nguồn":
- 1.1 Cập nhật kết quả học tập, rèn luyện: nhập theo lô (CSV từ phiếu điểm của Phòng Đào tạo) và nhập tay điểm năng lực chỉ huy; kiểm tra MaHV tồn tại, DiemTB 0..10, DiemNLCH 0..10, HocKy 1/2, xếp loại tự tính theo quy tắc ghi trong báo cáo (nếu báo cáo chưa nêu ngưỡng xếp loại, đặt vào THAMSO và ghi BO_SUNG.md).
- 1.2 Lập danh sách nguồn: chọn đợt xét (NamHoc, DotXet, DonVi), lọc học viên đạt tiêu chí theo TIEUCHIXET (BieuThuc là biểu thức đơn giản trên DiemTB/DiemNLCH/XepLoaiRL, KHÔNG dùng eval tùy ý – viết bộ phân tích biểu thức an toàn), loại học viên còn thời hạn kỷ luật (NgayHetKyLuat > hôm nay), lập DSNGUON + CT_DSNGUON (DanhGia, DeXuat). Hệ thống chỉ ĐỀ XUẤT thứ tự theo điểm; người dùng quyết định.
- 1.3 Xét thông qua danh sách nguồn (Chi ủy): ghi YKienChiBo, NgayThongQua, duyệt → TrangThaiDuyet=3 khóa danh sách; sinh "Thông báo danh sách nguồn".
- 1.4 Ghi nhận kết quả bồi dưỡng nhận thức về Đảng (CBQ): đối chiếu học viên với danh sách nguồn đã duyệt, lưu GIAYCNBD (TuNgay, DenNgay, XepLoai, CoQuanCap; DenNgay >= TuNgay); in/xuất "Danh sách đăng ký học bồi dưỡng".
Test + commit + STATUS.md.
```

## Bước 6 – Mô đun 5: Hồ sơ xin vào Đảng (1.5–1.8)
```
Làm bước 6 (mô đun 5), đọc mục 2.3 nhóm 1 và 11.2:
- 1.5 Tiếp nhận đơn xin vào Đảng: chỉ nhận khi học viên đã có GIAYCNBD hợp lệ và có trong danh sách nguồn đã duyệt; kiểm tra NgayTiepNhan >= NgayLamDon; thiếu giấy tờ (CoBanSaoCCCD/KhaiSinh/PhieuTTDauVao) → tạo "Yêu cầu bổ sung hồ sơ".
- 1.6 Tiếp nhận lý lịch: LYLICH + CT_LYLICH (thân nhân, STT tăng dần); kiểm tra đủ mục bản thân và thân nhân; MÃ HÓA AES-256-GCM các trường nhạy cảm ngay khi lưu (liệt kê ở CLAUDE.md); khi hiển thị chỉ giải mã cho người có quyền đúng phạm vi.
- 1.7 Tiếp nhận nghị quyết giới thiệu đoàn viên ưu tú (NQGIOITHIEUDOAN): kiểm tra SoCoMat<=TongSoUyVien, SoTanThanh<=SoCoMat... theo CHECK trong từ điển; tính tỷ lệ.
- 1.8 Lập giấy giới thiệu: đảng viên giới thiệu phải là đảng viên CHÍNH THỨC (NgayChinhThuc không null) và NgayCungHocTap <= NgayLap − 12 tháng; tạo "Hồ sơ đề nghị thẩm tra lý lịch".
Mỗi tiến trình ghi nhật ký. Cài luồng trạng thái hồ sơ 8 bước ở mục 4.1.4a thành TrangThaiHoSo suy ra được (service ComputeTrangThaiHoSo(MaHV), không thêm bảng nếu không cần). Test mã hóa/giải mã và các quy tắc. Commit + STATUS.md.
```
**Bạn kiểm tra:** truy vấn thẳng bảng LYLICH bằng SSMS chỉ thấy bản mã ở các trường nhạy cảm.

## Bước 7 – Mô đun 6: Thẩm tra lý lịch, tổng hợp ý kiến (2.1–2.3)
```
Làm bước 7 (mô đun 6), đọc mục 2.3 nhóm 2:
- 2.1 Lập phiếu thẩm tra xác minh bổ sung (Cán bộ tổ chức): PHIEUXACMINH + CT_PHIEUXACMINH (từng thân nhân, KetQuaXM); NoiDungXM mã hóa; in phiếu đề nghị xác minh (HTML in được / PDF) theo mẫu.
- 2.2 Kết luận thẩm tra lý lịch: đối chiếu LYLICH với các phiếu, ghi KetLuanThamTra + NgayThamTra; KetLuanThamTra được CHE với học viên và người ngoài chi bộ (R*).
- 2.3 Tổng hợp ý kiến nhận xét đối với người xin vào Đảng (Chi ủy): TONGHOPYKIEN (SoThamGia, SoTanThanh, ưu điểm, khuyết điểm, ý kiến chi ủy nơi cư trú).
Test quy tắc che dữ liệu theo nhóm. Commit + STATUS.md.
```

## Bước 8 – Mô đun 7: Xét và quyết định kết nạp (2.4–2.8)
```
Làm bước 8 (mô đun 7), đọc mục 2.3 nhóm 2, 4.1.4, 7.2, 9.3:
- 2.4 Ghi nhận nghị quyết chi bộ đề nghị kết nạp (NQKETNAP): kiểm tra đủ hồ sơ (đơn, nghị quyết giới thiệu, giấy giới thiệu, tổng hợp ý kiến), SoCoMat/SoTanThanh theo CHECK, CHẶN lưu nếu TyLeTanThanh < 2/3 với thông báo rõ; tính TyLeTanThanh.
- 2.5 Thẩm định hồ sơ đề nghị kết nạp (CBT): kiểm tra thành phần hồ sơ và tỷ lệ; ghi KetQuaThamDinh "Đạt" hoặc yêu cầu bổ sung.
- 2.6 Ghi nhận nghị quyết đảng ủy cơ sở (NQDANGUYKN): ≥ 2/3 cấp ủy viên, lưu bản quét (tải tệp lên thư mục ngoài wwwroot, kiểm loại/dung lượng tệp), chuyển hồ sơ lên cấp trên.
- 2.7 Ghi nhận quyết định kết nạp (SoQDKetNap UNIQUE, NgayQDKetNap); cảnh báo nếu quá 60 ngày làm việc kể từ NQKETNAP.NgayHop.
- 2.8 Ghi nhận lễ kết nạp: NgayLeKetNap, chọn đảng viên giúp đỡ (MaDVGiupDo); tự tạo bản ghi DANGVIEN dự bị (NgayVaoDang).
Duyệt nghị quyết → TrangThaiDuyet=3 (khóa). Test đúng kịch bản mục 9.3: sửa trực tiếp NQKETNAP đã khóa bị trigger chặn; sửa NHATKYTHAOTAC trực tiếp → KiemTraChuoi báo đúng dòng. Commit + STATUS.md.
```

## Bước 9 – Mô đun 8: Đảng viên dự bị, công nhận chính thức (3.1–3.6)
```
Làm bước 9 (mô đun 8), đọc mục 2.3 nhóm 3:
- 3.1 Tiếp nhận bản tự kiểm điểm (BANTUKD): chỉ khi đủ 12 tháng dự bị tính từ ngày kết nạp (cho phép tham số THAMSO để demo).
- 3.2 Lập bản nhận xét đảng viên dự bị (BANNHANXET, MaDV người nhận xét).
- 3.3 Tổng hợp ý kiến nhận xét đối với đảng viên dự bị (TONGHOPYKIENDB).
- 3.4 NQCHINHTHUC (chi bộ): ràng buộc 1–1 với NQKETNAP, ≥ 2/3, kiểm tra thời hạn xét, lưu bản quét, thông báo đảng ủy.
- 3.5 NQDANGUYCT (đảng ủy cơ sở): thẩm định + ≥ 2/3 cấp ủy viên.
- 3.6 Quyết định công nhận chính thức (SoQDChinhThuc, NgayQDChinhThuc): cảnh báo quá 30 ngày làm việc; cập nhật DANGVIEN.NgayChinhThuc.
Test luồng 8 trạng thái hồ sơ chạy từ "Chưa vào nguồn" tới "Đảng viên chính thức" bằng dữ liệu giả lập. Commit + STATUS.md.
```

## Bước 10 – Mô đun 9: Báo cáo, thống kê (3.7)
```
Làm bước 10 (mô đun 9): 3.7 Lập báo cáo kết quả công tác phát triển Đảng (CBT): đếm theo đơn vị số học viên trong nguồn, số được kết nạp, số công nhận chính thức, so với chỉ tiêu KEHOACHPTD; nhập "Ý kiến về báo cáo"; xuất HTML in được và CSV. Bản xuất thống kê chỉ dùng BiDanh (HMAC), không có họ tên/mã học viên (RT4). Thêm thống kê hồ sơ tồn theo khâu (thẩm tra, chi bộ, đảng ủy cơ sở, Đảng ủy Học viện) theo mục 7.2. Test. Commit + STATUS.md.
```

## Bước 11 – Mô đun 10: Hỗ trợ ra quyết định (Chương 7)
```
Làm bước 11 (mô đun 10), đọc chương 7 và 6.2:
1) Phân hệ kế hoạch: lập KEHOACHPTD + CT_KEHOACHPTD (mốc bồi dưỡng, nộp hồ sơ, thẩm tra, xét kết nạp, quyết định) do CBT lập, cấp ủy duyệt (TrangThaiDuyet).
2) Phân hệ thực tế: view V_LECH_KEHOACH lấy ngày thực tế từ GIAYCNBD, DONXIN, LYLICH.NgayThamTra, NQKETNAP.NgayHop, NQDANGUYKN.NgayQDKetNap, NQKETNAP.NgayLeKetNap, NQCHINHTHUC.NgayHop, NQDANGUYCT.NgayQDChinhThuc; độ lệch = ngày thực tế (hoặc hôm nay nếu chưa làm) − mốc; mức 0/1/2/3 theo CLAUDE.md.
3) Cảnh báo thời hạn theo quy định (60/30/30 ngày làm việc, còn ≤ 10 ngày → mức 2, quá hạn → mức 3), dùng NgayLamViec.
4) So sánh kế hoạch–thực tế theo đơn vị (tỷ lệ hoàn thành, đánh dấu <50% khi qua nửa năm học); đề xuất danh sách nguồn (đã làm ở 1.2, tái dùng).
5) Tác vụ nền hằng ngày (BackgroundService/Hosted service, chạy lúc 06:00 và có nút "Chạy ngay" cho Quản trị) quét NQKETNAP, NQDANGUYKN, BANTUKD, NQCHINHTHUC, NQDANGUYCT, CT_KEHOACHPTD và sinh CANHBAO (không sinh trùng cùng LoaiCB/MaHV/ngày). Màn hình chính của CBT và Quản trị hiện cảnh báo mức 3; "Xác nhận xử lý cảnh báo" ghi MaNDXuLy.
6) Tái hiện đúng 2 bảng thử nghiệm ở mục 7.3 (12 học viên, ngày tính 04/12/2026; HV000004 lệch 34 ngày mức 3 ...) bằng seed riêng db/seed_ra_quyet_dinh.sql + test xUnit kiểm đúng số liệu.
Hệ thống chỉ nhắc/đề xuất, không tự đổi kế hoạch. Commit + STATUS.md.
```
**Bạn kiểm tra:** test 7.3 ra đúng các độ lệch và mức cảnh báo ghi trong báo cáo.

## Bước 12 – Mô đun 11: Nhật ký, giám sát (ISR) + sao lưu/phục hồi
```
Làm bước 12 (mô đun 11), đọc chương 6 và Bảng 7:
1) Màn hình Nhật ký thao tác (Quản trị): lọc theo người, bảng, ngày; nút "Kiểm tra chuỗi băm" báo toàn vẹn hoặc dòng sai đầu tiên; nút "Kiểm tra MaKiemTra" quét các bảng giao dịch.
2) Giám sát (S): quy tắc điểm rủi ro ghi SUKIENGIAMSAT: xem >50 lý lịch trong 10 phút = 80 điểm; đăng nhập sai nhiều lần; sửa dữ liệu ngoài giờ (giờ làm việc là THAMSO); điểm ≥ 70 hiện cảnh báo cho Quản trị.
3) Phân tích (I): trang tổng hợp theo mục 6.2: chỉ số nguồn theo đơn vị (đạt TIEUCHIXET / ChiTieuNguon), xu hướng giảm điểm TB quá 0,5 giữa hai học kỳ gần nhất, tỷ lệ hồ sơ phải xác minh bổ sung theo chi bộ; view V_TONGHOP_NGUON (chỉ đọc).
4) Trinh sát (R) theo mục 6.4: từ cảnh báo THIEU_HS hoặc LECH_KH tạo "yêu cầu thu thập bổ sung" (dùng YEUCAUDIEUCHINH + NguonYeuCau/HanTraLoi/MaCB), in phiếu đề nghị, ghi nhận kết quả trả về; hệ thống KHÔNG tự liên hệ bên ngoài.
5) Sao lưu/phục hồi (Quản trị): script SQL BACKUP DATABASE đầy đủ + BACKUP LOG, nút gọi/ lịch tuần-giờ (SQL Agent không có trên LocalDB → dùng HostedService gọi BACKUP), mỗi lần ghi SUKIENGIAMSAT (NguonSK='SaoLuu'); hướng dẫn phục hồi trong README; sao lưu phải mã hóa (BACKUP ... WITH ENCRYPTION nếu bản SQL hỗ trợ, nếu LocalDB không hỗ trợ thì ghi rõ giới hạn trong STATUS.md).
Test. Commit + STATUS.md.
```

## Bước 13 – Mô đun 12: Quyền riêng tư + chịu lỗi/ngoại tuyến (Chương 10, 11)
```
Làm bước 13 (mô đun 12), đọc chương 10 và 11:
1) Màn hình học viên: "Xem hồ sơ của tôi" (che KetLuanThamTra và ý kiến không đạt), "Theo dõi tiến trình hồ sơ" (8 trạng thái), "Gửi yêu cầu điều chỉnh dữ liệu" (YEUCAUDIEUCHINH). Quy trình xử lý 4 bước ở mục 4.1.4b: chống tự duyệt (người duyệt ≠ người tạo), từ chối bắt buộc có lý do, đồng ý → mở khóa tạm trong một giao tác (SESSION_CONTEXT), cập nhật, tính lại MaKiemTra, khóa lại, ghi nhật ký.
2) RT1–RT6: giả danh hóa HMAC khi xuất, lọc theo PhamViDonVi ở mọi truy vấn (bổ sung test tự động quét các Controller/Service tìm truy vấn thiếu lọc), tác vụ xóa trường nhạy cảm hồ sơ không được kết nạp sau 24 tháng (THAMSO), mã hóa sao lưu.
3) Ngoại tuyến (mục 10.3): phía trình duyệt dùng IndexedDB lưu hàng đợi thao tác (mã hóa bằng WebCrypto) khi mất mạng; khi có mạng gửi theo thứ tự; máy chủ chỉ áp dụng nếu SoPhienBan gốc trùng, ngược lại đánh dấu xung đột (ghi SUKIENGIAMSAT NguonSK='XungDot' + CANHBAO) chuyển cán bộ có thẩm quyền xác nhận, KHÔNG tự ghi đè; bản ghi khóa (TrangThaiDuyet=3) không sửa được ngoại tuyến. Tái hiện bảng mô phỏng mục 10.3 (May_A áp dụng 3→4; May_B xung đột; NQ002 áp dụng 0→1) bằng test.
4) Khóa lạc quan theo SoPhienBan cho mọi form sửa (ghi đồng thời, mục 10.1).
Commit + STATUS.md.
```

## Bước 14 – Kiểm thử tổng thể, đo tải, STATUS.md và README
```
Làm bước 14 (cuối):
1) Kịch bản end-to-end bằng test: một học viên đi hết 8 trạng thái hồ sơ; lỗi 2/3 phiếu; sửa bản ghi khóa; mất mạng; quá hạn 60 ngày.
2) Đo tải (mục 10.2) trên SQL Server LocalDB: nhập 3.000 bản ghi từng dòng vs theo lô (SqlBulkCopy); truy vấn rà soát nguồn 300.000 dòng KETQUAHTRL có/không chỉ mục; 8 và 16 luồng đồng thời đọc/ghi. Ghi kết quả thật vào docs/KET_QUA_DO_TAI.md (không chép số cũ của báo cáo) và nêu sai khác với mục 10.2 (báo cáo đo trên SQLite).
3) Tính dung lượng thực của CSDL sau seed và ước lượng so với mục 3.4 → docs/DUNG_LUONG.md.
4) Hoàn thiện STATUS.md: bảng Bảng 11 THẬT cho 12 mô đun, mỗi ô Đầy đủ/Một phần/Chưa làm + lý do cho mọi ô khác "Đầy đủ"; chỉ ghi "Đầy đủ" khi có test chạy xanh hoặc đã chạy tay được. Liệt kê chức năng trong 23 chức năng chưa có giao diện.
5) README.md: yêu cầu môi trường, các lệnh chạy (dotnet ef / tao_csdl, dotnet run, dotnet test), tài khoản mẫu mỗi nhóm, cấu trúc thư mục, cách tạo khóa AES/HMAC, cách chụp ảnh màn hình cho báo cáo (danh sách màn hình nên chụp cho từng mô đun).
6) docs/MAU_THUAN.md và docs/BO_SUNG.md cập nhật cuối cùng để nhóm sửa báo cáo khớp mã nguồn (đặc biệt: SoPhienBan, các cột bổ sung YEUCAUDIEUCHINH, DANHMUCNGAYLE, THAMSO).
Chạy dotnet build + dotnet test, commit, in tóm tắt cuối.
```
**Bạn kiểm tra:** STATUS.md trung thực; mở app, đăng nhập 5 nhóm, chạy thử đủ 12 mô đun; chụp ảnh màn hình đưa vào báo cáo mục 5.2.

---
### Nếu Claude Code đi sai hướng
- "Dừng. Đọc lại CLAUDE.md mục Nguồn sự thật. Không đổi tên bảng/trường; phần bổ sung ghi docs/BO_SUNG.md."
- "Không ghi 'Đầy đủ' vào STATUS.md khi chưa có test chạy xanh."
- Hết ngữ cảnh: `/clear`, rồi dán: "Đọc CLAUDE.md, PLAN.md, STATUS.md và tiếp tục bước N."
