-- =====================================================================
-- seed_ra_quyet_dinh.sql – Dữ liệu giả lập tái hiện mục 7.3 (KH2026-D1).
-- Quy ước MAU_THUAN G6: Bảng 1 dùng HV000001..HV000012; Bảng 2 dùng HV000106..HV000110
-- để hai bảng thử nghiệm cùng tồn tại không xung đột trạng thái trên một CSDL demo.
-- =====================================================================
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM KEHOACHPTD WHERE MaKH = 'KH2026-D1')
BEGIN
  INSERT INTO KEHOACHPTD (MaKH, NamHoc, DonVi, ChiTieuKetNap, ChiTieuNguon, TrangThaiDuyet)
  VALUES ('KH2026-D1', '2026-2027', N'Đại đội 1', 12, 20, 1);

  -- Bảng 1 mục 7.3: 12 học viên HV000001..HV000012, mỗi học viên cách 15 ngày từ 2026-09-16
  INSERT INTO CT_KEHOACHPTD (MaKH, MaHV, MocXetKetNap) VALUES
   ('KH2026-D1', 'HV000001', '2026-09-16'),
   ('KH2026-D1', 'HV000002', '2026-10-01'),
   ('KH2026-D1', 'HV000003', '2026-10-16'),
   ('KH2026-D1', 'HV000004', '2026-10-31'),
   ('KH2026-D1', 'HV000005', '2026-11-15'),
   ('KH2026-D1', 'HV000006', '2026-11-30'),
   ('KH2026-D1', 'HV000007', '2026-12-15'),
   ('KH2026-D1', 'HV000008', '2026-12-30'),
   ('KH2026-D1', 'HV000009', '2027-01-14'),
   ('KH2026-D1', 'HV000010', '2027-01-29'),
   ('KH2026-D1', 'HV000011', '2027-02-13'),
   ('KH2026-D1', 'HV000012', '2027-02-28');

  UPDATE KEHOACHPTD SET TrangThaiDuyet = 3 WHERE MaKH = 'KH2026-D1';

  -- 4 học viên đã xét ở Bảng 1
  INSERT INTO NQKETNAP (SoNQ, MaHV, MaDVGiupDo, NgayHop, TongSoDV, SoCoMat, SoTanThanh, NoiDung, KetQuaThamDinh, TrangThaiDuyet) VALUES
   ('DEMO-73-01', 'HV000001', 'DV000001', '2026-09-14', 12, 12, 12, N'Nghị quyết mẫu 7.3', N'Đạt', 3),
   ('DEMO-73-02', 'HV000002', 'DV000001', '2026-10-05', 12, 12, 11, N'Nghị quyết mẫu 7.3', N'Đạt', 3),
   ('DEMO-73-03', 'HV000003', 'DV000001', '2026-10-20', 12, 12, 11, N'Nghị quyết mẫu 7.3', N'Đạt', 3),
   ('DEMO-73-05', 'HV000005', 'DV000001', '2026-11-10', 12, 12, 12, N'Nghị quyết mẫu 7.3', N'Đạt', 3);

  -- Bảng 2 mục 7.3 (dùng HV000106..HV000110 theo MAU_THUAN G6)
  INSERT INTO NQKETNAP (SoNQ, MaHV, MaDVGiupDo, NgayHop, TongSoDV, SoCoMat, SoTanThanh, NoiDung, KetQuaThamDinh, NgayLeKetNap, TrangThaiDuyet) VALUES
   ('DEMO-73-T2-06', 'HV000106', 'DV000001', '2026-08-20', 12, 12, 11, N'Thử nghiệm 7.3 bảng 2 (60 ngày - quá hạn)', N'Đạt', NULL, 2),
   ('DEMO-73-T2-07', 'HV000107', 'DV000001', '2026-10-02', 12, 12, 11, N'Thử nghiệm 7.3 bảng 2 (60 ngày - đang chờ)', N'Đạt', NULL, 2),
   ('DEMO-73-T2-08', 'HV000108', 'DV000001', '2026-09-10', 12, 12, 11, N'Thử nghiệm 7.3 bảng 2 (60 ngày - đã xong)', N'Đạt', NULL, 3),
   ('DEMO-73-T2-09', 'HV000109', 'DV000001', '2025-10-01', 12, 12, 11, N'Thử nghiệm 7.3 bảng 2 (30 ngày QĐ CT)', N'Đạt', '2025-10-10', 3),
   ('DEMO-73-T2-10', 'HV000110', 'DV000001', '2025-10-01', 12, 12, 11, N'Thử nghiệm 7.3 bảng 2 (30 ngày chi bộ xét CT)', N'Đạt', '2025-10-15', 3);

  INSERT INTO NQDANGUYKN (SoNQDU, SoNQ, NgayHop, TongSoCapUy, SoCoMat, SoTanThanh, SoQDKetNap, NgayQDKetNap, TrangThaiDuyet) VALUES
   ('DEMO-73-DU08', 'DEMO-73-T2-08', '2026-11-15', 9, 9, 9, 'DEMO-QDK-08', '2026-11-20', 3),
   ('DEMO-73-DU09', 'DEMO-73-T2-09', '2025-10-05', 9, 9, 9, 'DEMO-QDK-09', '2025-10-08', 3),
   ('DEMO-73-DU10', 'DEMO-73-T2-10', '2025-10-05', 9, 9, 9, 'DEMO-QDK-10', '2025-10-08', 3);

  INSERT INTO NQCHINHTHUC (SoNQCT, SoNQ, NgayHop, TongSoDV, SoCoMat, SoTanThanh, TrangThaiDuyet) VALUES
   ('DEMO-73-CT09', 'DEMO-73-T2-09', '2026-11-02', 12, 12, 12, 2);
END
GO
