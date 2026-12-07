# CLAUDE.md – Hệ thống Quản lý hồ sơ phát triển Đảng (Nhóm 8, HV Kỹ thuật Quân sự)

Bạn đang xây dựng **chương trình khớp với báo cáo Nhóm 8** (`docs/BaoCao_Nhom8.md`) và yêu cầu `docs/BanChitiet.txt` (mục 4.5: mô đun chương trình; trung thực về phần chưa làm). Người dùng nói tiếng Việt: giải thích, commit message, giao diện, comment đều bằng tiếng Việt có dấu.

## Nguồn sự thật (ưu tiên từ trên xuống)
1. `docs/BaoCao_Nhom8.md` – chương 2 (23 chức năng 1.1–3.7), 3.3 + Phụ lục B (từ điển 33 bảng), 4.1–4.3 (đơn chọn, phân quyền CERD, kiểm soát), 5 (12 mô đun), 6 (ISR), 7 (hỗ trợ ra quyết định), 10 (lỗi, tải, ngoại tuyến), 11 (riêng tư).
2. `db/schema.sql` – lược đồ SQL Server 33 bảng SINH TỪ từ điển dữ liệu của báo cáo (kèm 7 cột kiểm soát ở các bảng giao dịch). Không đổi tên bảng/trường. Muốn thêm cột → ghi vào `db/bosung.sql`, không sửa `schema.sql`.
3. `docs/BanChitiet.txt`.
Khi hai nơi trong báo cáo mâu thuẫn, **từ điển dữ liệu thắng**; ghi mâu thuẫn vào `docs/MAU_THUAN.md` (nơi nào, chọn gì, vì sao) để nhóm sửa báo cáo. Không tự bịa tên bảng/trường/chức năng ngoài báo cáo; phần bổ sung bắt buộc phải liệt kê trong `docs/BO_SUNG.md`.

## Công nghệ (cố định)
- .NET 8, ASP.NET Core MVC (Razor), Entity Framework Core 8 + SQL Server (LocalDB: `(localdb)\MSSQLLocalDB`, CSDL `QLHoSoPhatTrienDang`). Báo cáo thiết kế trên SQL Server, nên KHÔNG dùng SQLite.
- Bootstrap/JS đặt local trong `wwwroot/lib`, không dùng CDN (chạy mạng nội bộ).
- Kiến trúc 3 lớp (giao diện – xử lý – dữ liệu): thư mục `Controllers/`, `Services/`, `Data/`, `Models/`, `Views/`.
- Test: xUnit trong `tests/`.

## Quy tắc nghiệp vụ & kiểm soát (lấy từ báo cáo, phải cài đúng)
- **Mô đun = 12** (mục 5.1): 1 Đăng nhập–tài khoản; 2 Phân quyền; 3 Danh mục học viên, đảng viên; 4 Nguồn phát triển Đảng (1.1–1.4); 5 Hồ sơ xin vào Đảng (1.5–1.8); 6 Thẩm tra lý lịch, tổng hợp ý kiến (2.1–2.3); 7 Xét và quyết định kết nạp (2.4–2.8); 8 Đảng viên dự bị, công nhận chính thức (3.1–3.6); 9 Báo cáo, thống kê (3.7); 10 Hỗ trợ ra quyết định; 11 Nhật ký, giám sát (ISR); 12 Quyền riêng tư.
- **Đơn chọn** theo nhóm người dùng đúng Bảng 6 (mỗi nhóm một thực đơn riêng, chỉ thấy chức năng của mình). **Phân quyền** đúng Bảng 8 (C/E/R/D, R* = học viên chỉ xem bản ghi của mình, che KetLuanThamTra và trường nhạy cảm). Phạm vi đơn vị: `NGUOIDUNG.PhamViDonVi`, MỌI truy vấn lọc theo đơn vị.
- **Mật khẩu**: PBKDF2-HMAC-SHA256, lưu `NGUOIDUNG.MatKhauHash CHAR(97)` = `salt_hex(32 ký tự)$hash_hex(64 ký tự)`; khóa tài khoản sau 5 lần sai (`SoLanSai`, `TrangThai`); ghi `LICHSUDANGNHAP`.
- **Trạng thái duyệt** `TrangThaiDuyet`: 0 nháp, 1 đã nhập (mặc định), 2 đã thẩm định, 3 **đã duyệt – khóa**. Trigger SQL từ chối UPDATE/DELETE bản ghi có `TrangThaiDuyet = 3` (thông báo "Bản ghi đã khóa"). Muốn sửa phải lập `YEUCAUDIEUCHINH`, người duyệt ≠ người tạo, từ chối phải có lý do; khi đồng ý: mở khóa tạm trong một giao tác, cập nhật, tính lại `MaKiemTra`, khóa lại, ghi `NHATKYTHAOTAC`.
- **MaKiemTra** = SHA-256 (hex 64) trên các trường nghiệp vụ của bản ghi; tính lại mỗi lần ghi hợp lệ; có chức năng kiểm tra toàn vẹn quét toàn bảng.
- **Nhật ký thao tác** `NHATKYTHAOTAC`: mỗi thao tác I/U/D/V ghi 1 dòng, `HashDong = SHA256(HashTruoc + nội dung dòng)` (chuỗi băm); có chức năng kiểm tra chuỗi, báo dòng đầu tiên sai lệch. Tài khoản ứng dụng chỉ được INSERT vào `NHATKYTHAOTAC`, `SUKIENGIAMSAT` (cấp quyền SQL tương ứng, không UPDATE/DELETE).
- **Biểu quyết**: nghị quyết chi bộ/đảng ủy chỉ lưu khi `SoTanThanh/TongSo ≥ 2/3`; `TyLeTanThanh` là cột tính toán trong CSDL. Chặn lưu nếu dưới 2/3, `SoCoMat ≤ Tổng`, `SoTanThanh ≤ Tổng` (cả ở lớp chương trình lẫn CHECK).
- **Quy tắc ngày/thời hạn**: giấy giới thiệu: đảng viên giới thiệu phải là đảng viên chính thức và cùng học tập ít nhất 12 tháng (`NgayCungHocTap <= NgayLap − 12 tháng`); đảng viên dự bị phải đủ 12 tháng mới xét chính thức; quyết định kết nạp ≤ 60 ngày làm việc kể từ nghị quyết chi bộ; quyết định công nhận ≤ 30 ngày làm việc; chi bộ xét công nhận ≤ 30 ngày làm việc từ khi hết 12 tháng dự bị. Ngày làm việc bỏ thứ Bảy, Chủ nhật và ngày lễ (danh sách ngày lễ là **tham số hệ thống**, không hard-code).
- **Mã hóa trường nhạy cảm** AES-256-GCM, AAD = số lý lịch (hoặc khóa bản ghi), khóa nằm ngoài CSDL (tệp khóa cục bộ ngoài thư mục web; đường dẫn trong cấu hình/User Secrets): `LYLICH.TonGiao, NoiO, LichSuBanThan`; `CT_LYLICH.TonGiaoTN, LichSuChinhTri, NoiO`; `CT_PHIEUXACMINH.NoiDungXM`; `KETQUAHTRL.HinhThucKyLuat`. Cột phải đủ rộng để chứa bản mã (nếu không đủ thì ghi vào `db/bosung.sql` và `docs/BO_SUNG.md`). Giả danh hóa khi xuất thống kê: `BiDanh = HMAC-SHA256(khóa riêng, MaHV)`, không xuất họ tên.
- **Giới hạn lưu trữ**: tác vụ định kỳ xóa trường nhạy cảm của hồ sơ không được kết nạp sau 24 tháng, ghi nhật ký.
- **Cảnh báo (CANHBAO)**: mức 0 (≤0 ngày lệch), 1 (1–15), 2 (16–30 hoặc còn ≤ 10 ngày làm việc tới hạn), 3 (>30 hoặc quá hạn). Mức 3 hiện trên màn hình chính của cán bộ tổ chức và quản trị. Hệ thống **chỉ đề xuất/nhắc**, không tự quyết định, không tự đổi kế hoạch.
- **Không bao giờ**: ghi mật khẩu/khóa/chuỗi kết nối thật vào git; log dữ liệu nhạy cảm; dùng dịch vụ bên ngoài khi chạy.

## Cách làm việc
- Làm đúng theo từng bước trong `PROMPT.md`, mỗi lần một bước. Cuối mỗi bước: chạy `dotnet build` và test, commit (`git commit`), cập nhật `STATUS.md`, rồi **dừng** để người dùng kiểm tra.
- `STATUS.md` là bảng đối chiếu **chức năng – mô đun – trạng thái** thật, theo cột của Bảng 11 (Mô đun | Chức năng/mục đơn chọn | Bảng dữ liệu | Dữ liệu và xử lý | Giao diện | Ghi chú), mỗi ô ghi đúng một trong: **Đầy đủ / Một phần / Chưa làm** kèm lý do. Tuyệt đối không ghi "Đầy đủ" cho phần chưa chạy được hoặc chưa có test.
- Mọi phần thiếu, giả định, chỗ báo cáo chưa rõ: ghi vào `docs/BO_SUNG.md` / `docs/MAU_THUAN.md`, không âm thầm tự quyết.
- Dữ liệu mẫu chỉ là dữ liệu giả lập, không dùng dữ liệu thật.
