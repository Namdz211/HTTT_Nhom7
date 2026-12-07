using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

public record ChiSoNguonDonVi(string DonVi, int TongHv, int DatTieuChi, int ChiTieuNguon, decimal TyLeDatChiTieu, int SoPhaiXacMinh, int TongLyLich, decimal TyLeXacMinh);
public record XuHuongGiamDiem(string MaHV, string HoTen, string DonVi, string KyTruoc, decimal DiemTruoc, string KySau, decimal DiemSau, decimal MucGiam);

public record KetQuaPhanTichIsr(
    string NamHoc,
    List<ChiSoNguonDonVi> TheoDonVi,
    List<XuHuongGiamDiem> GiamDiemManh);

/// <summary>
/// ISR Phần I (Phân tích tổng hợp) &amp; Phần R (Thu thập bổ sung từ cảnh báo, KHÔNG tự liên hệ bên ngoài).
/// </summary>
public class PhanTichIsrService(
    AppDbContext db,
    PhamViService phamVi,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung)
{
    public async Task<KetQuaPhanTichIsr> PhanTichNguonAsync(string namHoc)
    {
        var nh = namHoc.Trim();
        var donVis = await phamVi.DanhSachDonViAsync(db);

        var tc = await db.TIEUCHIXET.AsNoTracking()
            .Where(t => t.NamHoc == nh)
            .OrderByDescending(t => t.HieuLucTu)
            .FirstOrDefaultAsync();

        var hvList = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).ToListAsync();
        var hvByDv = hvList.GroupBy(h => h.DonVi.Trim()).ToDictionary(g => g.Key, g => g.ToList());

        var kqNamHoc = (await db.KETQUAHTRL.AsNoTracking()
            .Where(k => k.NamHoc == nh)
            .ToListAsync())
            .GroupBy(k => k.MaHV.Trim())
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.HocKy).First());

        var khByDv = (await db.KEHOACHPTD.AsNoTracking()
            .Where(k => k.NamHoc == nh)
            .ToListAsync())
            .GroupBy(k => k.DonVi.Trim())
            .ToDictionary(g => g.Key, g => g.Sum(x => x.ChiTieuNguon ?? 0));

        var llByHv = await db.LYLICH.AsNoTracking()
            .Select(l => new { l.SoLyLich, l.MaHV })
            .ToListAsync();
        var pxSet = (await db.PHIEUXACMINH.AsNoTracking().Select(p => p.SoLyLich).ToListAsync())
            .Select(x => x.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var theoDonVi = new List<ChiSoNguonDonVi>();
        foreach (var dv in donVis)
        {
            var key = dv.Trim();
            hvByDv.TryGetValue(key, out var hvs);
            hvs ??= [];
            var maSet = hvs.Select(h => h.MaHV.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);

            var datTc = 0;
            if (tc != null)
            {
                foreach (var ma in maSet)
                {
                    if (kqNamHoc.TryGetValue(ma, out var kq) && BieuThucTieuChi.DanhGia(tc.BieuThuc, kq))
                        datTc++;
                }
            }

            khByDv.TryGetValue(key, out var chiTieu);
            var tyLeChiTieu = chiTieu > 0 ? Math.Round(datTc * 100m / chiTieu, 1) : 0m;

            var llDv = llByHv.Where(l => maSet.Contains(l.MaHV.Trim())).ToList();
            var soXm = llDv.Count(l => pxSet.Contains(l.SoLyLich.Trim()));
            var tyLeXm = llDv.Count > 0 ? Math.Round(soXm * 100m / llDv.Count, 1) : 0m;

            theoDonVi.Add(new ChiSoNguonDonVi(dv, hvs.Count, datTc, chiTieu, tyLeChiTieu, soXm, llDv.Count, tyLeXm));
        }

        // Xu hướng giảm điểm TB > 0.5 giữa 2 học kỳ gần nhất
        var maHvsPhamVi = hvList.Select(h => h.MaHV).ToList();
        var tatCaKq = await db.KETQUAHTRL.AsNoTracking()
            .Where(k => maHvsPhamVi.Contains(k.MaHV) && k.DiemTB != null)
            .OrderByDescending(k => k.NamHoc).ThenByDescending(k => k.HocKy)
            .ToListAsync();

        var hvDict = hvList.ToDictionary(h => h.MaHV.Trim(), h => h);
        var giamDiem = new List<XuHuongGiamDiem>();
        foreach (var g in tatCaKq.GroupBy(k => k.MaHV.Trim()))
        {
            var haiKy = g.Take(2).ToList();
            if (haiKy.Count < 2) continue;
            var sau = haiKy[0];
            var truoc = haiKy[1];
            var mucGiam = truoc.DiemTB!.Value - sau.DiemTB!.Value;
            if (mucGiam > 0.5m && hvDict.TryGetValue(g.Key, out var hv))
            {
                giamDiem.Add(new XuHuongGiamDiem(
                    g.Key, hv.HoTen, hv.DonVi,
                    $"{truoc.NamHoc} HK{truoc.HocKy}", truoc.DiemTB.Value,
                    $"{sau.NamHoc} HK{sau.HocKy}", sau.DiemTB.Value,
                    mucGiam));
            }
        }

        return new KetQuaPhanTichIsr(nh, theoDonVi, giamDiem.OrderByDescending(x => x.MucGiam).Take(50).ToList());
    }

    // ---------- PHẦN R: YÊU CẦU THU THẬP BỔ SUNG ----------
    public async Task<List<(YEUCAUDIEUCHINH Yc, HOCVIEN Hv)>> DanhSachThuThapAsync()
    {
        var hvQuery = phamVi.LocHocVien(db.HOCVIEN.AsNoTracking());
        return (await (from y in db.YEUCAUDIEUCHINH.AsNoTracking()
                       join h in hvQuery on y.MaHV equals h.MaHV
                       where y.NguonYeuCau == "CanhBao" || y.NguonYeuCau == "CanBo"
                       orderby y.NgayTao descending
                       select new { y, h }).ToListAsync())
            .Select(x => (x.y, x.h)).ToList();
    }

    public async Task<YEUCAUDIEUCHINH> TaoYeuCauThuThapAsync(long? maCB, string maHV, string noiDung, DateTime hanTraLoi)
    {
        var hv = await phamVi.KiemTraHocVienAsync(db, maHV);
        var nguon = maCB.HasValue ? "CanhBao" : "CanBo";
        var yc = new YEUCAUDIEUCHINH
        {
            MaHV = hv.MaHV,
            BangDuLieu = "HOSOCHUNG",
            TruongDuLieu = "BoSung",
            NoiDungDeNghi = noiDung.Trim(),
            TrangThai = 0,
            NguoiTao = nguoiDung.MaND,
            NgayTao = DateTime.Now,
            NguonYeuCau = nguon,
            HanTraLoi = hanTraLoi,
            MaCB = maCB
        };

        db.YEUCAUDIEUCHINH.Add(yc);
        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(nguoiDung.MaND, "YEUCAUDIEUCHINH", yc.MaYC.ToString(), 'I', null,
            GiaoDichServiceBase.TomTatAnToan("YEUCAUDIEUCHINH", yc));
        return yc;
    }

    public async Task GhiKetQuaThuThapAsync(long maYC, string ketQua)
    {
        var yc = await db.YEUCAUDIEUCHINH.FirstOrDefaultAsync(y => y.MaYC == maYC)
            ?? throw new LoiNghiepVu($"Không tìm thấy yêu cầu #{maYC}.");
        await phamVi.KiemTraHocVienAsync(db, yc.MaHV);

        if (yc.NguoiTao?.Trim() == nguoiDung.MaND.Trim())
            throw new LoiNghiepVu("Người xác nhận kết quả không được trùng người lập yêu cầu.");

        yc.KetQuaThuThap = ketQua.Trim();
        yc.TrangThai = 1;
        yc.MaNDXuLy = nguoiDung.MaND;
        yc.NgayXuLy = DateTime.Now;
        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(nguoiDung.MaND, "YEUCAUDIEUCHINH", maYC.ToString(), 'U', null, "{\"ThuThapXong\":true}");
    }
}
