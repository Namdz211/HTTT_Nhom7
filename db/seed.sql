-- =====================================================================
-- seed.sql – DỮ LIỆU GIẢ LẬP (không phải dữ liệu thật) cho báo cáo Nhóm 8.
-- Chạy sau schema.sql, bosung.sql, trigger.sql.
-- Mật khẩu của các tài khoản mẫu chỉ ghi trong README.md, ở đây chỉ có bản băm PBKDF2
-- (salt_hex$hash_hex, 600.000 vòng, HMAC-SHA256).
-- Trường nhạy cảm (LYLICH, KETQUAHTRL.HinhThucKyLuat...) KHÔNG nhập ở đây vì phải mã hóa
-- bằng khóa nằm ngoài CSDL: dùng lệnh  dotnet run -- du-lieu-mau  (xem README).
-- =====================================================================
SET NOCOUNT ON;
GO

-- ---------------------------------------------------------------------
-- 1. Nhóm người dùng (Bảng 6)
-- ---------------------------------------------------------------------
INSERT INTO NHOMNGUOIDUNG (MaNhom, TenNhom) VALUES
 ('CBQ', N'Cán bộ quản lý học viên'),
 ('CUY', N'Chi ủy'),
 ('CBT', N'Cán bộ tổ chức'),
 ('HVI', N'Học viên'),
 ('QTR', N'Quản trị hệ thống');
GO

-- ---------------------------------------------------------------------
-- 2. Quyền = mục đơn chọn (Bảng 6). Mã tự đặt (MAU_THUAN D7); mục bổ sung đánh dấu (BS).
-- ---------------------------------------------------------------------
INSERT INTO QUYEN (MaQuyen, TenQuyen) VALUES
 ('HT01',  N'Đổi mật khẩu'),
 ('CBQ01', N'Danh mục học viên'),
 ('CBQ02', N'1.1 Cập nhật kết quả học tập, rèn luyện'),
 ('CBQ03', N'1.2 Lập danh sách nguồn phát triển Đảng'),
 ('CBQ04', N'1.4 Ghi nhận kết quả bồi dưỡng nhận thức về Đảng'),
 ('CUY01', N'Danh mục đảng viên'),
 ('CUY02', N'1.3 Xét thông qua danh sách nguồn'),
 ('CUY03', N'1.5 Tiếp nhận đơn xin vào Đảng'),
 ('CUY04', N'1.6 Tiếp nhận lý lịch người xin vào Đảng'),
 ('CUY05', N'1.7 Tiếp nhận nghị quyết giới thiệu đoàn viên ưu tú'),
 ('CUY06', N'1.8 Lập giấy giới thiệu người vào Đảng'),
 ('CUY07', N'2.3 Tổng hợp ý kiến nhận xét đối với người xin vào Đảng'),
 ('CUY08', N'2.4 Ghi nhận nghị quyết chi bộ đề nghị kết nạp'),
 ('CUY09', N'2.8 Ghi nhận lễ kết nạp đảng viên'),
 ('CUY10', N'3.1 Tiếp nhận bản tự kiểm điểm'),
 ('CUY11', N'3.2 Lập bản nhận xét đảng viên dự bị'),
 ('CUY12', N'3.3 Tổng hợp ý kiến nhận xét đối với đảng viên dự bị'),
 ('CUY13', N'3.4 Ghi nhận nghị quyết chi bộ đề nghị công nhận chính thức'),
 ('CBT01', N'Tiêu chí xét theo đợt'),
 ('CBT02', N'2.1 Lập phiếu thẩm tra xác minh bổ sung'),
 ('CBT03', N'2.2 Kết luận thẩm tra lý lịch'),
 ('CBT04', N'2.5 Thẩm định hồ sơ đề nghị kết nạp'),
 ('CBT05', N'2.6 Ghi nhận nghị quyết đảng ủy đề nghị kết nạp'),
 ('CBT06', N'2.7 Ghi nhận quyết định kết nạp đảng viên'),
 ('CBT07', N'3.5 Ghi nhận nghị quyết đảng ủy đề nghị công nhận chính thức'),
 ('CBT08', N'3.6 Ghi nhận quyết định công nhận chính thức'),
 ('CBT09', N'3.7 Lập báo cáo kết quả phát triển Đảng'),
 ('CBT10', N'Kế hoạch phát triển Đảng'),
 ('CBT11', N'Theo dõi kế hoạch – thực tế'),
 ('CBT12', N'Cảnh báo, thời hạn theo quy định'),
 ('CBT13', N'Phân tích tổng hợp nguồn (ISR – I) (BS)'),
 ('CBT14', N'Yêu cầu thu thập bổ sung (ISR – R) (BS)'),
 ('DC01',  N'Xử lý yêu cầu điều chỉnh dữ liệu (BS)'),
 ('HVI01', N'Xem hồ sơ của tôi'),
 ('HVI02', N'Gửi yêu cầu điều chỉnh dữ liệu'),
 ('HVI03', N'Theo dõi tiến trình hồ sơ'),
 ('QTR01', N'Quản lý tài khoản'),
 ('QTR02', N'Phân quyền'),
 ('QTR03', N'Lịch sử đăng nhập'),
 ('QTR04', N'Nhật ký thao tác'),
 ('QTR05', N'Sao lưu / phục hồi'),
 ('QTR06', N'Giám sát sự kiện (ISR – S) (BS)'),
 ('QTR07', N'Kiểm tra toàn vẹn dữ liệu (BS)'),
 ('QTR08', N'Tác vụ định kỳ – chạy ngay (BS)');
GO

-- ---------------------------------------------------------------------
-- 3. Phân quyền theo Bảng 8 (C->Them, E->Sua, R->Xem, D->Xoa) + Duyet (MAU_THUAN D1–D5).
-- Cột: MaNhom, MaQuyen, Xem, Them, Sua, Xoa, Duyet
-- ---------------------------------------------------------------------
INSERT INTO PHANQUYEN (MaNhom, MaQuyen, Xem, Them, Sua, Xoa, Duyet) VALUES
 -- Dùng chung
 ('CBQ','HT01',1,0,1,0,0), ('CUY','HT01',1,0,1,0,0), ('CBT','HT01',1,0,1,0,0), ('HVI','HT01',1,0,1,0,0), ('QTR','HT01',1,0,1,0,0),
 -- HOCVIEN, KETQUAHTRL, DSNGUON, CT_DSNGUON, GIAYCNBD: CBQ CERD; Chi ủy R; CBT R; Học viên R*; Quản trị R
 ('CBQ','CBQ01',1,1,1,1,0), ('CUY','CBQ01',1,0,0,0,0), ('CBT','CBQ01',1,0,0,0,0), ('QTR','CBQ01',1,0,0,0,0),
 ('CBQ','CBQ02',1,1,1,1,0), ('CUY','CBQ02',1,0,0,0,0), ('CBT','CBQ02',1,0,0,0,0), ('QTR','CBQ02',1,0,0,0,0),
 ('CBQ','CBQ03',1,1,1,1,0), ('CUY','CBQ03',1,0,0,0,0), ('CBT','CBQ03',1,0,0,0,0), ('QTR','CBQ03',1,0,0,0,0),
 ('CBQ','CBQ04',1,1,1,1,1), ('CUY','CBQ04',1,0,0,0,0), ('CBT','CBQ04',1,0,0,0,0), ('QTR','CBQ04',1,0,0,0,0),
 -- 1.3: Chi ủy cần E + Duyet trên DSNGUON (MAU_THUAN D2)
 ('CUY','CUY02',1,0,1,0,1), ('CBQ','CUY02',1,0,0,0,0), ('CBT','CUY02',1,0,0,0,0),
 -- DANGVIEN: CBQ R; Chi ủy CERD; CBT R; Quản trị R
 ('CUY','CUY01',1,1,1,1,0), ('CBQ','CUY01',1,0,0,0,0), ('CBT','CUY01',1,0,0,0,0), ('QTR','CUY01',1,0,0,0,0),
 -- DONXIN, LYLICH, CT_LYLICH, NQGIOITHIEUDOAN, GIAYGT, TONGHOPYKIEN: Chi ủy CERD; CBT R
 ('CUY','CUY03',1,1,1,1,1), ('CBT','CUY03',1,0,0,0,0),
 ('CUY','CUY04',1,1,1,1,1), ('CBT','CUY04',1,0,0,0,0),
 ('CUY','CUY05',1,1,1,1,1), ('CBT','CUY05',1,0,0,0,0),
 ('CUY','CUY06',1,1,1,1,0), ('CBT','CUY06',1,0,0,0,0),
 ('CUY','CUY07',1,1,1,1,1), ('CBT','CUY07',1,0,0,0,0),
 -- NQKETNAP, BANTUKD, BANNHANXET, TONGHOPYKIENDB, NQCHINHTHUC: Chi ủy CER; CBT ER
 ('CUY','CUY08',1,1,1,0,1), ('CBT','CUY08',1,0,1,0,0),
 ('CUY','CUY09',1,1,1,0,0), ('CBT','CUY09',1,0,1,0,0),
 ('CUY','CUY10',1,1,1,0,1), ('CBT','CUY10',1,0,1,0,0),
 ('CUY','CUY11',1,1,1,0,1), ('CBT','CUY11',1,0,1,0,0),
 ('CUY','CUY12',1,1,1,0,1), ('CBT','CUY12',1,0,1,0,0),
 ('CUY','CUY13',1,1,1,0,1), ('CBT','CUY13',1,0,1,0,0),
 -- PHIEUXACMINH, CT_PHIEUXACMINH: Chi ủy R; CBT CERD
 ('CBT','CBT02',1,1,1,1,1), ('CUY','CBT02',1,0,0,0,0),
 ('CBT','CBT03',1,0,1,0,1), ('CUY','CBT03',1,0,0,0,0),
 -- 2.5 thẩm định: CBT ER trên NQKETNAP
 ('CBT','CBT04',1,0,1,0,0), ('CUY','CBT04',1,0,0,0,0),
 -- NQDANGUYKN, NQDANGUYCT: Chi ủy R; CBT CER
 ('CBT','CBT05',1,1,1,0,1), ('CUY','CBT05',1,0,0,0,0),
 ('CBT','CBT06',1,1,1,0,1), ('CUY','CBT06',1,0,0,0,0),
 ('CBT','CBT07',1,1,1,0,1), ('CUY','CBT07',1,0,0,0,0),
 ('CBT','CBT08',1,1,1,0,1), ('CUY','CBT08',1,0,0,0,0),
 ('CBT','CBT09',1,1,1,1,0),
 -- KEHOACHPTD, TIEUCHIXET, CANHBAO: CBQ R; Chi ủy R (+Duyet kế hoạch – D5); CBT CERD; Quản trị R
 ('CBT','CBT01',1,1,1,1,0), ('CBQ','CBT01',1,0,0,0,0), ('CUY','CBT01',1,0,0,0,0), ('QTR','CBT01',1,0,0,0,0),
 ('CBT','CBT10',1,1,1,1,0), ('CBQ','CBT10',1,0,0,0,0), ('CUY','CBT10',1,0,0,0,1), ('QTR','CBT10',1,0,0,0,0),
 ('CBT','CBT11',1,0,0,0,0), ('CBQ','CBT11',1,0,0,0,0), ('CUY','CBT11',1,0,0,0,0), ('QTR','CBT11',1,0,0,0,0),
 ('CBT','CBT12',1,1,1,1,0), ('CBQ','CBT12',1,0,0,0,0), ('CUY','CBT12',1,0,0,0,0), ('QTR','CBT12',1,0,0,0,0),
 ('CBT','CBT13',1,0,0,0,0),
 ('CBT','CBT14',1,1,1,0,0),
 -- YEUCAUDIEUCHINH: CBQ ER; Chi ủy ER; CBT ER; Học viên CR*
 ('CBQ','DC01',1,0,1,0,1), ('CUY','DC01',1,0,1,0,1), ('CBT','DC01',1,0,1,0,1),
 ('HVI','HVI01',1,0,0,0,0), ('HVI','HVI02',1,1,0,0,0), ('HVI','HVI03',1,0,0,0,0),
 -- Quản trị: nhật ký, lịch sử đăng nhập chỉ R (MAU_THUAN D3)
 ('QTR','QTR01',1,1,1,1,0), ('QTR','QTR02',1,0,1,0,0), ('QTR','QTR03',1,0,0,0,0), ('QTR','QTR04',1,0,0,0,0),
 ('QTR','QTR05',1,1,0,0,0), ('QTR','QTR06',1,0,0,0,0), ('QTR','QTR07',1,0,0,0,0), ('QTR','QTR08',1,0,1,0,0);
GO

-- ---------------------------------------------------------------------
-- 4. Học viên giả lập: 3.000 người, 20 đại đội x 150 (HV000001–HV000150 thuộc Đại đội 1)
-- ---------------------------------------------------------------------
;WITH So AS (
  SELECT TOP (3000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
  FROM sys.all_objects a CROSS JOIN sys.all_objects b
),
Ho AS (SELECT * FROM (VALUES (0,N'Nguyễn'),(1,N'Trần'),(2,N'Lê'),(3,N'Phạm'),(4,N'Hoàng'),(5,N'Vũ'),(6,N'Đặng'),(7,N'Bùi'),(8,N'Đỗ'),(9,N'Ngô'),(10,N'Dương'),(11,N'Lý')) v(i,Ho)),
Dem AS (SELECT * FROM (VALUES (0,N'Văn'),(1,N'Đức'),(2,N'Minh'),(3,N'Quang'),(4,N'Thành'),(5,N'Hữu'),(6,N'Công'),(7,N'Ngọc'),(8,N'Thị'),(9,N'Xuân')) v(i,Dem)),
Ten AS (SELECT * FROM (VALUES (0,N'An'),(1,N'Bình'),(2,N'Cường'),(3,N'Dũng'),(4,N'Giang'),(5,N'Hải'),(6,N'Hùng'),(7,N'Khánh'),(8,N'Long'),(9,N'Nam'),(10,N'Phong'),(11,N'Quân'),(12,N'Sơn'),(13,N'Thắng'),(14,N'Trung'),(15,N'Tuấn'),(16,N'Việt'),(17,N'Hà'),(18,N'Lan'),(19,N'Trí')) v(i,Ten))
INSERT INTO HOCVIEN (MaHV, HoTen, NgaySinh, GioiTinh, Lop, DonVi, NgayVaoDoan)
SELECT 'HV' + RIGHT('000000' + CAST(n AS VARCHAR(6)), 6),
       Ho.Ho + N' ' + CASE WHEN n % 7 = 0 THEN N'Thị' ELSE Dem.Dem END + N' ' + Ten.Ten,
       DATEADD(DAY, (n * 37) % 1500, '2002-01-01'),
       CASE WHEN n % 7 = 0 THEN N'Nữ' ELSE N'Nam' END,
       'K' + CAST(60 + (n % 4) AS VARCHAR(2)) + '-L' + RIGHT('0' + CAST(((n - 1) / 30) % 99 + 1 AS VARCHAR(2)), 2),
       N'Đại đội ' + CAST((n - 1) / 150 + 1 AS NVARCHAR(3)),
       DATEADD(DAY, 16 * 365 + (n % 300), DATEADD(DAY, (n * 37) % 1500, '2002-01-01'))
FROM So
JOIN Ho  ON Ho.i  = n % 12
JOIN Dem ON Dem.i = (n / 12) % 10
JOIN Ten ON Ten.i = (n / 3) % 20;
GO

-- ---------------------------------------------------------------------
-- 5. Đảng viên giả lập: 400 người, 20 chi bộ x 20. Quy ước: tên chi bộ = tên đơn vị (MAU_THUAN E3).
-- Đây là cán bộ, giảng viên (không phải học viên) nên MaHV = NULL.
-- Đảng viên thứ 19, 20 của mỗi chi bộ là đảng viên dự bị (NgayChinhThuc rỗng).
-- ---------------------------------------------------------------------
;WITH So AS (
  SELECT TOP (400) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
  FROM sys.all_objects
),
Ho AS (SELECT * FROM (VALUES (0,N'Nguyễn'),(1,N'Trần'),(2,N'Lê'),(3,N'Phạm'),(4,N'Hoàng'),(5,N'Vũ'),(6,N'Đinh'),(7,N'Trịnh')) v(i,Ho)),
Ten AS (SELECT * FROM (VALUES (0,N'Văn Hòa'),(1,N'Đức Thịnh'),(2,N'Minh Tâm'),(3,N'Quang Huy'),(4,N'Thành Công'),(5,N'Hữu Nghĩa'),(6,N'Ngọc Anh'),(7,N'Xuân Trường'),(8,N'Đình Khoa'),(9,N'Thu Hương')) v(i,Ten))
INSERT INTO DANGVIEN (MaDV, HoTen, ChucVu, ChiBo, NgayVaoDang, NgayChinhThuc, MaHV)
SELECT 'DV' + RIGHT('000000' + CAST(n AS VARCHAR(6)), 6),
       Ho.Ho + N' ' + Ten.Ten,
       CASE (n - 1) % 20 WHEN 0 THEN N'Bí thư chi bộ' WHEN 1 THEN N'Phó bí thư chi bộ' WHEN 2 THEN N'Chi ủy viên'
            ELSE CASE WHEN n % 2 = 0 THEN N'Giảng viên' ELSE N'Cán bộ quản lý' END END,
       N'Đại đội ' + CAST((n - 1) / 20 + 1 AS NVARCHAR(3)),
       CASE WHEN (n - 1) % 20 >= 18 THEN DATEADD(DAY, n % 200, '2026-03-01')
            ELSE DATEADD(DAY, (n * 53) % 3000, '2012-01-01') END,
       CASE WHEN (n - 1) % 20 >= 18 THEN NULL
            ELSE DATEADD(YEAR, 1, DATEADD(DAY, (n * 53) % 3000, '2012-01-01')) END,
       NULL
FROM So
JOIN Ho  ON Ho.i  = n % 8
JOIN Ten ON Ten.i = (n / 8) % 10;
GO

-- ---------------------------------------------------------------------
-- 6. Tham số hệ thống (BS05) – mọi ngưỡng, thời hạn đọc từ đây.
-- ---------------------------------------------------------------------
INSERT INTO THAMSO (Ma, GiaTri, MoTa) VALUES
 ('XEPLOAI_XUATSAC', N'9.0', N'Điểm TB tối thiểu xếp loại Xuất sắc (báo cáo chưa nêu ngưỡng – BO_SUNG)'),
 ('XEPLOAI_GIOI',    N'8.0', N'Điểm TB tối thiểu xếp loại Giỏi'),
 ('XEPLOAI_KHA',     N'7.0', N'Điểm TB tối thiểu xếp loại Khá'),
 ('XEPLOAI_TB',      N'5.0', N'Điểm TB tối thiểu xếp loại Trung bình (dưới: Yếu)'),
 ('NLCH_TOT',        N'8.0', N'Điểm NLCH tối thiểu xếp loại Tốt'),
 ('NLCH_KHA',        N'6.5', N'Điểm NLCH tối thiểu xếp loại Khá (dưới: Trung bình)'),
 ('SO_THANG_DU_BI',  N'12',  N'Số tháng dự bị trước khi xét công nhận chính thức (giảm để demo)'),
 ('SO_THANG_CUNG_HOC', N'12', N'Số tháng tối thiểu đảng viên giới thiệu cùng học tập, công tác'),
 ('HAN_QD_KET_NAP',  N'60',  N'Hạn quyết định kết nạp (ngày làm việc từ nghị quyết chi bộ)'),
 ('HAN_QD_CONG_NHAN', N'30', N'Hạn quyết định công nhận chính thức (ngày làm việc từ nghị quyết chi bộ)'),
 ('HAN_CHI_BO_XET_CT', N'30', N'Hạn chi bộ xét công nhận (ngày làm việc từ khi hết thời gian dự bị)'),
 ('CON_LAI_MUC2',    N'10',  N'Còn <= số ngày làm việc này tới hạn thì cảnh báo mức 2'),
 ('GIO_LAM_VIEC_TU', N'07:00', N'Đầu giờ làm việc (giám sát sửa dữ liệu ngoài giờ)'),
 ('GIO_LAM_VIEC_DEN', N'17:00', N'Cuối giờ làm việc'),
 ('THANG_LUU_TRU',   N'24',  N'Số tháng giữ trường nhạy cảm của hồ sơ không được kết nạp (RT5)'),
 ('GIO_QUET_CANH_BAO', N'06:00', N'Giờ chạy tác vụ quét cảnh báo hằng ngày'),
 ('NGAY_TINH_TOAN',  N'',    N'Để trống = hôm nay. Đặt yyyy-MM-dd để tái hiện thử nghiệm (vd 2026-12-04, mục 7.3)'),
 ('NGUONG_RUI_RO',   N'70',  N'Điểm rủi ro >= ngưỡng này thì cảnh báo Quản trị'),
 ('SAO_LUU_DAY_DU',  N'CN 02:00', N'Lịch sao lưu đầy đủ hằng tuần (thứ, giờ)'),
 ('SAO_LUU_LOG_PHUT', N'60', N'Chu kỳ sao lưu nhật ký giao dịch (phút)');
GO

-- ---------------------------------------------------------------------
-- 7. Ngày lễ 2026–2027 (GIẢ LẬP theo lịch nghỉ phổ biến, cần cập nhật theo thông báo chính thức)
-- ---------------------------------------------------------------------
INSERT INTO DANHMUCNGAYLE (Ngay, TenNgayLe) VALUES
 ('2026-01-01', N'Tết Dương lịch'),
 ('2026-02-16', N'Tết Nguyên đán'), ('2026-02-17', N'Tết Nguyên đán'), ('2026-02-18', N'Tết Nguyên đán'),
 ('2026-02-19', N'Tết Nguyên đán'), ('2026-02-20', N'Tết Nguyên đán'),
 ('2026-04-27', N'Giỗ Tổ Hùng Vương (nghỉ bù)'),
 ('2026-04-30', N'Ngày Giải phóng miền Nam'), ('2026-05-01', N'Quốc tế Lao động'),
 ('2026-09-01', N'Quốc khánh'), ('2026-09-02', N'Quốc khánh'),
 ('2027-01-01', N'Tết Dương lịch'),
 ('2027-02-05', N'Tết Nguyên đán'), ('2027-02-08', N'Tết Nguyên đán'), ('2027-02-09', N'Tết Nguyên đán'),
 ('2027-02-10', N'Tết Nguyên đán'), ('2027-02-11', N'Tết Nguyên đán'),
 ('2027-04-16', N'Giỗ Tổ Hùng Vương'),
 ('2027-04-30', N'Ngày Giải phóng miền Nam'), ('2027-05-03', N'Quốc tế Lao động (nghỉ bù)'),
 ('2027-09-02', N'Quốc khánh'), ('2027-09-03', N'Quốc khánh');
GO

-- ---------------------------------------------------------------------
-- 8. Kết quả học tập, rèn luyện: 4 học kỳ (2024-2025, 2025-2026) x 3.000 = 12.000 dòng.
-- DiemNLCH chỉ ghi ở học kỳ 2 (từ điển). Xếp loại theo ngưỡng THAMSO.
-- HinhThucKyLuat là trường mã hóa -> để trống ở đây; NgayHetKyLuat có cho ~1% học viên.
-- ---------------------------------------------------------------------
;WITH So AS (
  SELECT TOP (3000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
  FROM sys.all_objects a CROSS JOIN sys.all_objects b
),
Ky AS (SELECT * FROM (VALUES ('2024-2025',1,1),('2024-2025',2,2),('2025-2026',1,3),('2025-2026',2,4)) v(NamHoc,HocKy,k)),
Diem AS (
  SELECT n, Ky.NamHoc, Ky.HocKy, Ky.k,
         CAST(5.0 + (ABS(CHECKSUM(n * 7919 + Ky.k * 104729)) % 450) / 100.0 AS DECIMAL(4,2)) AS DiemTB,
         CASE WHEN Ky.HocKy = 2 THEN CAST(5.0 + (ABS(CHECKSUM(n * 15485863 + Ky.k)) % 50) / 10.0 AS DECIMAL(3,1)) END AS DiemNLCH,
         ABS(CHECKSUM(n * 31 + Ky.k * 17)) % 10 AS RL
  FROM So CROSS JOIN Ky
)
INSERT INTO KETQUAHTRL (MaHV, NamHoc, HocKy, DiemTB, XepLoaiHT, XepLoaiRL, KhenThuong, HinhThucKyLuat, NgayHetKyLuat, DiemNLCH, XepLoaiNLCH)
SELECT 'HV' + RIGHT('000000' + CAST(n AS VARCHAR(6)), 6), NamHoc, HocKy, DiemTB,
       CASE WHEN DiemTB >= 9 THEN N'Xuất sắc' WHEN DiemTB >= 8 THEN N'Giỏi' WHEN DiemTB >= 7 THEN N'Khá'
            WHEN DiemTB >= 5 THEN N'Trung bình' ELSE N'Yếu' END,
       CASE WHEN RL <= 5 THEN N'Tốt' WHEN RL <= 8 THEN N'Khá' ELSE N'Trung bình' END,
       CASE WHEN DiemTB >= 9 THEN N'Giấy khen học tập' END,
       NULL,
       CASE WHEN n % 97 = 0 AND k = 4 THEN CAST('2027-06-30' AS DATE) END,
       DiemNLCH,
       CASE WHEN DiemNLCH IS NULL THEN NULL WHEN DiemNLCH >= 8 THEN N'Tốt' WHEN DiemNLCH >= 6.5 THEN N'Khá' ELSE N'Trung bình' END
FROM Diem;
GO

-- ---------------------------------------------------------------------
-- 9. Tiêu chí xét (TIEUCHIXET) mẫu. BieuThuc dùng cú pháp đơn giản, chương trình
-- phân tích an toàn (không eval). Văn bản căn cứ là giả lập.
-- ---------------------------------------------------------------------
INSERT INTO TIEUCHIXET (MaTC, NamHoc, TenTieuChi, BieuThuc, NguongGiaTri, VanBanCanCu, HieuLucTu) VALUES
 ('TC2425-01', '2024-2025', N'Học tập khá trở lên, rèn luyện tốt, năng lực chỉ huy khá',
  N'DiemTB >= 7.0 AND DiemNLCH >= 6.5 AND XepLoaiRL = ''Tốt''', 7.00, N'HD 01-HD/ĐU ngày 01/9/2024 (giả lập)', '2024-09-01'),
 ('TC2526-01', '2025-2026', N'Học tập khá trở lên, rèn luyện tốt, năng lực chỉ huy khá',
  N'DiemTB >= 7.5 AND DiemNLCH >= 7.0 AND XepLoaiRL = ''Tốt''', 7.50, N'HD 02-HD/ĐU ngày 01/9/2025 (giả lập)', '2025-09-01');
GO

-- ---------------------------------------------------------------------
-- 10. Tài khoản mẫu (mật khẩu: xem README.md). TrangThai: 0 hoạt động, 1 khóa, 2 tạm khóa.
-- PhamViDonVi NULL = toàn Học viện (chỉ CBT, Quản trị – MAU_THUAN E2).
-- ND00000000 'hethong' là tài khoản của tác vụ nền, bị khóa đăng nhập (MAU_THUAN E7).
-- ---------------------------------------------------------------------
INSERT INTO NGUOIDUNG (MaND, TenDangNhap, MatKhauHash, MaNhom, MaHV, PhamViDonVi, TrangThai, SoLanSai) VALUES
 ('ND00000000', 'hethong',   '4665beca6cb2ba43f88af7e254b1c394$c304e0edb26a548c294e79ef2248a364d2f34946ebded9079a3f83eba867cfdd', 'QTR', NULL, NULL, 1, 0),
 ('ND00000001', 'cbq01',     'd8d651b7deffbf7f9c7b420d217db702$7a58d35b954f89cfec11c12c3cda9e20c5db9990ee6db00672cec6f247bb50df', 'CBQ', NULL, N'Đại đội 1', 0, 0),
 ('ND00000002', 'cbq02',     '394e44f708e3512cb93f92bcbdc3138c$248e9e0386fd888d7c20d12eb1d2615a096faa280e8ca230dcb9273a962de614', 'CBQ', NULL, N'Đại đội 2', 0, 0),
 ('ND00000003', 'chiuy01',   '0e8eafe1f3ebdf74c14b45fd200330e6$663d33f70eed460db0db1fcc4f44709bdaf306214e90c1cdcff4aa363051971e', 'CUY', NULL, N'Đại đội 1', 0, 0),
 ('ND00000004', 'chiuy02',   'b97a9b703a921c35c19f5d658200eeb1$68a5e26c7518e2b09d9fcc74e0be2967ddfddfd5eedfbb4ae99d943d6000e99b', 'CUY', NULL, N'Đại đội 2', 0, 0),
 ('ND00000005', 'cbt01',     'bca51aea21032f295e349f94f178eac1$77c7c9813e170bcc471da3e72e46cce126e8158df69b049bddccb46b0cdafb2a', 'CBT', NULL, NULL, 0, 0),
 ('ND00000006', 'hocvien01', '576ca62c08b91da2332b6da58947e539$8501831ee777078fd6ce773aa3ef538d272a538f0ac02e17ff4d3274a1a157cb', 'HVI', 'HV000001', N'Đại đội 1', 0, 0),
 ('ND00000007', 'hocvien02', 'f4dc3e77c88017030e567533cbc483f2$a1e130c4a5f0b7a0eef661fc18d8586ab0bb967e0849ff2538ffab85ec2b4f72', 'HVI', 'HV000151', N'Đại đội 2', 0, 0),
 ('ND00000008', 'quantri',   '7cdbe6f2d95782e521ee864bd7eb9fb0$7e0f5f00712a63c368aa5abd5629e8a05a66c24f72a7f7ceae8f3d257558ae17', 'QTR', NULL, NULL, 0, 0);
GO
