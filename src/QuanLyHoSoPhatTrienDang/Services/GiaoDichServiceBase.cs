using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Lớp nền cho mọi thao tác trên bảng giao dịch (kiểm soát K – mục 4.3):
/// gán NguoiTao/NguoiSua/NgayTao/NgaySua, tăng SoPhienBan (khóa lạc quan),
/// kiểm tra TrangThaiDuyet, tính MaKiemTra, ghi nhật ký chuỗi băm không lộ dữ liệu nhạy cảm.
/// </summary>
public class GiaoDichServiceBase(
    AppDbContext db,
    MaKiemTraService maKiemTra,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung)
{
    protected AppDbContext Db => db;
    protected MaKiemTraService MaKiemTra => maKiemTra;
    protected NhatKyService NhatKy => nhatKy;
    protected INguoiDungHienTai NguoiDung => nguoiDung;

    /// <summary>Chuẩn bị trường kiểm soát khi thêm mới bản ghi giao dịch.</summary>
    public void ChuanBiThem(string bang, IBanGhiGiaoDich banGhi, IEnumerable<object>? cacDongCon = null)
    {
        if (banGhi.TrangThaiDuyet > TrangThaiDuyet.DaNhap)
            banGhi.TrangThaiDuyet = TrangThaiDuyet.DaNhap;
        banGhi.NguoiTao = nguoiDung.MaND;
        banGhi.NgayTao = DateTime.Now;
        banGhi.NguoiSua = null;
        banGhi.NgaySua = null;
        banGhi.SoPhienBan = 1;
        banGhi.MaKiemTra = MaKiemTraService.Tinh(bang, banGhi, cacDongCon, MaKiemTraService.BangConCua(bang));
    }

    /// <summary>Kiểm tra sớm trước khi thay đổi thuộc tính của bản ghi đang được EF theo dõi.</summary>
    public static void KiemTraCoTheSua(IBanGhiGiaoDich banGhi, int? soPhienBanGuiLen = null, bool choPhepMoKhoa = false)
    {
        if (!choPhepMoKhoa && banGhi.TrangThaiDuyet == TrangThaiDuyet.DaDuyet)
            throw new BanGhiDaKhoa();
        if (soPhienBanGuiLen.HasValue && banGhi.SoPhienBan != soPhienBanGuiLen.Value)
            throw new XungDotPhienBan();
    }

    /// <summary>Chuẩn bị trường kiểm soát khi sửa bản ghi giao dịch (chặn bản ghi đã khóa và kiểm tra SoPhienBan).</summary>
    public void ChuanBiSua(
        string bang,
        IBanGhiGiaoDich banGhi,
        int? soPhienBanGuiLen = null,
        IEnumerable<object>? cacDongCon = null,
        bool choPhepMoKhoa = false)
    {
        KiemTraCoTheSua(banGhi, soPhienBanGuiLen, choPhepMoKhoa);

        banGhi.NguoiSua = nguoiDung.MaND;
        banGhi.NgaySua = DateTime.Now;
        banGhi.SoPhienBan++;
        banGhi.MaKiemTra = MaKiemTraService.Tinh(bang, banGhi, cacDongCon, MaKiemTraService.BangConCua(bang));
    }

    /// <summary>Chuyển bản ghi sang TrangThaiDuyet = 3 (đã duyệt – khóa) và tính lại MaKiemTra.</summary>
    public void ChuanBiDuyet(string bang, IBanGhiGiaoDich banGhi, int? soPhienBanGuiLen = null, IEnumerable<object>? cacDongCon = null)
    {
        if (banGhi.TrangThaiDuyet == TrangThaiDuyet.DaDuyet)
            throw new BanGhiDaKhoa("Bản ghi đã được duyệt và khóa trước đó.");
        if (soPhienBanGuiLen.HasValue && banGhi.SoPhienBan != soPhienBanGuiLen.Value)
            throw new XungDotPhienBan();

        banGhi.TrangThaiDuyet = TrangThaiDuyet.DaDuyet;
        banGhi.NguoiSua = nguoiDung.MaND;
        banGhi.NgaySua = DateTime.Now;
        banGhi.SoPhienBan++;
        banGhi.MaKiemTra = MaKiemTraService.Tinh(bang, banGhi, cacDongCon, MaKiemTraService.BangConCua(bang));
    }

    /// <summary>Chặn xóa bản ghi đã duyệt – khóa.</summary>
    public static void KiemTraXoa(IBanGhiGiaoDich banGhi)
    {
        if (banGhi.TrangThaiDuyet == TrangThaiDuyet.DaDuyet)
            throw new BanGhiDaKhoa("Bản ghi đã khóa, không thể xóa.");
    }

    /// <summary>
    /// Chuyển bản ghi thành JSON ngắn gọn để lưu nhật ký, che toàn bộ trường nhạy cảm.
    /// </summary>
    public static string TomTatAnToan(string bang, object banGhi)
    {
        var tuDien = new Dictionary<string, string?>();
        foreach (var prop in banGhi.GetType().GetProperties())
        {
            if (TruongNhayCam.La(bang, prop.Name))
            {
                var gt = prop.GetValue(banGhi);
                tuDien[prop.Name] = gt == null ? null : "[DA_CHE]";
                continue;
            }
            var val = prop.GetValue(banGhi);
            tuDien[prop.Name] = val switch
            {
                null => null,
                DateTime dt => dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                string s => s.TrimEnd(),
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                _ => val.ToString()
            };
        }
        return JsonSerializer.Serialize(tuDien);
    }

    /// <summary>
    /// Thực thi cập nhật bản ghi đã khóa bằng SESSION_CONTEXT('MoKhoaTam') = 1 trong một giao tác (mục 4.1.4b bước 4).
    /// </summary>
    public async Task MoKhoaTamThucThiAsync(Func<Task> hanhDong)
    {
        var tuMoGiaoTac = db.Database.CurrentTransaction == null;
        var gd = tuMoGiaoTac ? await db.Database.BeginTransactionAsync() : null;
        try
        {
            await db.Database.ExecuteSqlRawAsync("EXEC sp_set_session_context @key = N'MoKhoaTam', @value = 1;");
            try
            {
                await hanhDong();
            }
            finally
            {
                await db.Database.ExecuteSqlRawAsync("EXEC sp_set_session_context @key = N'MoKhoaTam', @value = NULL;");
            }
            if (gd != null) await gd.CommitAsync();
        }
        finally
        {
            if (gd != null) await gd.DisposeAsync();
        }
    }
}
