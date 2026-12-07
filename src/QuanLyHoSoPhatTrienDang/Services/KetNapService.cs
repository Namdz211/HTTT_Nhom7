using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Mô đun 7 (Bước 8): Xét và quyết định kết nạp (2.4 NQKETNAP, 2.5 Thẩm định,
/// 2.6 NQDANGUYKN + tệp quét, 2.7 Quyết định + hạn 60 ngày làm việc, 2.8 Lễ kết nạp + tạo DANGVIEN dự bị).
/// </summary>
public class KetNapService(
    AppDbContext db,
    MaKiemTraService maKiemTra,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung,
    PhamViService phamVi,
    ThamSoService thamSo)
    : GiaoDichServiceBase(db, maKiemTra, nhatKy, nguoiDung)
{
    // ---------- 2.4 NGHỊ QUYẾT CHI BỘ ĐỀ NGHỊ KẾT NẠP ----------
    public async Task<List<(NQKETNAP Nq, HOCVIEN Hv)>> DanhSachNqKetNapAsync()
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        return (await (from n in Db.NQKETNAP.AsNoTracking()
                       join h in hvQuery on n.MaHV equals h.MaHV
                       orderby n.NgayHop descending
                       select new { n, h }).ToListAsync())
            .Select(x => (x.n, x.h)).ToList();
    }

    public async Task<bool> KiemTraDuHoSoKetNapAsync(string maHV)
    {
        var ma = maHV.Trim();
        return await Db.DONXIN.AsNoTracking().AnyAsync(x => x.MaHV == ma) &&
               await Db.LYLICH.AsNoTracking().AnyAsync(x => x.MaHV == ma) &&
               await Db.NQGIOITHIEUDOAN.AsNoTracking().AnyAsync(x => x.MaHV == ma) &&
               await Db.GIAYGT.AsNoTracking().AnyAsync(x => x.MaHV == ma) &&
               await Db.TONGHOPYKIEN.AsNoTracking().AnyAsync(x => x.MaHV == ma);
    }

    public async Task ThemNqKetNapAsync(NQKETNAP nq)
    {
        nq.SoNQ = nq.SoNQ.Trim();
        nq.MaHV = nq.MaHV.Trim();
        await phamVi.KiemTraHocVienAsync(Db, nq.MaHV);

        if (await Db.NQKETNAP.AnyAsync(x => x.SoNQ == nq.SoNQ))
            throw new LoiNghiepVu($"Số nghị quyết {nq.SoNQ} đã tồn tại.");
        if (!await KiemTraDuHoSoKetNapAsync(nq.MaHV))
            throw new LoiNghiepVu($"Học viên {nq.MaHV} chưa đủ thành phần hồ sơ (Đơn xin, Lý lịch, NQ Đoàn, Giấy GT, Tổng hợp ý kiến).");

        BieuQuyetService.KiemTraHopLe(nq.TongSoDV, nq.SoCoMat, nq.SoTanThanh, "Chi bộ");

        nq.TrangThaiDuyet = TrangThaiDuyet.DaNhap;
        ChuanBiThem("NQKETNAP", nq);
        Db.NQKETNAP.Add(nq);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "NQKETNAP", nq.SoNQ, 'I', null, TomTatAnToan("NQKETNAP", nq));
    }

    public async Task DuyetKhoaNqKetNapAsync(string soNQ, int soPhienBan)
    {
        var nq = await Db.NQKETNAP.FirstOrDefaultAsync(x => x.SoNQ == soNQ.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy nghị quyết {soNQ}.");
        await phamVi.KiemTraHocVienAsync(Db, nq.MaHV);
        KiemTraCoTheSua(nq, soPhienBan);

        var cu = TomTatAnToan("NQKETNAP", nq);
        ChuanBiDuyet("NQKETNAP", nq, soPhienBan);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "NQKETNAP", nq.SoNQ, 'U', cu, TomTatAnToan("NQKETNAP", nq));
    }

    // ---------- 2.5 THẨM ĐỊNH HỒ SƠ ĐỀ NGHỊ KẾT NẠP ----------
    public async Task ThamDinhHoSoAsync(string soNQ, string ketQuaThamDinh, int soPhienBan)
    {
        var nq = await Db.NQKETNAP.FirstOrDefaultAsync(x => x.SoNQ == soNQ.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy nghị quyết {soNQ}.");
        await phamVi.KiemTraHocVienAsync(Db, nq.MaHV);
        KiemTraCoTheSua(nq, soPhienBan);

        if (!await KiemTraDuHoSoKetNapAsync(nq.MaHV))
            throw new LoiNghiepVu("Hồ sơ chưa đủ thành phần để thẩm định.");
        BieuQuyetService.KiemTraHopLe(nq.TongSoDV, nq.SoCoMat, nq.SoTanThanh, "Chi bộ");

        var cu = TomTatAnToan("NQKETNAP", nq);
        nq.KetQuaThamDinh = ketQuaThamDinh.Trim();
        if (string.Equals(nq.KetQuaThamDinh, "Đạt", StringComparison.OrdinalIgnoreCase))
            nq.TrangThaiDuyet = TrangThaiDuyet.DaThamDinh;
        ChuanBiSua("NQKETNAP", nq, soPhienBan);

        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "NQKETNAP", nq.SoNQ, 'U', cu, TomTatAnToan("NQKETNAP", nq));
    }

    // ---------- 2.6 NGHỊ QUYẾT ĐẢNG ỦY CƠ SỞ ----------
    public async Task<List<(NQDANGUYKN Du, NQKETNAP Cb, HOCVIEN Hv)>> DanhSachNqDangUyAsync()
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        return (await (from du in Db.NQDANGUYKN.AsNoTracking()
                       join cb in Db.NQKETNAP.AsNoTracking() on du.SoNQ equals cb.SoNQ
                       join h in hvQuery on cb.MaHV equals h.MaHV
                       orderby du.NgayHop descending
                       select new { du, cb, h }).ToListAsync())
            .Select(x => (x.du, x.cb, x.h)).ToList();
    }

    public async Task ThemNqDangUyAsync(NQDANGUYKN du)
    {
        du.SoNQDU = du.SoNQDU.Trim();
        du.SoNQ = du.SoNQ.Trim();
        var nqCb = await Db.NQKETNAP.AsNoTracking().FirstOrDefaultAsync(n => n.SoNQ == du.SoNQ)
            ?? throw new LoiNghiepVu($"Không tìm thấy nghị quyết chi bộ {du.SoNQ}.");
        await phamVi.KiemTraHocVienAsync(Db, nqCb.MaHV);

        if (!string.Equals(nqCb.KetQuaThamDinh?.Trim(), "Đạt", StringComparison.OrdinalIgnoreCase))
            throw new LoiNghiepVu($"Nghị quyết chi bộ {du.SoNQ} chưa có kết quả thẩm định 'Đạt'.");
        if (await Db.NQDANGUYKN.AnyAsync(x => x.SoNQDU == du.SoNQDU))
            throw new LoiNghiepVu($"Số nghị quyết Đảng ủy {du.SoNQDU} đã tồn tại.");
        if (await Db.NQDANGUYKN.AnyAsync(x => x.SoNQ == du.SoNQ))
            throw new LoiNghiepVu($"Nghị quyết chi bộ {du.SoNQ} đã có nghị quyết Đảng ủy.");

        BieuQuyetService.KiemTraHopLe(du.TongSoCapUy, du.SoCoMat, du.SoTanThanh, "Đảng ủy cơ sở");

        du.TrangThaiDuyet = TrangThaiDuyet.DaNhap;
        ChuanBiThem("NQDANGUYKN", du);
        Db.NQDANGUYKN.Add(du);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "NQDANGUYKN", du.SoNQDU, 'I', null, TomTatAnToan("NQDANGUYKN", du));
    }

    // ---------- 2.7 GHI NHẬN QUYẾT ĐỊNH KẾT NẠP (KIỂM TRA HẠN 60 NGÀY LÀM VIỆC) ----------
    public async Task<string?> GhiQuyetDinhKetNapAsync(string soNQDU, string soQD, DateTime ngayQD, int soPhienBan)
    {
        var du = await Db.NQDANGUYKN.FirstOrDefaultAsync(x => x.SoNQDU == soNQDU.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy nghị quyết Đảng ủy {soNQDU}.");
        var nqCb = await Db.NQKETNAP.AsNoTracking().FirstAsync(n => n.SoNQ == du.SoNQ);
        await phamVi.KiemTraHocVienAsync(Db, nqCb.MaHV);
        KiemTraCoTheSua(du, soPhienBan);

        soQD = soQD.Trim();
        if (await Db.NQDANGUYKN.AnyAsync(x => x.SoQDKetNap == soQD && x.SoNQDU != du.SoNQDU))
            throw new LoiNghiepVu($"Số quyết định kết nạp {soQD} đã tồn tại.");
        if (ngayQD.Date < nqCb.NgayHop.Date)
            throw new LoiNghiepVu("Ngày quyết định kết nạp không được trước ngày chi bộ họp xét.");

        var hanNgay = thamSo.LayInt("HAN_QD_KET_NAP", 60);
        var soNgayLamViec = thamSo.NgayLamViec().Dem(nqCb.NgayHop, ngayQD);
        string? canhBaoTre = null;

        var cu = TomTatAnToan("NQDANGUYKN", du);
        du.SoQDKetNap = soQD;
        du.NgayQDKetNap = ngayQD;
        ChuanBiDuyet("NQDANGUYKN", du, soPhienBan);

        if (soNgayLamViec > hanNgay)
        {
            canhBaoTre = $"Quyết định kết nạp {soQD} cho {nqCb.MaHV} quá hạn {hanNgay} ngày làm việc ({soNgayLamViec} ngày làm việc kể từ NQ chi bộ {nqCb.NgayHop:dd/MM/yyyy}).";
            Db.CANHBAO.Add(new CANHBAO
            {
                MaHV = nqCb.MaHV,
                LoaiCB = "TRE_HAN",
                MucDo = 3,
                NoiDung = canhBaoTre,
                NgayPhatSinh = DateTime.Now,
                TrangThai = 0
            });
        }

        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "NQDANGUYKN", du.SoNQDU, 'U', cu, TomTatAnToan("NQDANGUYKN", du));
        return canhBaoTre;
    }

    // ---------- 2.8 GHI NHẬN LỄ KẾT NẠP -> TẠO ĐẢNG VIÊN DỰ BỊ ----------
    public async Task<DANGVIEN> GhiNhanLeKetNapAsync(string soNQ, DateTime ngayLe, string maDVGiupDo, int soPhienBan)
    {
        var nq = await Db.NQKETNAP.FirstOrDefaultAsync(x => x.SoNQ == soNQ.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy nghị quyết {soNQ}.");
        var hv = await phamVi.KiemTraHocVienAsync(Db, nq.MaHV);
        KiemTraCoTheSua(nq, soPhienBan);

        var du = await Db.NQDANGUYKN.AsNoTracking().FirstOrDefaultAsync(d => d.SoNQ == nq.SoNQ);
        if (du == null || string.IsNullOrWhiteSpace(du.SoQDKetNap) || !du.NgayQDKetNap.HasValue)
            throw new LoiNghiepVu("Chưa có quyết định kết nạp của Đảng ủy.");
        if (ngayLe.Date < du.NgayQDKetNap.Value.Date)
            throw new LoiNghiepVu("Ngày tổ chức lễ kết nạp không được trước ngày quyết định kết nạp.");

        var dvGiup = await Db.DANGVIEN.AsNoTracking().FirstOrDefaultAsync(d => d.MaDV == maDVGiupDo.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy đảng viên giúp đỡ {maDVGiupDo}.");
        if (dvGiup.NgayChinhThuc == null)
            throw new LoiNghiepVu("Người được phân công giúp đỡ phải là đảng viên chính thức.");

        var cu = TomTatAnToan("NQKETNAP", nq);
        nq.NgayLeKetNap = ngayLe;
        nq.MaDVGiupDo = dvGiup.MaDV;
        ChuanBiDuyet("NQKETNAP", nq, soPhienBan);

        var dvMoi = await Db.DANGVIEN.FirstOrDefaultAsync(d => d.MaHV == hv.MaHV);
        if (dvMoi == null)
        {
            var maDvMoi = await SinhMaDangVienAsync();
            dvMoi = new DANGVIEN
            {
                MaDV = maDvMoi,
                HoTen = hv.HoTen,
                ChucVu = "Học viên",
                ChiBo = hv.DonVi,
                NgayVaoDang = ngayLe,
                NgayChinhThuc = null,
                MaHV = hv.MaHV
            };
            Db.DANGVIEN.Add(dvMoi);
        }

        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "NQKETNAP", nq.SoNQ, 'U', cu, TomTatAnToan("NQKETNAP", nq));
        await NhatKy.GhiAsync(NguoiDung.MaND, "DANGVIEN", dvMoi.MaDV, 'I', null, TomTatAnToan("DANGVIEN", dvMoi));
        return dvMoi;
    }

    private async Task<string> SinhMaDangVienAsync()
    {
        var maLonNhat = await Db.DANGVIEN.AsNoTracking()
            .Where(d => d.MaDV.StartsWith("DV"))
            .OrderByDescending(d => d.MaDV)
            .Select(d => d.MaDV)
            .FirstOrDefaultAsync();
        var so = 400;
        if (maLonNhat != null && int.TryParse(maLonNhat[2..], out var hienTai))
            so = hienTai;
        return $"DV{so + 1:D6}";
    }
}
