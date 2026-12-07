using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Chức năng 1.2 (Lập danh sách nguồn) & 1.3 (Chi ủy xét thông qua danh sách nguồn).
/// Hệ thống chỉ ĐỀ XUẤT thứ tự theo điểm; người dùng quyết định danh sách cuối cùng.
/// </summary>
public class DeXuatNguonService(
    AppDbContext db,
    MaKiemTraService maKiemTra,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung,
    PhamViService phamVi,
    ThamSoService thamSo)
    : GiaoDichServiceBase(db, maKiemTra, nhatKy, nguoiDung)
{
    public async Task<List<UngVienNguonDong>> DeXuatUngVienAsync(string namHoc, string donVi, string maTC)
    {
        phamVi.KiemTraDonVi(donVi);
        var tc = await Db.TIEUCHIXET.AsNoTracking().FirstOrDefaultAsync(t => t.MaTC == maTC.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy tiêu chí {maTC}.");

        BieuThucTieuChi.KiemTraCuPhap(tc.BieuThuc);
        var homNay = thamSo.HomNay();

        var hvTrongDonVi = await phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking())
            .Where(h => h.DonVi == donVi.Trim())
            .ToListAsync();
        var maHvs = hvTrongDonVi.Select(h => h.MaHV).ToList();

        // Loại người đã là đảng viên
        var daLaDangVien = (await Db.DANGVIEN.AsNoTracking()
            .Where(d => d.MaHV != null)
            .Select(d => d.MaHV!)
            .ToListAsync())
            .Select(m => m.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Loại học viên còn thời hạn kỷ luật (bất kỳ bản ghi nào có NgayHetKyLuat > hôm nay)
        var dangKyLuat = (await Db.KETQUAHTRL.AsNoTracking()
            .Where(k => maHvs.Contains(k.MaHV) && k.NgayHetKyLuat != null && k.NgayHetKyLuat > homNay)
            .Select(k => k.MaHV)
            .ToListAsync())
            .Select(m => m.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Lấy kết quả học kỳ mới nhất trong năm học cần xét
        var kqNamHoc = (await Db.KETQUAHTRL.AsNoTracking()
            .Where(k => maHvs.Contains(k.MaHV) && k.NamHoc == namHoc.Trim())
            .ToListAsync())
            .GroupBy(k => k.MaHV.Trim())
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.HocKy).First());

        var deXuat = new List<UngVienNguonDong>();
        foreach (var hv in hvTrongDonVi)
        {
            var ma = hv.MaHV.Trim();
            if (daLaDangVien.Contains(ma) || dangKyLuat.Contains(ma)) continue;
            if (!kqNamHoc.TryGetValue(ma, out var kq)) continue;
            if (!BieuThucTieuChi.DanhGia(tc.BieuThuc, kq)) continue;

            deXuat.Add(new UngVienNguonDong
            {
                Chon = true,
                MaHV = ma,
                HoTen = hv.HoTen,
                Lop = hv.Lop,
                DiemTB = kq.DiemTB,
                DiemNLCH = kq.DiemNLCH,
                XepLoaiRL = kq.XepLoaiRL,
                DanhGia = $"Đạt tiêu chí {tc.MaTC} (TB: {kq.DiemTB}, NLCH: {kq.DiemNLCH}, RL: {kq.XepLoaiRL})",
                DeXuat = "Đề xuất bồi dưỡng nhận thức về Đảng"
            });
        }

        return deXuat
            .OrderByDescending(x => x.DiemTB ?? 0)
            .ThenByDescending(x => x.DiemNLCH ?? 0)
            .ThenBy(x => x.MaHV)
            .ToList();
    }

    public async Task<List<DSNGUON>> DanhSachTheoPhamViAsync(string? namHoc, string? donVi)
    {
        var q = Db.DSNGUON.AsNoTracking().AsQueryable();
        if (!phamVi.LaToanHocVien)
        {
            var dvNguoiDung = phamVi.LaToanHocVien ? null : NguoiDung.PhamViDonVi;
            q = q.Where(d => d.DonVi == dvNguoiDung);
        }
        if (!string.IsNullOrWhiteSpace(namHoc)) q = q.Where(d => d.NamHoc == namHoc.Trim());
        if (!string.IsNullOrWhiteSpace(donVi)) q = q.Where(d => d.DonVi == donVi.Trim());
        return await q.OrderByDescending(d => d.NgayLap).ThenByDescending(d => d.SoDS).ToListAsync();
    }

    public async Task<(DSNGUON Ds, List<(CT_DSNGUON Ct, HOCVIEN Hv)> ChiTiet)> LayChiTietAsync(string soDS)
    {
        var ds = await Db.DSNGUON.AsNoTracking().FirstOrDefaultAsync(d => d.SoDS == soDS.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy danh sách nguồn {soDS}.");
        phamVi.KiemTraDonVi(ds.DonVi);

        var rows = await (from ct in Db.CT_DSNGUON.AsNoTracking()
                          join hv in Db.HOCVIEN.AsNoTracking() on ct.MaHV equals hv.MaHV
                          where ct.SoDS == ds.SoDS
                          orderby hv.MaHV
                          select new { ct, hv }).ToListAsync();

        return (ds, rows.Select(r => (r.ct, r.hv)).ToList());
    }

    public async Task LapDanhSachAsync(DSNGUON ds, List<CT_DSNGUON> chiTiet)
    {
        ds.SoDS = ds.SoDS.Trim();
        ds.NamHoc = ds.NamHoc.Trim();
        ds.DonVi = ds.DonVi.Trim();
        phamVi.KiemTraDonVi(ds.DonVi);

        if (chiTiet.Count == 0)
            throw new LoiNghiepVu("Phải chọn ít nhất một học viên vào danh sách nguồn.");
        if (await Db.DSNGUON.AnyAsync(d => d.SoDS == ds.SoDS))
            throw new LoiNghiepVu($"Số danh sách {ds.SoDS} đã tồn tại.");

        foreach (var ct in chiTiet)
        {
            ct.SoDS = ds.SoDS;
            ct.MaHV = ct.MaHV.Trim();
            await phamVi.KiemTraHocVienAsync(Db, ct.MaHV);
        }

        ds.TrangThaiDuyet = TrangThaiDuyet.DaNhap;
        ChuanBiThem("DSNGUON", ds, chiTiet);

        var tuMoGd = Db.Database.CurrentTransaction == null;
        var gd = tuMoGd ? await Db.Database.BeginTransactionAsync() : null;
        try
        {
            Db.DSNGUON.Add(ds);
            await Db.SaveChangesAsync();
            Db.CT_DSNGUON.AddRange(chiTiet);
            await Db.SaveChangesAsync();
            await NhatKy.GhiAsync(NguoiDung.MaND, "DSNGUON", ds.SoDS, 'I', null,
                TomTatAnToan("DSNGUON", ds));
            if (gd != null) await gd.CommitAsync();
        }
        finally
        {
            if (gd != null) await gd.DisposeAsync();
        }
    }

    public async Task CapNhatYKienChiTietAsync(string soDS, int soPhienBan, List<CT_DSNGUON> chiTietMoi)
    {
        var ds = await Db.DSNGUON.FirstOrDefaultAsync(d => d.SoDS == soDS.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy danh sách nguồn {soDS}.");
        phamVi.KiemTraDonVi(ds.DonVi);
        KiemTraCoTheSua(ds, soPhienBan);

        var cu = TomTatAnToan("DSNGUON", ds);
        var ctHienCo = await Db.CT_DSNGUON.Where(c => c.SoDS == ds.SoDS).ToListAsync();
        foreach (var c in ctHienCo)
        {
            var moi = chiTietMoi.FirstOrDefault(x => x.MaHV.Trim() == c.MaHV.Trim());
            if (moi != null)
            {
                c.DanhGia = moi.DanhGia?.Trim();
                c.DeXuat = moi.DeXuat?.Trim();
            }
        }

        ChuanBiSua("DSNGUON", ds, soPhienBan, ctHienCo);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "DSNGUON", ds.SoDS, 'U', cu, TomTatAnToan("DSNGUON", ds));
    }

    /// <summary>1.3 Chi ủy xét thông qua danh sách nguồn -> TrangThaiDuyet = 3 (khóa danh sách).</summary>
    public async Task XetThongQuaAsync(string soDS, string yKienChiBo, DateTime ngayThongQua, int soPhienBan)
    {
        var ds = await Db.DSNGUON.FirstOrDefaultAsync(d => d.SoDS == soDS.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy danh sách nguồn {soDS}.");
        phamVi.KiemTraDonVi(ds.DonVi);
        KiemTraCoTheSua(ds, soPhienBan);

        var cu = TomTatAnToan("DSNGUON", ds);
        var ct = await Db.CT_DSNGUON.AsNoTracking().Where(c => c.SoDS == ds.SoDS).ToListAsync();

        ds.YKienChiBo = yKienChiBo.Trim();
        ds.NgayThongQua = ngayThongQua;
        ChuanBiDuyet("DSNGUON", ds, soPhienBan, ct);

        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "DSNGUON", ds.SoDS, 'U', cu, TomTatAnToan("DSNGUON", ds));
    }

    public async Task XoaDanhSachAsync(string soDS)
    {
        var ds = await Db.DSNGUON.FirstOrDefaultAsync(d => d.SoDS == soDS.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy danh sách nguồn {soDS}.");
        phamVi.KiemTraDonVi(ds.DonVi);
        KiemTraXoa(ds);

        var cu = TomTatAnToan("DSNGUON", ds);
        var ct = await Db.CT_DSNGUON.Where(c => c.SoDS == ds.SoDS).ToListAsync();
        Db.CT_DSNGUON.RemoveRange(ct);
        Db.DSNGUON.Remove(ds);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "DSNGUON", ds.SoDS, 'D', cu, null);
    }
}
