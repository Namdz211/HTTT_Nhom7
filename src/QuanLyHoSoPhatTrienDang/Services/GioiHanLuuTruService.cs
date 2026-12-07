using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Giới hạn lưu trữ (mục 11.2 RT5): xóa trường nhạy cảm của hồ sơ không được kết nạp sau 24 tháng.
/// </summary>
public class GioiHanLuuTruService(
    AppDbContext db,
    MaKiemTraService maKiemTra,
    NhatKyService nhatKy,
    ThamSoService thamSo)
    : GiaoDichServiceBase(db, maKiemTra, nhatKy, new NguoiDungHeThong())
{
    public async Task<int> XoaTruongNhayCamQuaHanAsync(DateTime? homNayOverride = null)
    {
        var soThang = thamSo.LayInt("THANG_LUU_TRU", 24);
        var moc = (homNayOverride ?? thamSo.HomNay()).Date.AddMonths(-soThang);

        var daKetNap = (await Db.DANGVIEN.AsNoTracking()
            .Where(d => d.MaHV != null)
            .Select(d => d.MaHV!)
            .ToListAsync())
            .Select(m => m.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var hoSoQuaHan = await Db.LYLICH
            .Where(l => l.NgayKhai <= moc && (l.TonGiao != null || l.NoiO != null || l.LichSuBanThan != null))
            .ToListAsync();

        var ungVien = hoSoQuaHan.Where(l => !daKetNap.Contains(l.MaHV.Trim())).ToList();
        if (ungVien.Count == 0) return 0;

        var soDaXoa = 0;
        await MoKhoaTamThucThiAsync(async () =>
        {
            foreach (var ll in ungVien)
            {
                var thanNhans = await Db.CT_LYLICH.Where(c => c.SoLyLich == ll.SoLyLich).ToListAsync();
                foreach (var tn in thanNhans)
                {
                    tn.TonGiaoTN = null;
                    tn.NoiO = null;
                    tn.LichSuChinhTri = null;
                }

                var phieuIds = await Db.PHIEUXACMINH.AsNoTracking()
                    .Where(p => p.SoLyLich == ll.SoLyLich)
                    .Select(p => p.SoPhieuXM)
                    .ToListAsync();
                if (phieuIds.Count > 0)
                {
                    var ctPhieus = await Db.CT_PHIEUXACMINH.Where(c => phieuIds.Contains(c.SoPhieuXM)).ToListAsync();
                    foreach (var cp in ctPhieus) cp.NoiDungXM = null;
                }

                ll.TonGiao = null;
                ll.NoiO = null;
                ll.LichSuBanThan = null;
                ChuanBiSua("LYLICH", ll, cacDongCon: thanNhans, choPhepMoKhoa: true);

                await Db.SaveChangesAsync();
                await NhatKy.GhiAsync(NguoiDungHeThong.Ma, "LYLICH", ll.SoLyLich, 'U', null, "{\"XoaTruongNhayCam24Thang\":true}");
                soDaXoa++;
            }
        });

        return soDaXoa;
    }
}

public class GioiHanLuuTruHostedService(IServiceScopeFactory scopeFactory, ILogger<GioiHanLuuTruHostedService> logger)
    : BackgroundService
{
    private DateTime? _ngayDaChay;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (DateTime.Now.Hour >= 1 && _ngayDaChay != DateTime.Today)
                {
                    using var scope = scopeFactory.CreateScope();
                    var svc = scope.ServiceProvider.GetRequiredService<GioiHanLuuTruService>();
                    var n = await svc.XoaTruongNhayCamQuaHanAsync();
                    _ngayDaChay = DateTime.Today;
                    if (n > 0) logger.LogInformation("Đã xóa trường nhạy cảm cho {SoHoSo} hồ sơ quá hạn 24 tháng.", n);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Lỗi chạy tác vụ giới hạn lưu trữ 24 tháng.");
            }
            await Task.Delay(TimeSpan.FromHours(6), stoppingToken);
        }
    }
}
