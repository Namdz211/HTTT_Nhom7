using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Nhật ký thao tác có chuỗi băm (Bảng 7, mục 6.3, 9.3).
/// HashDong = SHA-256(nội dung dòng + HashTruoc) – đúng Phụ lục B (MAU_THUAN F1, đã chốt).
/// Nội dung dòng = MaND|ThoiGian|BangDuLieu|KhoaBanGhi|HanhDong|GiaTriCu|GiaTriMoi.
/// GiaTriCu/GiaTriMoi KHÔNG chứa trường nhạy cảm dạng rõ (bên gọi che trước).
/// </summary>
public class NhatKyService(AppDbContext db)
{
    public const string HashDau = "0000000000000000000000000000000000000000000000000000000000000000";

    public static string NoiDungDong(string maND, DateTime thoiGian, string? bang, string? khoa, string hanhDong,
        string? giaTriCu, string? giaTriMoi) =>
        string.Join("|", maND.Trim(), thoiGian.ToString("yyyy-MM-ddTHH:mm:ss.fffffff"), bang ?? "", khoa ?? "",
            hanhDong, giaTriCu ?? "", giaTriMoi ?? "");

    public static string TinhHash(string noiDungDong, string hashTruoc) => Bam.Sha256Hex(noiDungDong + hashTruoc);

    /// <summary>
    /// Ghi một dòng nhật ký (I/U/D/V). Chạy trong giao tác hiện tại nếu có; khóa ứng dụng
    /// 'NHATKYTHAOTAC' bảo đảm hai người ghi đồng thời không cùng nối vào một HashTruoc.
    /// </summary>
    public async Task GhiAsync(string maND, string? bang, string? khoa, char hanhDong, string? giaTriCu, string? giaTriMoi)
    {
        var tuMoGiaoTac = db.Database.CurrentTransaction == null;
        var gd = tuMoGiaoTac ? await db.Database.BeginTransactionAsync() : null;
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "EXEC sp_getapplock @Resource = 'NHATKYTHAOTAC', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000");
            var hashTruoc = await db.NHATKYTHAOTAC.OrderByDescending(n => n.MaNK).Select(n => n.HashDong).FirstOrDefaultAsync() ?? HashDau;
            var thoiGian = DateTime.Now;
            var dong = new NHATKYTHAOTAC
            {
                MaND = maND,
                ThoiGian = thoiGian,
                BangDuLieu = bang,
                KhoaBanGhi = khoa is { Length: > 30 } ? khoa[..30] : khoa,
                HanhDong = hanhDong.ToString(),
                GiaTriCu = giaTriCu,
                GiaTriMoi = giaTriMoi,
                HashTruoc = hashTruoc,
            };
            dong.HashDong = TinhHash(NoiDungDong(dong.MaND, thoiGian, dong.BangDuLieu, dong.KhoaBanGhi, dong.HanhDong, giaTriCu, giaTriMoi), hashTruoc);
            db.NHATKYTHAOTAC.Add(dong);
            await db.SaveChangesAsync();
            if (gd != null) await gd.CommitAsync();
        }
        finally
        {
            if (gd != null) await gd.DisposeAsync();
        }
    }

    /// <summary>
    /// Kiểm tra toàn bộ chuỗi theo thứ tự MaNK. Trả MaNK của dòng ĐẦU TIÊN sai lệch, null nếu toàn vẹn.
    /// </summary>
    public async Task<KetQuaKiemTraChuoi> KiemTraChuoiAsync()
    {
        var hashTruoc = HashDau;
        long soDong = 0;
        await foreach (var d in db.NHATKYTHAOTAC.AsNoTracking().OrderBy(n => n.MaNK).AsAsyncEnumerable())
        {
            soDong++;
            var dungHashTruoc = (d.HashTruoc ?? "") == hashTruoc;
            var tinhLai = TinhHash(NoiDungDong(d.MaND, d.ThoiGian, d.BangDuLieu, d.KhoaBanGhi, d.HanhDong ?? "", d.GiaTriCu, d.GiaTriMoi), d.HashTruoc ?? "");
            if (!dungHashTruoc || tinhLai != d.HashDong)
                return new KetQuaKiemTraChuoi(soDong, d.MaNK,
                    !dungHashTruoc ? "HashTruoc không khớp HashDong của dòng trước (dòng bị xóa/chèn)" : "Nội dung dòng đã bị sửa (HashDong không khớp)");
            hashTruoc = d.HashDong;
        }
        return new KetQuaKiemTraChuoi(soDong, null, null);
    }
}

public record KetQuaKiemTraChuoi(long SoDongDaKiemTra, long? MaNKSaiDauTien, string? LyDo)
{
    public bool ToanVen => MaNKSaiDauTien == null;
}
