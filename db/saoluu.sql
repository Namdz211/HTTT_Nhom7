-- =====================================================================
-- saoluu.sql – Mẫu lệnh sao lưu & phục hồi CSDL QLHoSoPhatTrienDang.
-- Lưu ý (MAU_THUAN F5): SQL Server Express / LocalDB KHÔNG hỗ trợ tùy chọn
-- BACKUP ... WITH ENCRYPTION; khi triển khai trên bản Standard/Enterprise,
-- bổ sung chứng chỉ và mệnh đề WITH ENCRYPTION (ALGORITHM = AES_256, ...).
-- =====================================================================

-- 1. Sao lưu đầy đủ (Full Backup)
-- BACKUP DATABASE [QLHoSoPhatTrienDang]
-- TO DISK = N'C:\Backup\QLHoSoPhatTrienDang_Full.bak'
-- WITH INIT, FORMAT, NAME = N'Sao lưu đầy đủ QLHoSoPhatTrienDang';

-- 2. Sao lưu nhật ký giao dịch (Transaction Log - yêu cầu Recovery Model FULL)
-- BACKUP LOG [QLHoSoPhatTrienDang]
-- TO DISK = N'C:\Backup\QLHoSoPhatTrienDang_Log.trn'
-- WITH INIT, NAME = N'Sao lưu nhật ký QLHoSoPhatTrienDang';

-- 3. Phục hồi (Restore)
-- USE master;
-- ALTER DATABASE [QLHoSoPhatTrienDang] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
-- RESTORE DATABASE [QLHoSoPhatTrienDang]
-- FROM DISK = N'C:\Backup\QLHoSoPhatTrienDang_Full.bak'
-- WITH REPLACE;
-- ALTER DATABASE [QLHoSoPhatTrienDang] SET MULTI_USER;
