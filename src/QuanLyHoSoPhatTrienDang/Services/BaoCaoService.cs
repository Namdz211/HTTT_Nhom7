using System.Text;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

public record BaoCaoDonViDong(
    string DonVi,
    int ChiTieuNguon,
    int SoTrongNguon,
    int ChiTieuKetNap,
    int SoKetNap,
    int SoChinhThuc);

public record ThongKeTonKhau(
    int ChoThamTra,
    int ChoChiBoKetNap,
    int ChoDangUyCoSo,
    int ChoQuyetDinhKetNap);

/// <summary>
/// Mô đun 9 (Bước 10): Báo cáo kết quả công tác phát triển Đảng (3.7) &amp; xuất CSV giả danh HMAC.
/// </summary>
public class BaoCaoService(
    AppDbContext db,
    PhamViService phamVi,
    GiaDanhService giaDanh,
    TrangThaiHoSoService trangThaiHoSo)
{
    public async Task<List<BaoCaoDonViDong>> TongHopTheoDonViAsync(string namHoc)
    {
        var nh = namHoc.Trim();
        var donVis = await phamVi.DanhSachDonViAsync(db);

        var keHoach = (await db.KEHOACHPTD.AsNoTracking()
            .Where(k => k.NamHoc == nh)
            .ToListAsync())
            .GroupBy(k => k.DonVi.Trim())
            .ToDictionary(g => g.Key, g => new
            {
                Nguon = g.Sum(x => x.ChiTieuNguon ?? 0),
                KetNap = g.Sum(x => x.ChiTieuKetNap ?? 0)
            });

        var nguonTheoDv = await (from ct in db.CT_DSNGUON.AsNoTracking()
                                 join ds in db.DSNGUON.AsNoTracking() on ct.SoDS equals ds.SoDS
                                 where ds.NamHoc == nh && ds.TrangThaiDuyet == TrangThaiDuyet.DaDuyet
                                 group ct by ds.DonVi into g
                                 select new { DonVi = g.Key, So = g.Select(x => x.MaHV).Distinct().Count() })
            .ToDictionaryAsync(x => x.DonVi.Trim(), x => x.So);

        var ketNapTheoDv = await (from du in db.NQDANGUYKN.AsNoTracking()
                                  join cb in db.NQKETNAP.AsNoTracking() on du.SoNQ equals cb.SoNQ
                                  join hv in db.HOCVIEN.AsNoTracking() on cb.MaHV equals hv.MaHV
                                  where du.NgayQDKetNap != null
                                  group cb by hv.DonVi into g
                                  select new { DonVi = g.Key, So = g.Count() })
            .ToDictionaryAsync(x => x.DonVi.Trim(), x => x.So);

        var chinhThucTheoDv = await (from du in db.NQDANGUYCT.AsNoTracking()
                                     join ct in db.NQCHINHTHUC.AsNoTracking() on du.SoNQCT equals ct.SoNQCT
                                     join kn in db.NQKETNAP.AsNoTracking() on ct.SoNQ equals kn.SoNQ
                                     join hv in db.HOCVIEN.AsNoTracking() on kn.MaHV equals hv.MaHV
                                     where du.NgayQDChinhThuc != null
                                     group kn by hv.DonVi into g
                                     select new { DonVi = g.Key, So = g.Count() })
            .ToDictionaryAsync(x => x.DonVi.Trim(), x => x.So);

        return donVis.Select(dv =>
        {
            var key = dv.Trim();
            keHoach.TryGetValue(key, out var kh);
            nguonTheoDv.TryGetValue(key, out var soNguon);
            ketNapTheoDv.TryGetValue(key, out var soKn);
            chinhThucTheoDv.TryGetValue(key, out var soCt);
            return new BaoCaoDonViDong(dv, kh?.Nguon ?? 0, soNguon, kh?.KetNap ?? 0, soKn, soCt);
        }).ToList();
    }

    public async Task<ThongKeTonKhau> ThongKeHoSoTonAsync()
    {
        var hvQuery = phamVi.LocHocVien(db.HOCVIEN.AsNoTracking());
        var maHvs = hvQuery.Select(h => h.MaHV);

        // 1. Có lý lịch nhưng chưa có NgayThamTra
        var choThamTra = await db.LYLICH.AsNoTracking()
            .CountAsync(l => maHvs.Contains(l.MaHV) && l.NgayThamTra == null);

        // 2. Đã thẩm tra lý lịch + có tổng hợp ý kiến nhưng chưa có NQKETNAP
        var daNqKn = db.NQKETNAP.AsNoTracking().Select(n => n.MaHV);
        var coTh = db.TONGHOPYKIEN.AsNoTracking().Select(t => t.MaHV);
        var choChiBo = await db.LYLICH.AsNoTracking()
            .CountAsync(l => maHvs.Contains(l.MaHV) && l.NgayThamTra != null && coTh.Contains(l.MaHV) && !daNqKn.Contains(l.MaHV));

        // 3. Có NQKETNAP nhưng chưa có NQDANGUYKN
        var daDuKn = db.NQDANGUYKN.AsNoTracking().Select(d => d.SoNQ);
        var choDangUy = await db.NQKETNAP.AsNoTracking()
            .CountAsync(n => maHvs.Contains(n.MaHV) && !daDuKn.Contains(n.SoNQ));

        // 4. Có NQDANGUYKN nhưng chưa có NgayQDKetNap
        var choQuyetDinh = await (from du in db.NQDANGUYKN.AsNoTracking()
                                  join n in db.NQKETNAP.AsNoTracking() on du.SoNQ equals n.SoNQ
                                  where maHvs.Contains(n.MaHV) && du.NgayQDKetNap == null
                                  select du.SoNQDU).CountAsync();

        return new ThongKeTonKhau(choThamTra, choChiBo, choDangUy, choQuyetDinh);
    }

    /// <summary>
    /// Xuất CSV giả danh hóa: chỉ có BiDanh (HMAC), DonVi, TrangThaiHienTai, NamHoc. KHÔNG xuất MaHV hoặc HoTen.
    /// </summary>
    public async Task<byte[]> XuatCsvGiaDanhAsync(string namHoc)
    {
        var nh = namHoc.Trim();
        var hvTrongNguon = await (from ct in db.CT_DSNGUON.AsNoTracking()
                                  join ds in db.DSNGUON.AsNoTracking() on ct.SoDS equals ds.SoDS
                                  join hv in phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()) on ct.MaHV equals hv.MaHV
                                  where ds.NamHoc == nh
                                  select new { hv.MaHV, hv.DonVi })
            .Distinct()
            .OrderBy(x => x.DonVi).ThenBy(x => x.MaHV)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("BiDanh,DonVi,TrangThaiHienTai,NamHoc");
        foreach (var item in hvTrongNguon)
        {
            var tt = await trangThaiHoSo.ComputeTrangThaiHoSoAsync(item.MaHV);
            var biDanh = giaDanh.TaoBiDanh(item.MaHV);
            sb.AppendLine($"{biDanh},\"{item.DonVi.Replace("\"", "\"\"")}\",\"{tt.TrangThaiHienTai.Replace("\"", "\"\"")}\",{nh}");
        }

        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }
}
