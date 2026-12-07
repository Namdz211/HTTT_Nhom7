-- =====================================================================
-- bosung.sql – Các thay đổi NGOÀI từ điển dữ liệu của báo cáo Nhóm 8.
-- Chạy SAU schema.sql. Mỗi mục có mã tham chiếu tới docs/BO_SUNG.md (BS..)
-- và docs/MAU_THUAN.md. Không đổi tên bảng/trường của schema.sql.
-- Chạy bằng: sqlcmd -I -f 65001 (cột tính PERSISTED cần QUOTED_IDENTIFIER ON)
-- =====================================================================
SET NOCOUNT ON;
GO

-- ---------------------------------------------------------------------
-- BS01 (MAU_THUAN A1): sửa cột tính TyLeTanThanh bị tràn số khi số phiếu >= 10.
-- DECIMAL(5,4) chỉ chứa tối đa 9,9999 -> đổi thành DECIMAL(9,4). Giữ nguyên tên cột.
-- ---------------------------------------------------------------------
ALTER TABLE NQGIOITHIEUDOAN DROP COLUMN TyLeTanThanh;
ALTER TABLE NQGIOITHIEUDOAN ADD TyLeTanThanh AS (CAST(SoTanThanh AS DECIMAL(9,4)) / NULLIF(TongSoUyVien,0)) PERSISTED;
ALTER TABLE NQKETNAP DROP COLUMN TyLeTanThanh;
ALTER TABLE NQKETNAP ADD TyLeTanThanh AS (CAST(SoTanThanh AS DECIMAL(9,4)) / NULLIF(TongSoDV,0)) PERSISTED;
ALTER TABLE NQDANGUYKN DROP COLUMN TyLeTanThanh;
ALTER TABLE NQDANGUYKN ADD TyLeTanThanh AS (CAST(SoTanThanh AS DECIMAL(9,4)) / NULLIF(TongSoCapUy,0)) PERSISTED;
ALTER TABLE NQCHINHTHUC DROP COLUMN TyLeTanThanh;
ALTER TABLE NQCHINHTHUC ADD TyLeTanThanh AS (CAST(SoTanThanh AS DECIMAL(9,4)) / NULLIF(TongSoDV,0)) PERSISTED;
ALTER TABLE NQDANGUYCT DROP COLUMN TyLeTanThanh;
ALTER TABLE NQDANGUYCT ADD TyLeTanThanh AS (CAST(SoTanThanh AS DECIMAL(9,4)) / NULLIF(TongSoCapUy,0)) PERSISTED;
GO

-- ---------------------------------------------------------------------
-- BS02 (MAU_THUAN A3): CHECK GioiTinh IN ('Nam','Nữ') dùng chuỗi không có tiền tố N
-- nên 'Nữ' bị đổi thành 'N?' theo bảng mã của CSDL -> nhập 'Nữ' bị từ chối.
-- Tạo lại ràng buộc cùng tên với N'Nữ'.
-- ---------------------------------------------------------------------
ALTER TABLE HOCVIEN DROP CONSTRAINT CK_HOCVIEN_1;
ALTER TABLE HOCVIEN ADD CONSTRAINT CK_HOCVIEN_1 CHECK (GioiTinh IN (N'Nam', N'Nữ'));
GO

-- ---------------------------------------------------------------------
-- BS03 (MAU_THUAN B1, B2): YEUCAUDIEUCHINH – trường mục 4.1.4b và 6.4 cần mà từ điển thiếu.
-- ---------------------------------------------------------------------
ALTER TABLE YEUCAUDIEUCHINH ADD
  MaBanGhi      VARCHAR(30)   NULL,   -- khóa bản ghi cần sửa (4.1.4b)
  NguoiTao      CHAR(10)      NULL,   -- người gửi yêu cầu; dùng chống tự duyệt (4.1.4b bước 2)
  NgayTao       DATETIME2     NOT NULL CONSTRAINT DF_YEUCAUDIEUCHINH_NgayTao DEFAULT SYSDATETIME(),
  LyDoTuChoi    NVARCHAR(500) NULL,   -- bắt buộc khi từ chối (4.1.4b bước 3)
  NguonYeuCau   VARCHAR(10)   NULL,   -- CanhBao / HocVien / CanBo (6.4)
  HanTraLoi     DATE          NULL,   -- hạn trả lời yêu cầu thu thập (6.4)
  MaCB          BIGINT        NULL,   -- cảnh báo sinh ra yêu cầu (6.4)
  KetQuaThuThap NVARCHAR(500) NULL;   -- kết quả thu thập bổ sung trả về (6.4)
GO
ALTER TABLE YEUCAUDIEUCHINH ADD
  CONSTRAINT FK_YEUCAUDIEUCHINH_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES NGUOIDUNG(MaND),
  CONSTRAINT FK_YEUCAUDIEUCHINH_MaCB FOREIGN KEY (MaCB) REFERENCES CANHBAO(MaCB),
  CONSTRAINT CK_YEUCAUDIEUCHINH_NguonYeuCau CHECK (NguonYeuCau IN ('CanhBao','HocVien','CanBo')),
  CONSTRAINT CK_YEUCAUDIEUCHINH_TuDuyet CHECK (MaNDXuLy IS NULL OR NguoiTao IS NULL OR MaNDXuLy <> NguoiTao),
  CONSTRAINT CK_YEUCAUDIEUCHINH_LyDo CHECK (TrangThai <> 2 OR LEN(LyDoTuChoi) > 0);
GO

-- ---------------------------------------------------------------------
-- BS04 (MAU_THUAN E4 – nhóm đã chốt MaDV khác MaHV): liên kết đảng viên với học viên.
-- ---------------------------------------------------------------------
ALTER TABLE DANGVIEN ADD MaHV CHAR(10) NULL
  CONSTRAINT FK_DANGVIEN_MaHV FOREIGN KEY REFERENCES HOCVIEN(MaHV);
GO
CREATE UNIQUE INDEX UX_DANGVIEN_MaHV ON DANGVIEN(MaHV) WHERE MaHV IS NOT NULL;
GO

-- ---------------------------------------------------------------------
-- BS05: tham số hệ thống và danh mục ngày lễ (không hard-code trong chương trình).
-- ---------------------------------------------------------------------
CREATE TABLE DANHMUCNGAYLE (
  Ngay      DATE          NOT NULL,
  TenNgayLe NVARCHAR(100) NOT NULL,
  CONSTRAINT PK_DANHMUCNGAYLE PRIMARY KEY (Ngay)
);
GO
CREATE TABLE THAMSO (
  Ma     VARCHAR(30)   NOT NULL,
  GiaTri NVARCHAR(200) NOT NULL,
  MoTa   NVARCHAR(300) NULL,
  CONSTRAINT PK_THAMSO PRIMARY KEY (Ma)
);
GO

-- ---------------------------------------------------------------------
-- BS06 (MAU_THUAN F2): nới cột lưu bản mã AES-256-GCM (Base64 'nonce.tag.cipher').
-- Độ rộng = 4 x (độ dài bản rõ theo từ điển) + 42 (UTF-8 tối đa 3 byte/ký tự tiếng Việt).
-- Chương trình vẫn kiểm tra độ dài BẢN RÕ theo từ điển.
-- ---------------------------------------------------------------------
ALTER TABLE LYLICH ALTER COLUMN TonGiao NVARCHAR(200) NULL;          -- bản rõ 30
ALTER TABLE LYLICH ALTER COLUMN NoiO NVARCHAR(900) NULL;             -- bản rõ 200
ALTER TABLE CT_LYLICH ALTER COLUMN TonGiaoTN NVARCHAR(200) NULL;     -- bản rõ 30
ALTER TABLE CT_LYLICH ALTER COLUMN NoiO NVARCHAR(900) NULL;          -- bản rõ 200
ALTER TABLE CT_PHIEUXACMINH ALTER COLUMN NoiDungXM NVARCHAR(MAX) NULL; -- bản rõ 1000
ALTER TABLE KETQUAHTRL ALTER COLUMN HinhThucKyLuat NVARCHAR(450) NULL; -- bản rõ 100
GO

-- ---------------------------------------------------------------------
-- BS07 (MAU_THUAN C3): KEHOACHPTD dùng cùng thang TrangThaiDuyet 0..3 (3 = đã duyệt, khóa).
-- ---------------------------------------------------------------------
UPDATE KEHOACHPTD SET TrangThaiDuyet = 1 WHERE TrangThaiDuyet IS NULL;
ALTER TABLE KEHOACHPTD ADD CONSTRAINT DF_KEHOACHPTD_TrangThaiDuyet DEFAULT 1 FOR TrangThaiDuyet;
ALTER TABLE KEHOACHPTD ADD CONSTRAINT CK_KEHOACHPTD_3 CHECK (TrangThaiDuyet BETWEEN 0 AND 3);
GO

-- ---------------------------------------------------------------------
-- BS08: chỉ mục (mục 6.3, 10.2).
-- KETQUAHTRL: khóa chính (MaHV, NamHoc, HocKy) đã là chỉ mục cụm theo (MaHV, NamHoc);
-- thêm chỉ mục theo (NamHoc, HocKy) cho truy vấn rà soát nguồn theo đợt.
-- ---------------------------------------------------------------------
CREATE INDEX IX_CANHBAO_NgayPhatSinh ON CANHBAO(NgayPhatSinh);
CREATE INDEX IX_CANHBAO_Loai_HV ON CANHBAO(LoaiCB, MaHV, NgayPhatSinh);
CREATE INDEX IX_SUKIENGIAMSAT_ThoiGian ON SUKIENGIAMSAT(ThoiGian);
CREATE INDEX IX_KETQUAHTRL_NamHoc_HocKy ON KETQUAHTRL(NamHoc, HocKy)
  INCLUDE (DiemTB, DiemNLCH, XepLoaiRL, NgayHetKyLuat);
CREATE INDEX IX_NHATKYTHAOTAC_MaND_ThoiGian ON NHATKYTHAOTAC(MaND, ThoiGian);
CREATE INDEX IX_LICHSUDANGNHAP_MaND_ThoiGian ON LICHSUDANGNHAP(MaND, ThoiGian);
CREATE INDEX IX_HOCVIEN_DonVi ON HOCVIEN(DonVi);
GO

-- BS12: Đổi TIEUCHIXET.BieuThuc sang NVARCHAR(200) để chứa chuỗi tiếng Việt có dấu (vd 'Tốt')
ALTER TABLE TIEUCHIXET ALTER COLUMN BieuThuc NVARCHAR(200) NULL;
GO

-- BS13: View chỉ đọc V_LECH_KEHOACH nối kế hoạch và ngày thực tế theo quy tắc G8
CREATE OR ALTER VIEW V_LECH_KEHOACH AS
SELECT
    kh.MaKH,
    kh.NamHoc,
    kh.DonVi,
    kh.TrangThaiDuyet,
    ct.MaHV,
    hv.HoTen,
    ct.MocBoiDuong,
    (SELECT MAX(COALESCE(g.DenNgay, g.NgayCap)) FROM GIAYCNBD g WHERE g.MaHV = ct.MaHV) AS ThucTeBoiDuong,
    ct.MocNopHoSo,
    (SELECT MAX(d.NgayTiepNhan) FROM DONXIN d WHERE d.MaHV = ct.MaHV) AS ThucTeNopHoSo,
    ct.MocThamTra,
    (SELECT MAX(l.NgayThamTra) FROM LYLICH l WHERE l.MaHV = ct.MaHV) AS ThucTeThamTra,
    ct.MocXetKetNap,
    (SELECT MAX(n.NgayHop) FROM NQKETNAP n WHERE n.MaHV = ct.MaHV) AS ThucTeXetKetNap,
    ct.MocQuyetDinh,
    (SELECT MAX(du.NgayQDKetNap) FROM NQDANGUYKN du INNER JOIN NQKETNAP n ON du.SoNQ = n.SoNQ WHERE n.MaHV = ct.MaHV) AS ThucTeQuyetDinh
FROM CT_KEHOACHPTD ct
INNER JOIN KEHOACHPTD kh ON ct.MaKH = kh.MaKH
INNER JOIN HOCVIEN hv ON ct.MaHV = hv.MaHV;
GO

-- BS14: View chỉ đọc V_TONGHOP_NGUON phục vụ phân tích ISR phần I (mục 6.2)
CREATE OR ALTER VIEW V_TONGHOP_NGUON AS
SELECT
    hv.DonVi,
    COUNT(DISTINCT hv.MaHV) AS TongHocVien,
    COUNT(DISTINCT ct.MaHV) AS SoTrongNguon,
    COUNT(DISTINCT ll.MaHV) AS SoCoLyLich,
    COUNT(DISTINCT px.SoLyLich) AS SoPhaiXacMinhBoSung
FROM HOCVIEN hv
LEFT JOIN CT_DSNGUON ct ON hv.MaHV = ct.MaHV
LEFT JOIN LYLICH ll ON hv.MaHV = ll.MaHV
LEFT JOIN PHIEUXACMINH px ON ll.SoLyLich = px.SoLyLich
GROUP BY hv.DonVi;
GO
