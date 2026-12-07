using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

public record TepSaoLuuThongTin(string TenTep, string DuongDan, long KichThuocByte, DateTime NgayTao);

/// <summary>
/// Sao lưu CSDL trên SQL Server LocalDB và ghi SUKIENGIAMSAT (NguonSK = 'SaoLuu').
/// Lưu ý giới hạn Express/LocalDB: không hỗ trợ BACKUP ... WITH ENCRYPTION (MAU_THUAN F5).
/// </summary>
public class SaoLuuService(AppDbContext db, IConfiguration configuration, INguoiDungHienTai nguoiDung)
{
    public string ThuMucSaoLuu
    {
        get
        {
            var cfg = configuration["BaoMat:ThuMucSaoLuu"];
            return string.IsNullOrWhiteSpace(cfg)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QLHoSoPhatTrienDang", "saoluu")
                : Environment.ExpandEnvironmentVariables(cfg);
        }
    }

    public List<TepSaoLuuThongTin> DanhSachTep()
    {
        if (!Directory.Exists(ThuMucSaoLuu)) return [];
        return Directory.GetFiles(ThuMucSaoLuu, "*.bak")
            .Select(f => new FileInfo(f))
            .OrderByDescending(f => f.CreationTime)
            .Select(f => new TepSaoLuuThongTin(f.Name, f.FullName, f.Length, f.CreationTime))
            .ToList();
    }

    public async Task<string> SaoLuuDayDuAsync()
    {
        Directory.CreateDirectory(ThuMucSaoLuu);
        var tenCsdl = db.Database.GetDbConnection().Database;
        if (string.IsNullOrWhiteSpace(tenCsdl)) tenCsdl = "QLHoSoPhatTrienDang";

        var tenTep = $"{tenCsdl}_{DateTime.Now:yyyyMMdd_HHmmss}.bak";
        var duongDan = Path.Combine(ThuMucSaoLuu, tenTep);
        var sql = $"BACKUP DATABASE [{tenCsdl.Replace("]", "]]")}] TO DISK = N'{duongDan.Replace("'", "''")}' WITH INIT, FORMAT;";

        await db.Database.ExecuteSqlRawAsync(sql);

        db.SUKIENGIAMSAT.Add(new SUKIENGIAMSAT
        {
            NguonSK = "SaoLuu",
            MaND = string.IsNullOrWhiteSpace(nguoiDung.MaND) ? NguoiDungHeThong.Ma : nguoiDung.MaND,
            MoTa = $"Sao lưu đầy đủ CSDL {tenCsdl} -> {tenTep} (LocalDB chưa hỗ trợ WITH ENCRYPTION)",
            DiemRuiRo = 0,
            ThoiGian = DateTime.Now
        });
        await db.SaveChangesAsync();
        return duongDan;
    }
}
