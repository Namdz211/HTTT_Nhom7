using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Mô đun 6 (Bước 7): Thẩm tra lý lịch và tổng hợp ý kiến (2.1 Phiếu xác minh,
/// 2.2 Kết luận thẩm tra có che dữ liệu R*, 2.3 Tổng hợp ý kiến).
/// </summary>
public class ThamTraService(
    AppDbContext db,
    MaKiemTraService maKiemTra,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung,
    PhamViService phamVi,
    MaHoa maHoa)
    : GiaoDichServiceBase(db, maKiemTra, nhatKy, nguoiDung)
{
    // ---------- 2.1 PHIẾU THẨM TRA XÁC MINH BỔ SUNG ----------
    public async Task<List<(PHIEUXACMINH Phieu, string MaHV, string HoTenHV)>> DanhSachPhieuXmAsync()
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        return (await (from p in Db.PHIEUXACMINH.AsNoTracking()
                       join l in Db.LYLICH.AsNoTracking() on p.SoLyLich equals l.SoLyLich
                       join h in hvQuery on l.MaHV equals h.MaHV
                       orderby p.NgayXacMinh descending
                       select new { p, h.MaHV, h.HoTen }).ToListAsync())
            .Select(x => (x.p, x.MaHV, x.HoTen)).ToList();
    }

    public async Task ThemPhieuXacMinhAsync(PhieuXacMinhNhapViewModel vm)
    {
        var soPhieu = vm.SoPhieuXM.Trim();
        var soLl = vm.SoLyLich.Trim();
        var ll = await Db.LYLICH.AsNoTracking().FirstOrDefaultAsync(l => l.SoLyLich == soLl)
            ?? throw new LoiNghiepVu($"Không tìm thấy lý lịch {soLl}.");
        await phamVi.KiemTraHocVienAsync(Db, ll.MaHV);

        if (await Db.PHIEUXACMINH.AnyAsync(p => p.SoPhieuXM == soPhieu))
            throw new LoiNghiepVu($"Số phiếu xác minh {soPhieu} đã tồn tại.");

        var dongHopLe = vm.ChiTiet
            .Where(c => !string.IsNullOrWhiteSpace(c.HoTenTN))
            .ToList();
        var cacDongCon = new List<CT_PHIEUXACMINH>();
        byte stt = 1;
        foreach (var c in dongHopLe)
        {
            var noiDungMa = string.IsNullOrWhiteSpace(c.NoiDungXM)
                ? null
                : maHoa.MaHoaChuoi(c.NoiDungXM.Trim(), MaHoa.Aad("CT_PHIEUXACMINH", $"{soPhieu}#{stt}", "NoiDungXM"));
            cacDongCon.Add(new CT_PHIEUXACMINH
            {
                SoPhieuXM = soPhieu,
                STT = stt,
                HoTenTN = c.HoTenTN.Trim(),
                QuanHe = c.QuanHe?.Trim(),
                NoiDungXM = noiDungMa,
                KetQuaXM = c.KetQuaXM?.Trim()
            });
            stt++;
        }

        var phieu = new PHIEUXACMINH
        {
            SoPhieuXM = soPhieu,
            SoLyLich = soLl,
            NgayXacMinh = vm.NgayXacMinh,
            DiaDiem = vm.DiaDiem?.Trim(),
            NguoiXacMinh = vm.NguoiXacMinh.Trim(),
            NguoiCungCap = vm.NguoiCungCap?.Trim(),
            ChucVuNguoiCC = vm.ChucVuNguoiCC?.Trim(),
            YKienXacNhan = vm.YKienXacNhan?.Trim(),
            TrangThaiDuyet = TrangThaiDuyet.DaNhap
        };
        ChuanBiThem("PHIEUXACMINH", phieu, cacDongCon);

        var tuMoGd = Db.Database.CurrentTransaction == null;
        var gd = tuMoGd ? await Db.Database.BeginTransactionAsync() : null;
        try
        {
            Db.PHIEUXACMINH.Add(phieu);
            await Db.SaveChangesAsync();
            if (cacDongCon.Count > 0)
            {
                Db.CT_PHIEUXACMINH.AddRange(cacDongCon);
                await Db.SaveChangesAsync();
            }
            await NhatKy.GhiAsync(NguoiDung.MaND, "PHIEUXACMINH", soPhieu, 'I', null, TomTatAnToan("PHIEUXACMINH", phieu));
            if (gd != null) await gd.CommitAsync();
        }
        finally
        {
            if (gd != null) await gd.DisposeAsync();
        }
    }

    public async Task<PhieuXacMinhNhapViewModel> LayPhieuXacMinhGiaiMaAsync(string soPhieuXM)
    {
        var so = soPhieuXM.Trim();
        var p = await Db.PHIEUXACMINH.AsNoTracking().FirstOrDefaultAsync(x => x.SoPhieuXM == so)
            ?? throw new LoiNghiepVu($"Không tìm thấy phiếu xác minh {soPhieuXM}.");
        var ll = await Db.LYLICH.AsNoTracking().FirstAsync(l => l.SoLyLich == p.SoLyLich);
        var hv = await phamVi.KiemTraHocVienAsync(Db, ll.MaHV);

        var con = await Db.CT_PHIEUXACMINH.AsNoTracking()
            .Where(c => c.SoPhieuXM == so)
            .OrderBy(c => c.STT)
            .ToListAsync();

        var chiTiet = con.Select(c => new CT_PHIEUXACMINH
        {
            SoPhieuXM = c.SoPhieuXM,
            STT = c.STT,
            HoTenTN = c.HoTenTN,
            QuanHe = c.QuanHe,
            NoiDungXM = MaHoa.LaBanMa(c.NoiDungXM)
                ? maHoa.GiaiMaChuoi(c.NoiDungXM, MaHoa.Aad("CT_PHIEUXACMINH", $"{so}#{c.STT}", "NoiDungXM"))
                : c.NoiDungXM,
            KetQuaXM = c.KetQuaXM
        }).ToList();

        return new PhieuXacMinhNhapViewModel
        {
            SoPhieuXM = p.SoPhieuXM,
            SoLyLich = p.SoLyLich,
            NgayXacMinh = p.NgayXacMinh,
            DiaDiem = p.DiaDiem,
            NguoiXacMinh = p.NguoiXacMinh,
            NguoiCungCap = p.NguoiCungCap,
            ChucVuNguoiCC = p.ChucVuNguoiCC,
            YKienXacNhan = p.YKienXacNhan,
            SoPhienBan = p.SoPhienBan,
            TrangThaiDuyet = p.TrangThaiDuyet,
            MaHV = hv.MaHV,
            HoTenHV = hv.HoTen,
            ChiTiet = chiTiet
        };
    }

    public async Task DuyetPhieuXacMinhAsync(string soPhieuXM, int soPhienBan)
    {
        var so = soPhieuXM.Trim();
        var p = await Db.PHIEUXACMINH.FirstOrDefaultAsync(x => x.SoPhieuXM == so)
            ?? throw new LoiNghiepVu($"Không tìm thấy phiếu xác minh {soPhieuXM}.");
        var ll = await Db.LYLICH.AsNoTracking().FirstAsync(l => l.SoLyLich == p.SoLyLich);
        await phamVi.KiemTraHocVienAsync(Db, ll.MaHV);
        KiemTraCoTheSua(p, soPhienBan);

        var con = await Db.CT_PHIEUXACMINH.AsNoTracking().Where(c => c.SoPhieuXM == so).ToListAsync();
        var cu = TomTatAnToan("PHIEUXACMINH", p);
        ChuanBiDuyet("PHIEUXACMINH", p, soPhienBan, con);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "PHIEUXACMINH", so, 'U', cu, TomTatAnToan("PHIEUXACMINH", p));
    }

    // ---------- 2.2 KẾT LUẬN THẨM TRA LÝ LỊCH ----------
    public async Task CapNhatKetLuanThamTraAsync(KetLuanThamTraViewModel vm)
    {
        var so = vm.SoLyLich.Trim();
        var ll = await Db.LYLICH.FirstOrDefaultAsync(l => l.SoLyLich == so)
            ?? throw new LoiNghiepVu($"Không tìm thấy lý lịch {so}.");
        await phamVi.KiemTraHocVienAsync(Db, ll.MaHV);
        KiemTraCoTheSua(ll, vm.SoPhienBan);

        var con = await Db.CT_LYLICH.AsNoTracking().Where(c => c.SoLyLich == so).ToListAsync();
        var cu = TomTatAnToan("LYLICH", ll);
        ll.KetLuanThamTra = vm.KetLuanThamTra.Trim();
        ll.NgayThamTra = vm.NgayThamTra;
        ChuanBiSua("LYLICH", ll, vm.SoPhienBan, con);

        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "LYLICH", so, 'U', cu, TomTatAnToan("LYLICH", ll));
    }

    // ---------- 2.3 TỔNG HỢP Ý KIẾN NHẬN XÉT ----------
    public async Task<List<(TONGHOPYKIEN Ban, HOCVIEN Hv)>> DanhSachTongHopAsync()
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        return (await (from t in Db.TONGHOPYKIEN.AsNoTracking()
                       join h in hvQuery on t.MaHV equals h.MaHV
                       orderby t.NgayTongHop descending
                       select new { t, h }).ToListAsync())
            .Select(x => (x.t, x.h)).ToList();
    }

    public async Task ThemTongHopAsync(TONGHOPYKIEN th)
    {
        th.SoBanTH = th.SoBanTH.Trim();
        th.MaHV = th.MaHV.Trim();
        await phamVi.KiemTraHocVienAsync(Db, th.MaHV);

        if (await Db.TONGHOPYKIEN.AnyAsync(t => t.SoBanTH == th.SoBanTH))
            throw new LoiNghiepVu($"Số bản tổng hợp {th.SoBanTH} đã tồn tại.");
        if (th.SoThamGia is < 0)
            throw new LoiNghiepVu("Số người tham gia không được âm.");
        if (th.SoTanThanh.HasValue && th.SoThamGia.HasValue && th.SoTanThanh > th.SoThamGia)
            throw new LoiNghiepVu("Số tán thành không được vượt quá số tham gia.");

        th.TrangThaiDuyet = TrangThaiDuyet.DaNhap;
        ChuanBiThem("TONGHOPYKIEN", th);
        Db.TONGHOPYKIEN.Add(th);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "TONGHOPYKIEN", th.SoBanTH, 'I', null, TomTatAnToan("TONGHOPYKIEN", th));
    }

    public async Task DuyetTongHopAsync(string soBanTH, int soPhienBan)
    {
        var th = await Db.TONGHOPYKIEN.FirstOrDefaultAsync(t => t.SoBanTH == soBanTH.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy bản tổng hợp {soBanTH}.");
        await phamVi.KiemTraHocVienAsync(Db, th.MaHV);
        KiemTraCoTheSua(th, soPhienBan);

        var cu = TomTatAnToan("TONGHOPYKIEN", th);
        ChuanBiDuyet("TONGHOPYKIEN", th, soPhienBan);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "TONGHOPYKIEN", th.SoBanTH, 'U', cu, TomTatAnToan("TONGHOPYKIEN", th));
    }
}
