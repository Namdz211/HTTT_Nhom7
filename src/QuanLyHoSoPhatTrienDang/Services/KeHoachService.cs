using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

public record LechKeHoachDong(
    string MaKH,
    string NamHoc,
    string DonVi,
    string MaHV,
    string HoTen,
    DateTime? MocXetKetNap,
    DateTime? NgayXetThucTe,
    string TrangThai,
    int DoLechNgay,
    byte MucCanhBao);

public record SoSanhDonViDong(
    string DonVi,
    int ChiTieuKetNap,
    int DaKetNap,
    decimal TyLeHoanThanh,
    bool CanhBaoCham);

public class KeHoachService(
    AppDbContext db,
    PhamViService phamVi,
    ThamSoService thamSo,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung)
{
    public async Task<List<KEHOACHPTD>> DanhSachKeHoachAsync(string? namHoc)
    {
        var q = db.KEHOACHPTD.AsNoTracking().AsQueryable();
        if (!phamVi.LaToanHocVien)
            q = q.Where(k => k.DonVi == nguoiDung.PhamViDonVi);
        if (!string.IsNullOrWhiteSpace(namHoc))
            q = q.Where(k => k.NamHoc == namHoc.Trim());
        return await q.OrderByDescending(k => k.NamHoc).ThenBy(k => k.DonVi).ToListAsync();
    }

    public async Task<(KEHOACHPTD Kh, List<(CT_KEHOACHPTD Ct, HOCVIEN Hv)> ChiTiet)> LayChiTietAsync(string maKH)
    {
        var kh = await db.KEHOACHPTD.AsNoTracking().FirstOrDefaultAsync(k => k.MaKH == maKH.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy kế hoạch {maKH}.");
        phamVi.KiemTraDonVi(kh.DonVi);

        var rows = await (from ct in db.CT_KEHOACHPTD.AsNoTracking()
                          join hv in db.HOCVIEN.AsNoTracking() on ct.MaHV equals hv.MaHV
                          where ct.MaKH == kh.MaKH
                          orderby ct.MocXetKetNap, ct.MaHV
                          select new { ct, hv }).ToListAsync();
        return (kh, rows.Select(r => (r.ct, r.hv)).ToList());
    }

    public async Task LapKeHoachAsync(KEHOACHPTD kh, List<CT_KEHOACHPTD> chiTiet)
    {
        kh.MaKH = kh.MaKH.Trim();
        kh.NamHoc = kh.NamHoc.Trim();
        kh.DonVi = kh.DonVi.Trim();
        phamVi.KiemTraDonVi(kh.DonVi);

        if (await db.KEHOACHPTD.AnyAsync(k => k.MaKH == kh.MaKH))
            throw new LoiNghiepVu($"Mã kế hoạch {kh.MaKH} đã tồn tại.");
        if (chiTiet.Count == 0)
            throw new LoiNghiepVu("Kế hoạch phải có ít nhất 1 học viên.");

        foreach (var ct in chiTiet)
        {
            ct.MaKH = kh.MaKH;
            ct.MaHV = ct.MaHV.Trim();
            await phamVi.KiemTraHocVienAsync(db, ct.MaHV);
        }

        kh.TrangThaiDuyet = TrangThaiDuyet.DaNhap;
        var tuMoGd = db.Database.CurrentTransaction == null;
        var gd = tuMoGd ? await db.Database.BeginTransactionAsync() : null;
        try
        {
            db.KEHOACHPTD.Add(kh);
            await db.SaveChangesAsync();
            db.CT_KEHOACHPTD.AddRange(chiTiet);
            await db.SaveChangesAsync();
            await nhatKy.GhiAsync(nguoiDung.MaND, "KEHOACHPTD", kh.MaKH, 'I', null,
                GiaoDichServiceBase.TomTatAnToan("KEHOACHPTD", kh));
            if (gd != null) await gd.CommitAsync();
        }
        finally
        {
            if (gd != null) await gd.DisposeAsync();
        }
    }

    public async Task DuyetKeHoachAsync(string maKH)
    {
        var kh = await db.KEHOACHPTD.FirstOrDefaultAsync(k => k.MaKH == maKH.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy kế hoạch {maKH}.");
        phamVi.KiemTraDonVi(kh.DonVi);
        if (kh.TrangThaiDuyet == TrangThaiDuyet.DaDuyet)
            throw new BanGhiDaKhoa("Kế hoạch đã được duyệt và khóa trước đó.");

        kh.TrangThaiDuyet = TrangThaiDuyet.DaDuyet;
        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(nguoiDung.MaND, "KEHOACHPTD", kh.MaKH, 'U', null, "{\"TrangThaiDuyet\":3}");
    }

    /// <summary>
    /// Tính độ lệch kế hoạch – thực tế theo công thức mục 7.3 &amp; MAU_THUAN G5.
    /// Đã làm: thực tế - mốc; Chưa làm: max(0, hôm nay - mốc).
    /// Mức: &lt;=0 -> 0; 1..15 -> 1; 16..30 -> 2; &gt;30 -> 3.
    /// </summary>
    public async Task<List<LechKeHoachDong>> TheoDoiLechKeHoachAsync(
        string? maKH = null, string? namHoc = null, string? donVi = null, DateTime? ngayTinhOverride = null)
    {
        var ngayTinh = (ngayTinhOverride ?? thamSo.HomNay()).Date;

        var q = from ct in db.CT_KEHOACHPTD.AsNoTracking()
                join kh in db.KEHOACHPTD.AsNoTracking() on ct.MaKH equals kh.MaKH
                join hv in phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()) on ct.MaHV equals hv.MaHV
                select new { ct, kh, hv };

        if (!string.IsNullOrWhiteSpace(maKH)) q = q.Where(x => x.kh.MaKH == maKH.Trim());
        if (!string.IsNullOrWhiteSpace(namHoc)) q = q.Where(x => x.kh.NamHoc == namHoc.Trim());
        if (!string.IsNullOrWhiteSpace(donVi)) q = q.Where(x => x.kh.DonVi == donVi.Trim());

        var rows = await q.OrderBy(x => x.ct.MocXetKetNap).ThenBy(x => x.ct.MaHV).ToListAsync();
        var maHvs = rows.Select(r => r.ct.MaHV).Distinct().ToList();

        var nqDict = (await db.NQKETNAP.AsNoTracking()
            .Where(n => maHvs.Contains(n.MaHV))
            .ToListAsync())
            .GroupBy(n => n.MaHV.Trim())
            .ToDictionary(g => g.Key, g => g.Max(x => x.NgayHop));

        return rows.Select(r =>
        {
            var ma = r.ct.MaHV.Trim();
            DateTime? thucTe = nqDict.TryGetValue(ma, out var d) ? d : null;
            var moc = r.ct.MocXetKetNap;
            var doLech = 0;
            if (moc.HasValue)
            {
                doLech = thucTe.HasValue
                    ? (thucTe.Value.Date - moc.Value.Date).Days
                    : Math.Max(0, (ngayTinh - moc.Value.Date).Days);
            }

            return new LechKeHoachDong(
                r.kh.MaKH,
                r.kh.NamHoc,
                r.kh.DonVi,
                ma,
                r.hv.HoTen,
                moc,
                thucTe,
                thucTe.HasValue ? "Đã xét" : "Chưa xét",
                doLech,
                TinhMucLech(doLech));
        }).ToList();
    }

    public async Task<List<SoSanhDonViDong>> SoSanhTheoDonViAsync(string namHoc)
    {
        var q = db.KEHOACHPTD.AsNoTracking().Where(k => k.NamHoc == namHoc.Trim());
        if (!phamVi.LaToanHocVien)
            q = q.Where(k => k.DonVi == nguoiDung.PhamViDonVi);

        var keHoachs = await q.OrderBy(k => k.DonVi).ToListAsync();
        var ketNap = await (from du in db.NQDANGUYKN.AsNoTracking()
                            join cb in db.NQKETNAP.AsNoTracking() on du.SoNQ equals cb.SoNQ
                            join hv in db.HOCVIEN.AsNoTracking() on cb.MaHV equals hv.MaHV
                            where du.NgayQDKetNap != null
                            group cb by hv.DonVi into g
                            select new { DonVi = g.Key, So = g.Count() })
            .ToDictionaryAsync(x => x.DonVi.Trim(), x => x.So);

        return keHoachs.Select(kh =>
        {
            ketNap.TryGetValue(kh.DonVi.Trim(), out var daKn);
            var chiTieu = kh.ChiTieuKetNap ?? 0;
            var tyLe = chiTieu > 0 ? Math.Round(daKn * 100m / chiTieu, 1) : 0m;
            return new SoSanhDonViDong(kh.DonVi, chiTieu, daKn, tyLe, chiTieu > 0 && tyLe < 50m);
        }).ToList();
    }

    public static byte TinhMucLech(int doLechNgay)
    {
        if (doLechNgay <= 0) return 0;
        if (doLechNgay <= 15) return 1;
        if (doLechNgay <= 30) return 2;
        return 3;
    }
}
