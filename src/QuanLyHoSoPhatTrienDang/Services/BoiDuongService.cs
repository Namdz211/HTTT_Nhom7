using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

public record GiayCnbdDong(GIAYCNBD Giay, string HoTen, string Lop, string DonVi);

/// <summary>
/// Chức năng 1.4: Ghi nhận kết quả bồi dưỡng nhận thức về Đảng (GIAYCNBD).
/// Chỉ nhận học viên có trong CT_DSNGUON của một DSNGUON đã duyệt (TrangThaiDuyet = 3).
/// </summary>
public class BoiDuongService(
    AppDbContext db,
    MaKiemTraService maKiemTra,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung,
    PhamViService phamVi)
    : GiaoDichServiceBase(db, maKiemTra, nhatKy, nguoiDung)
{
    public async Task<List<GiayCnbdDong>> DanhSachAsync(string? tuKhoa, string? donVi)
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        if (!string.IsNullOrWhiteSpace(donVi))
            hvQuery = hvQuery.Where(h => h.DonVi == donVi.Trim());

        var q = from g in Db.GIAYCNBD.AsNoTracking()
                join h in hvQuery on g.MaHV equals h.MaHV
                select new { g, h };

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var tk = tuKhoa.Trim();
            q = q.Where(x => x.g.SoGiayCN.Contains(tk) || x.g.MaHV.Contains(tk) || x.h.HoTen.Contains(tk));
        }

        var rows = await q.OrderByDescending(x => x.g.NgayCap).ToListAsync();
        return rows.Select(x => new GiayCnbdDong(x.g, x.h.HoTen, x.h.Lop, x.h.DonVi)).ToList();
    }

    public async Task<List<HOCVIEN>> HocVienChuaCoGiayTrongNguonDaDuyetAsync()
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        var daCoGiay = Db.GIAYCNBD.AsNoTracking().Select(g => g.MaHV);

        var trongNguon = from ct in Db.CT_DSNGUON.AsNoTracking()
                         join ds in Db.DSNGUON.AsNoTracking() on ct.SoDS equals ds.SoDS
                         where ds.TrangThaiDuyet == TrangThaiDuyet.DaDuyet
                         select ct.MaHV;

        return await hvQuery
            .Where(h => trongNguon.Contains(h.MaHV) && !daCoGiay.Contains(h.MaHV))
            .OrderBy(h => h.DonVi).ThenBy(h => h.MaHV)
            .ToListAsync();
    }

    public async Task<GIAYCNBD> LayTheoSoAsync(string soGiayCN)
    {
        var g = await Db.GIAYCNBD.AsNoTracking().FirstOrDefaultAsync(x => x.SoGiayCN == soGiayCN.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy giấy chứng nhận {soGiayCN}.");
        await phamVi.KiemTraHocVienAsync(Db, g.MaHV);
        return g;
    }

    public async Task ThemAsync(GIAYCNBD giay)
    {
        giay.SoGiayCN = giay.SoGiayCN.Trim();
        giay.MaHV = giay.MaHV.Trim();
        await phamVi.KiemTraHocVienAsync(Db, giay.MaHV);

        if (await Db.GIAYCNBD.AnyAsync(x => x.SoGiayCN == giay.SoGiayCN))
            throw new LoiNghiepVu($"Số giấy chứng nhận {giay.SoGiayCN} đã tồn tại.");

        var trongNguonDaDuyet = await (from ct in Db.CT_DSNGUON.AsNoTracking()
                                       join ds in Db.DSNGUON.AsNoTracking() on ct.SoDS equals ds.SoDS
                                       where ct.MaHV == giay.MaHV && ds.TrangThaiDuyet == TrangThaiDuyet.DaDuyet
                                       select ct.SoDS).AnyAsync();
        if (!trongNguonDaDuyet)
            throw new LoiNghiepVu($"Học viên {giay.MaHV} chưa nằm trong danh sách nguồn đã được chi bộ thông qua.");

        if (giay.TuNgay.HasValue && giay.DenNgay.HasValue && giay.DenNgay.Value < giay.TuNgay.Value)
            throw new LoiNghiepVu("Ngày kết thúc lớp bồi dưỡng không được trước ngày bắt đầu.");

        giay.TrangThaiDuyet = TrangThaiDuyet.DaNhap;
        ChuanBiThem("GIAYCNBD", giay);

        Db.GIAYCNBD.Add(giay);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "GIAYCNBD", giay.SoGiayCN, 'I', null, TomTatAnToan("GIAYCNBD", giay));
    }

    public async Task SuaAsync(GIAYCNBD moi)
    {
        var g = await Db.GIAYCNBD.FirstOrDefaultAsync(x => x.SoGiayCN == moi.SoGiayCN.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy giấy chứng nhận {moi.SoGiayCN}.");
        await phamVi.KiemTraHocVienAsync(Db, g.MaHV);
        KiemTraCoTheSua(g, moi.SoPhienBan);

        if (moi.TuNgay.HasValue && moi.DenNgay.HasValue && moi.DenNgay.Value < moi.TuNgay.Value)
            throw new LoiNghiepVu("Ngày kết thúc không được trước ngày bắt đầu.");

        var cu = TomTatAnToan("GIAYCNBD", g);
        g.NgayCap = moi.NgayCap;
        g.TuNgay = moi.TuNgay;
        g.DenNgay = moi.DenNgay;
        g.XepLoai = moi.XepLoai?.Trim();
        g.CoQuanCap = moi.CoQuanCap?.Trim();

        ChuanBiSua("GIAYCNBD", g, moi.SoPhienBan);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "GIAYCNBD", g.SoGiayCN, 'U', cu, TomTatAnToan("GIAYCNBD", g));
    }

    public async Task DuyetKhoaAsync(string soGiayCN, int soPhienBan)
    {
        var g = await Db.GIAYCNBD.FirstOrDefaultAsync(x => x.SoGiayCN == soGiayCN.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy giấy chứng nhận {soGiayCN}.");
        await phamVi.KiemTraHocVienAsync(Db, g.MaHV);
        var cu = TomTatAnToan("GIAYCNBD", g);
        ChuanBiDuyet("GIAYCNBD", g, soPhienBan);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "GIAYCNBD", g.SoGiayCN, 'U', cu, TomTatAnToan("GIAYCNBD", g));
    }
}
