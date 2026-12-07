using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Mô đun 8 (Bước 9): Đảng viên dự bị &amp; công nhận chính thức (3.1–3.6).
/// </summary>
public class ChinhThucService(
    AppDbContext db,
    MaKiemTraService maKiemTra,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung,
    PhamViService phamVi,
    ThamSoService thamSo)
    : GiaoDichServiceBase(db, maKiemTra, nhatKy, nguoiDung)
{
    // ---------- 3.1 BẢN TỰ KIỂM ĐIỂM ----------
    public async Task<List<(BANTUKD Ban, HOCVIEN Hv)>> DanhSachBanTuKdAsync()
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        return (await (from b in Db.BANTUKD.AsNoTracking()
                       join h in hvQuery on b.MaHV equals h.MaHV
                       orderby b.NgayViet descending
                       select new { b, h }).ToListAsync())
            .Select(x => (x.b, x.h)).ToList();
    }

    public async Task ThemBanTuKdAsync(BANTUKD ban)
    {
        ban.SoBanKD = ban.SoBanKD.Trim();
        ban.MaHV = ban.MaHV.Trim();
        await phamVi.KiemTraHocVienAsync(Db, ban.MaHV);

        if (await Db.BANTUKD.AnyAsync(b => b.SoBanKD == ban.SoBanKD))
            throw new LoiNghiepVu($"Số bản tự kiểm điểm {ban.SoBanKD} đã tồn tại.");

        var dv = await Db.DANGVIEN.AsNoTracking().FirstOrDefaultAsync(d => d.MaHV == ban.MaHV)
            ?? throw new LoiNghiepVu($"Học viên {ban.MaHV} chưa là đảng viên dự bị.");
        if (dv.NgayChinhThuc != null)
            throw new LoiNghiepVu($"Đảng viên {dv.HoTen} đã là đảng viên chính thức.");
        if (!dv.NgayVaoDang.HasValue)
            throw new LoiNghiepVu("Chưa có ngày vào Đảng để tính thời gian dự bị.");

        var soThang = thamSo.LayInt("SO_THANG_DU_BI", 12);
        var ngayDu = dv.NgayVaoDang.Value.Date.AddMonths(soThang);
        if (ban.NgayViet.Date < ngayDu)
            throw new LoiNghiepVu($"Đảng viên dự bị chưa đủ {soThang} tháng kể từ ngày vào Đảng ({dv.NgayVaoDang.Value:dd/MM/yyyy}). Hạn sớm nhất: {ngayDu:dd/MM/yyyy}.");

        ban.TrangThaiDuyet = TrangThaiDuyet.DaNhap;
        ChuanBiThem("BANTUKD", ban);
        Db.BANTUKD.Add(ban);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "BANTUKD", ban.SoBanKD, 'I', null, TomTatAnToan("BANTUKD", ban));
    }

    public async Task DuyetBanTuKdAsync(string soBanKD, int soPhienBan)
    {
        var b = await Db.BANTUKD.FirstOrDefaultAsync(x => x.SoBanKD == soBanKD.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy bản tự kiểm điểm {soBanKD}.");
        await phamVi.KiemTraHocVienAsync(Db, b.MaHV);
        KiemTraCoTheSua(b, soPhienBan);

        var cu = TomTatAnToan("BANTUKD", b);
        ChuanBiDuyet("BANTUKD", b, soPhienBan);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "BANTUKD", b.SoBanKD, 'U', cu, TomTatAnToan("BANTUKD", b));
    }

    // ---------- 3.2 BẢN NHẬN XÉT ĐẢNG VIÊN DỰ BỊ ----------
    public async Task<List<(BANNHANXET Ban, HOCVIEN Hv, DANGVIEN Dv)>> DanhSachBanNhanXetAsync()
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        return (await (from b in Db.BANNHANXET.AsNoTracking()
                       join h in hvQuery on b.MaHV equals h.MaHV
                       join d in Db.DANGVIEN.AsNoTracking() on b.MaDV equals d.MaDV
                       orderby b.NgayLap descending
                       select new { b, h, d }).ToListAsync())
            .Select(x => (x.b, x.h, x.d)).ToList();
    }

    public async Task ThemBanNhanXetAsync(BANNHANXET ban)
    {
        ban.SoBanNX = ban.SoBanNX.Trim();
        ban.MaHV = ban.MaHV.Trim();
        ban.MaDV = ban.MaDV.Trim();
        await phamVi.KiemTraHocVienAsync(Db, ban.MaHV);

        if (await Db.BANNHANXET.AnyAsync(b => b.SoBanNX == ban.SoBanNX))
            throw new LoiNghiepVu($"Số bản nhận xét {ban.SoBanNX} đã tồn tại.");
        var dvDuBi = await Db.DANGVIEN.AsNoTracking().FirstOrDefaultAsync(d => d.MaHV == ban.MaHV)
            ?? throw new LoiNghiepVu($"Học viên {ban.MaHV} chưa là đảng viên dự bị.");
        if (dvDuBi.NgayChinhThuc != null)
            throw new LoiNghiepVu("Học viên này đã được công nhận đảng viên chính thức.");

        var dvNhanXet = await Db.DANGVIEN.AsNoTracking().FirstOrDefaultAsync(d => d.MaDV == ban.MaDV)
            ?? throw new LoiNghiepVu($"Không tìm thấy đảng viên {ban.MaDV}.");
        if (dvNhanXet.NgayChinhThuc == null)
            throw new LoiNghiepVu("Người lập bản nhận xét phải là đảng viên chính thức.");

        ban.TrangThaiDuyet = TrangThaiDuyet.DaNhap;
        ChuanBiThem("BANNHANXET", ban);
        Db.BANNHANXET.Add(ban);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "BANNHANXET", ban.SoBanNX, 'I', null, TomTatAnToan("BANNHANXET", ban));
    }

    public async Task DuyetBanNhanXetAsync(string soBanNX, int soPhienBan)
    {
        var b = await Db.BANNHANXET.FirstOrDefaultAsync(x => x.SoBanNX == soBanNX.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy bản nhận xét {soBanNX}.");
        await phamVi.KiemTraHocVienAsync(Db, b.MaHV);
        KiemTraCoTheSua(b, soPhienBan);

        var cu = TomTatAnToan("BANNHANXET", b);
        ChuanBiDuyet("BANNHANXET", b, soPhienBan);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "BANNHANXET", b.SoBanNX, 'U', cu, TomTatAnToan("BANNHANXET", b));
    }

    // ---------- 3.3 TỔNG HỢP Ý KIẾN ĐẢNG VIÊN DỰ BỊ ----------
    public async Task<List<(TONGHOPYKIENDB Ban, HOCVIEN Hv)>> DanhSachTongHopDbAsync()
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        return (await (from t in Db.TONGHOPYKIENDB.AsNoTracking()
                       join h in hvQuery on t.MaHV equals h.MaHV
                       orderby t.NgayTongHop descending
                       select new { t, h }).ToListAsync())
            .Select(x => (x.t, x.h)).ToList();
    }

    public async Task ThemTongHopDbAsync(TONGHOPYKIENDB th)
    {
        th.SoBanTHDB = th.SoBanTHDB.Trim();
        th.MaHV = th.MaHV.Trim();
        await phamVi.KiemTraHocVienAsync(Db, th.MaHV);

        if (await Db.TONGHOPYKIENDB.AnyAsync(t => t.SoBanTHDB == th.SoBanTHDB))
            throw new LoiNghiepVu($"Số bản tổng hợp {th.SoBanTHDB} đã tồn tại.");
        if (th.SoThamGia is < 0)
            throw new LoiNghiepVu("Số người tham gia không được âm.");
        if (th.SoTanThanh.HasValue && th.SoThamGia.HasValue && th.SoTanThanh > th.SoThamGia)
            throw new LoiNghiepVu("Số tán thành không được lớn hơn số tham gia.");

        th.TrangThaiDuyet = TrangThaiDuyet.DaNhap;
        ChuanBiThem("TONGHOPYKIENDB", th);
        Db.TONGHOPYKIENDB.Add(th);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "TONGHOPYKIENDB", th.SoBanTHDB, 'I', null, TomTatAnToan("TONGHOPYKIENDB", th));
    }

    public async Task DuyetTongHopDbAsync(string soBanTHDB, int soPhienBan)
    {
        var th = await Db.TONGHOPYKIENDB.FirstOrDefaultAsync(t => t.SoBanTHDB == soBanTHDB.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy bản tổng hợp {soBanTHDB}.");
        await phamVi.KiemTraHocVienAsync(Db, th.MaHV);
        KiemTraCoTheSua(th, soPhienBan);

        var cu = TomTatAnToan("TONGHOPYKIENDB", th);
        ChuanBiDuyet("TONGHOPYKIENDB", th, soPhienBan);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "TONGHOPYKIENDB", th.SoBanTHDB, 'U', cu, TomTatAnToan("TONGHOPYKIENDB", th));
    }

    // ---------- 3.4 NGHỊ QUYẾT CHI BỘ ĐỀ NGHỊ CÔNG NHẬN CHÍNH THỨC ----------
    public async Task<List<(NQCHINHTHUC NqCt, NQKETNAP NqKn, HOCVIEN Hv)>> DanhSachNqChinhThucAsync()
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        return (await (from ct in Db.NQCHINHTHUC.AsNoTracking()
                       join kn in Db.NQKETNAP.AsNoTracking() on ct.SoNQ equals kn.SoNQ
                       join h in hvQuery on kn.MaHV equals h.MaHV
                       orderby ct.NgayHop descending
                       select new { ct, kn, h }).ToListAsync())
            .Select(x => (x.ct, x.kn, x.h)).ToList();
    }

    public async Task<string?> ThemNqChinhThucAsync(NQCHINHTHUC nqCt)
    {
        nqCt.SoNQCT = nqCt.SoNQCT.Trim();
        nqCt.SoNQ = nqCt.SoNQ.Trim();

        var nqKn = await Db.NQKETNAP.AsNoTracking().FirstOrDefaultAsync(n => n.SoNQ == nqCt.SoNQ)
            ?? throw new LoiNghiepVu($"Không tìm thấy nghị quyết kết nạp {nqCt.SoNQ}.");
        await phamVi.KiemTraHocVienAsync(Db, nqKn.MaHV);

        if (await Db.NQCHINHTHUC.AnyAsync(x => x.SoNQCT == nqCt.SoNQCT))
            throw new LoiNghiepVu($"Số nghị quyết chính thức {nqCt.SoNQCT} đã tồn tại.");
        if (await Db.NQCHINHTHUC.AnyAsync(x => x.SoNQ == nqCt.SoNQ))
            throw new LoiNghiepVu($"Nghị quyết kết nạp {nqCt.SoNQ} đã có nghị quyết công nhận chính thức (quan hệ 1-1).");

        var duHoSo =
            await Db.BANTUKD.AsNoTracking().AnyAsync(b => b.MaHV == nqKn.MaHV) &&
            await Db.BANNHANXET.AsNoTracking().AnyAsync(b => b.MaHV == nqKn.MaHV) &&
            await Db.TONGHOPYKIENDB.AsNoTracking().AnyAsync(b => b.MaHV == nqKn.MaHV);
        if (!duHoSo)
            throw new LoiNghiepVu($"Chưa đủ hồ sơ dự bị (Bản tự kiểm điểm, Bản nhận xét, Tổng hợp ý kiến ĐV dự bị) cho {nqKn.MaHV}.");

        BieuQuyetService.KiemTraHopLe(nqCt.TongSoDV, nqCt.SoCoMat, nqCt.SoTanThanh, "Chi bộ");

        nqCt.TrangThaiDuyet = TrangThaiDuyet.DaNhap;
        ChuanBiThem("NQCHINHTHUC", nqCt);
        Db.NQCHINHTHUC.Add(nqCt);

        string? canhBaoTre = null;
        if (nqKn.NgayLeKetNap.HasValue)
        {
            var soThang = thamSo.LayInt("SO_THANG_DU_BI", 12);
            var hanXet = thamSo.LayInt("HAN_CHI_BO_XET_CT", 30);
            var ngayHetDuBi = nqKn.NgayLeKetNap.Value.Date.AddMonths(soThang);
            var daQua = thamSo.NgayLamViec().Dem(ngayHetDuBi, nqCt.NgayHop);
            if (daQua > hanXet)
            {
                canhBaoTre = $"Chi bộ xét công nhận chính thức cho {nqKn.MaHV} quá hạn {hanXet} ngày làm việc ({daQua} ngày làm việc từ khi hết dự bị {ngayHetDuBi:dd/MM/yyyy}).";
                Db.CANHBAO.Add(new CANHBAO
                {
                    MaHV = nqKn.MaHV,
                    LoaiCB = "TRE_HAN",
                    MucDo = 3,
                    NoiDung = canhBaoTre,
                    NgayPhatSinh = DateTime.Now,
                    TrangThai = 0
                });
            }
        }

        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "NQCHINHTHUC", nqCt.SoNQCT, 'I', null, TomTatAnToan("NQCHINHTHUC", nqCt));
        return canhBaoTre;
    }

    public async Task DuyetNqChinhThucAsync(string soNQCT, int soPhienBan)
    {
        var nqCt = await Db.NQCHINHTHUC.FirstOrDefaultAsync(x => x.SoNQCT == soNQCT.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy nghị quyết chính thức {soNQCT}.");
        var nqKn = await Db.NQKETNAP.AsNoTracking().FirstAsync(n => n.SoNQ == nqCt.SoNQ);
        await phamVi.KiemTraHocVienAsync(Db, nqKn.MaHV);
        KiemTraCoTheSua(nqCt, soPhienBan);

        var cu = TomTatAnToan("NQCHINHTHUC", nqCt);
        ChuanBiDuyet("NQCHINHTHUC", nqCt, soPhienBan);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "NQCHINHTHUC", nqCt.SoNQCT, 'U', cu, TomTatAnToan("NQCHINHTHUC", nqCt));
    }

    // ---------- 3.5 – 3.6 NGHỊ QUYẾT & QUYẾT ĐỊNH CÔNG NHẬN CHÍNH THỨC ----------
    public async Task<List<(NQDANGUYCT DuCt, NQCHINHTHUC NqCt, HOCVIEN Hv)>> DanhSachNqDangUyCtAsync()
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        return (await (from du in Db.NQDANGUYCT.AsNoTracking()
                       join ct in Db.NQCHINHTHUC.AsNoTracking() on du.SoNQCT equals ct.SoNQCT
                       join kn in Db.NQKETNAP.AsNoTracking() on ct.SoNQ equals kn.SoNQ
                       join h in hvQuery on kn.MaHV equals h.MaHV
                       orderby du.NgayHop descending
                       select new { du, ct, h }).ToListAsync())
            .Select(x => (x.du, x.ct, x.h)).ToList();
    }

    public async Task ThemNqDangUyCtAsync(NQDANGUYCT du)
    {
        du.SoNQDUCT = du.SoNQDUCT.Trim();
        du.SoNQCT = du.SoNQCT.Trim();
        var nqCt = await Db.NQCHINHTHUC.AsNoTracking().FirstOrDefaultAsync(n => n.SoNQCT == du.SoNQCT)
            ?? throw new LoiNghiepVu($"Không tìm thấy nghị quyết chi bộ {du.SoNQCT}.");
        var nqKn = await Db.NQKETNAP.AsNoTracking().FirstAsync(n => n.SoNQ == nqCt.SoNQ);
        await phamVi.KiemTraHocVienAsync(Db, nqKn.MaHV);

        if (await Db.NQDANGUYCT.AnyAsync(x => x.SoNQDUCT == du.SoNQDUCT))
            throw new LoiNghiepVu($"Số nghị quyết Đảng ủy {du.SoNQDUCT} đã tồn tại.");
        if (await Db.NQDANGUYCT.AnyAsync(x => x.SoNQCT == du.SoNQCT))
            throw new LoiNghiepVu($"Nghị quyết chi bộ {du.SoNQCT} đã có nghị quyết Đảng ủy.");

        BieuQuyetService.KiemTraHopLe(du.TongSoCapUy, du.SoCoMat, du.SoTanThanh, "Đảng ủy cơ sở");

        du.TrangThaiDuyet = TrangThaiDuyet.DaNhap;
        ChuanBiThem("NQDANGUYCT", du);
        Db.NQDANGUYCT.Add(du);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "NQDANGUYCT", du.SoNQDUCT, 'I', null, TomTatAnToan("NQDANGUYCT", du));
    }

    public async Task<string?> GhiQuyetDinhCongNhanAsync(string soNQDUCT, string soQD, DateTime ngayQD, int soPhienBan)
    {
        var du = await Db.NQDANGUYCT.FirstOrDefaultAsync(x => x.SoNQDUCT == soNQDUCT.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy nghị quyết Đảng ủy {soNQDUCT}.");
        var nqCt = await Db.NQCHINHTHUC.AsNoTracking().FirstAsync(n => n.SoNQCT == du.SoNQCT);
        var nqKn = await Db.NQKETNAP.AsNoTracking().FirstAsync(n => n.SoNQ == nqCt.SoNQ);
        await phamVi.KiemTraHocVienAsync(Db, nqKn.MaHV);
        KiemTraCoTheSua(du, soPhienBan);

        soQD = soQD.Trim();
        if (await Db.NQDANGUYCT.AnyAsync(x => x.SoQDChinhThuc == soQD && x.SoNQDUCT != du.SoNQDUCT))
            throw new LoiNghiepVu($"Số quyết định công nhận chính thức {soQD} đã tồn tại.");
        if (ngayQD.Date < nqCt.NgayHop.Date)
            throw new LoiNghiepVu("Ngày quyết định không được trước ngày chi bộ họp xét.");

        var han = thamSo.LayInt("HAN_QD_CONG_NHAN", 30);
        var daQua = thamSo.NgayLamViec().Dem(nqCt.NgayHop, ngayQD);
        string? canhBaoTre = null;

        var cu = TomTatAnToan("NQDANGUYCT", du);
        du.SoQDChinhThuc = soQD;
        du.NgayQDChinhThuc = ngayQD;
        ChuanBiDuyet("NQDANGUYCT", du, soPhienBan);

        var dv = await Db.DANGVIEN.FirstOrDefaultAsync(d => d.MaHV == nqKn.MaHV);
        if (dv != null)
            dv.NgayChinhThuc = ngayQD;

        if (daQua > han)
        {
            canhBaoTre = $"Quyết định công nhận chính thức {soQD} cho {nqKn.MaHV} quá hạn {han} ngày làm việc ({daQua} ngày làm việc từ NQ chi bộ {nqCt.NgayHop:dd/MM/yyyy}).";
            Db.CANHBAO.Add(new CANHBAO
            {
                MaHV = nqKn.MaHV,
                LoaiCB = "TRE_HAN",
                MucDo = 3,
                NoiDung = canhBaoTre,
                NgayPhatSinh = DateTime.Now,
                TrangThai = 0
            });
        }

        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "NQDANGUYCT", du.SoNQDUCT, 'U', cu, TomTatAnToan("NQDANGUYCT", du));
        if (dv != null)
            await NhatKy.GhiAsync(NguoiDung.MaND, "DANGVIEN", dv.MaDV, 'U', null, TomTatAnToan("DANGVIEN", dv));

        return canhBaoTre;
    }
}
