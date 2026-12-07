using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

public record MocTienTrinh(int Buoc, string TenBuoc, bool DaHoanThanh, DateTime? NgayHoanThanh, string? GhiChu);
public record TrangThaiHoSoKetQua(string MaHV, int BuocHienTai, string TrangThaiHienTai, List<MocTienTrinh> CacMoc);

/// <summary>
/// Suy ra 8 bước / 13 trạng thái hồ sơ phát triển Đảng từ 12 bảng hiện có (không thêm bảng thừa).
/// </summary>
public class TrangThaiHoSoService(AppDbContext db)
{
    public async Task<TrangThaiHoSoKetQua> ComputeTrangThaiHoSoAsync(string maHV)
    {
        var ma = maHV.Trim();

        var dsNguon = await (from ct in db.CT_DSNGUON.AsNoTracking()
                             join ds in db.DSNGUON.AsNoTracking() on ct.SoDS equals ds.SoDS
                             where ct.MaHV == ma
                             orderby ds.TrangThaiDuyet descending, ds.NgayLap descending
                             select ds).FirstOrDefaultAsync();

        var giayBoiDuong = await db.GIAYCNBD.AsNoTracking()
            .Where(g => g.MaHV == ma).OrderByDescending(g => g.NgayCap).FirstOrDefaultAsync();
        var donXin = await db.DONXIN.AsNoTracking()
            .Where(d => d.MaHV == ma).OrderByDescending(d => d.NgayLamDon).FirstOrDefaultAsync();
        var lyLich = await db.LYLICH.AsNoTracking()
            .Where(l => l.MaHV == ma).OrderByDescending(l => l.NgayKhai).FirstOrDefaultAsync();
        var nqDoan = await db.NQGIOITHIEUDOAN.AsNoTracking()
            .Where(n => n.MaHV == ma).OrderByDescending(n => n.NgayHop).FirstOrDefaultAsync();
        var giayGt = await db.GIAYGT.AsNoTracking()
            .Where(g => g.MaHV == ma).OrderByDescending(g => g.NgayLap).FirstOrDefaultAsync();
        var tongHop = await db.TONGHOPYKIEN.AsNoTracking()
            .Where(t => t.MaHV == ma).OrderByDescending(t => t.NgayTongHop).FirstOrDefaultAsync();
        var nqKetNap = await db.NQKETNAP.AsNoTracking()
            .Where(n => n.MaHV == ma).OrderByDescending(n => n.NgayHop).FirstOrDefaultAsync();
        var nqDangUyKn = nqKetNap == null
            ? null
            : await db.NQDANGUYKN.AsNoTracking().FirstOrDefaultAsync(n => n.SoNQ == nqKetNap.SoNQ);
        var dangVien = await db.DANGVIEN.AsNoTracking().FirstOrDefaultAsync(d => d.MaHV == ma);
        var banTuKd = await db.BANTUKD.AsNoTracking()
            .Where(b => b.MaHV == ma).OrderByDescending(b => b.NgayViet).FirstOrDefaultAsync();
        var nqChinhThuc = nqKetNap == null
            ? null
            : await db.NQCHINHTHUC.AsNoTracking().FirstOrDefaultAsync(n => n.SoNQ == nqKetNap.SoNQ);
        var nqDangUyCt = nqChinhThuc == null
            ? null
            : await db.NQDANGUYCT.AsNoTracking().FirstOrDefaultAsync(n => n.SoNQCT == nqChinhThuc.SoNQCT);

        var daVaoNguonDuyet = dsNguon?.TrangThaiDuyet == TrangThaiDuyet.DaDuyet;
        var daBoiDuong = giayBoiDuong != null;
        var daNopHoSo = donXin != null && lyLich != null;
        var daGioiThieu = nqDoan != null && giayGt != null;
        var daThamTra = lyLich?.NgayThamTra != null && tongHop != null;
        var daNqKetNap = nqKetNap != null;
        var daQdKetNap = nqDangUyKn?.NgayQDKetNap != null;
        var daLeKetNap = nqKetNap?.NgayLeKetNap != null || dangVien != null;
        var daChinhThuc = dangVien?.NgayChinhThuc != null || nqDangUyCt?.NgayQDChinhThuc != null;

        var moc = new List<MocTienTrinh>
        {
            new(1, "Vào danh sách nguồn phát triển Đảng", dsNguon != null, dsNguon?.NgayThongQua ?? dsNguon?.NgayLap,
                dsNguon == null ? null : (daVaoNguonDuyet ? $"Đã thông qua ({dsNguon.SoDS})" : $"Chờ thông qua ({dsNguon.SoDS})")),
            new(2, "Hoàn thành bồi dưỡng nhận thức về Đảng", daBoiDuong, giayBoiDuong?.NgayCap, giayBoiDuong?.SoGiayCN),
            new(3, "Nộp đơn xin vào Đảng & lý lịch", daNopHoSo, donXin?.NgayTiepNhan ?? lyLich?.NgayKhai,
                donXin != null ? $"Đơn {donXin.SoDon}" : null),
            new(4, "Nghị quyết Đoàn & Giấy giới thiệu", daGioiThieu, giayGt?.NgayLap,
                giayGt != null ? $"Giấy GT {giayGt.SoGiayGT}" : null),
            new(5, "Thẩm tra lý lịch & Tổng hợp ý kiến", daThamTra, lyLich?.NgayThamTra,
                tongHop != null ? $"Tổng hợp {tongHop.SoBanTH}" : null),
            new(6, "Nghị quyết chi bộ & Đảng ủy xét kết nạp", daQdKetNap, nqDangUyKn?.NgayQDKetNap ?? nqKetNap?.NgayHop,
                nqDangUyKn?.SoQDKetNap ?? nqKetNap?.SoNQ),
            new(7, "Lễ kết nạp – Đảng viên dự bị", daLeKetNap, nqKetNap?.NgayLeKetNap ?? dangVien?.NgayVaoDang,
                dangVien?.MaDV),
            new(8, "Xét & công nhận đảng viên chính thức", daChinhThuc, dangVien?.NgayChinhThuc ?? nqDangUyCt?.NgayQDChinhThuc,
                nqDangUyCt?.SoQDChinhThuc ?? (banTuKd != null ? $"Đã nộp tự kiểm điểm {banTuKd.SoBanKD}" : null))
        };

        // Xác định trạng thái chi tiết (13 trạng thái / 8 bước)
        string trangThai;
        int buoc;
        if (daChinhThuc) { buoc = 8; trangThai = "Đảng viên chính thức"; }
        else if (nqChinhThuc != null) { buoc = 8; trangThai = "Đảng ủy đang xét công nhận chính thức"; }
        else if (banTuKd != null) { buoc = 8; trangThai = "Đang xét công nhận chính thức tại chi bộ"; }
        else if (daLeKetNap) { buoc = 7; trangThai = "Đảng viên dự bị"; }
        else if (daQdKetNap) { buoc = 6; trangThai = "Đã có quyết định kết nạp (chờ tổ chức lễ)"; }
        else if (nqDangUyKn != null) { buoc = 6; trangThai = "Đảng ủy cơ sở đã họp xét kết nạp"; }
        else if (daNqKetNap) { buoc = 6; trangThai = "Chi bộ đã ra nghị quyết đề nghị kết nạp"; }
        else if (daThamTra) { buoc = 5; trangThai = "Đã thẩm tra lý lịch & tổng hợp ý kiến"; }
        else if (lyLich != null && (daGioiThieu || nqDoan != null)) { buoc = 4; trangThai = daGioiThieu ? "Đang thẩm tra lý lịch" : "Đã có NQ giới thiệu Đoàn"; }
        else if (daNopHoSo || donXin != null) { buoc = 3; trangThai = "Đã tiếp nhận đơn/lý lịch xin vào Đảng"; }
        else if (daBoiDuong) { buoc = 2; trangThai = "Đã hoàn thành bồi dưỡng nhận thức về Đảng"; }
        else if (daVaoNguonDuyet) { buoc = 1; trangThai = "Trong nguồn phát triển Đảng (đã duyệt)"; }
        else if (dsNguon != null) { buoc = 1; trangThai = "Trong danh sách nguồn (chờ chi bộ thông qua)"; }
        else { buoc = 0; trangThai = "Chưa vào nguồn"; }

        return new TrangThaiHoSoKetQua(ma, buoc, trangThai, moc);
    }
}
