using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class LichSuDangNhapController(AppDbContext db) : Controller
{
    private const int KichThuocTrang = 30;

    [Quyen("QTR03", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(string? tuKhoa, byte? ketQua, DateTime? tuNgay, DateTime? denNgay, int trang = 1)
    {
        if (trang < 1) trang = 1;

        var q = from ls in db.LICHSUDANGNHAP.AsNoTracking()
                join nd in db.NGUOIDUNG.AsNoTracking() on ls.MaND equals nd.MaND
                select new { ls, nd };

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var tk = tuKhoa.Trim();
            q = q.Where(x => (x.nd.TenDangNhap != null && x.nd.TenDangNhap.Contains(tk))
                          || x.ls.MaND.Contains(tk)
                          || (x.ls.DiaChiMay != null && x.ls.DiaChiMay.Contains(tk)));
        }
        if (ketQua.HasValue)
            q = q.Where(x => x.ls.KetQua == ketQua.Value);
        if (tuNgay.HasValue)
            q = q.Where(x => x.ls.ThoiGian >= tuNgay.Value.Date);
        if (denNgay.HasValue)
            q = q.Where(x => x.ls.ThoiGian < denNgay.Value.Date.AddDays(1));

        var tongSo = await q.CountAsync();
        var tongTrang = Math.Max(1, (int)Math.Ceiling(tongSo / (double)KichThuocTrang));
        if (trang > tongTrang) trang = tongTrang;

        var danhSach = await q.OrderByDescending(x => x.ls.ThoiGian)
            .ThenByDescending(x => x.ls.MaLS)
            .Skip((trang - 1) * KichThuocTrang)
            .Take(KichThuocTrang)
            .Select(x => new LichSuDangNhapDong(
                x.ls.MaLS,
                x.ls.MaND,
                x.nd.TenDangNhap ?? x.ls.MaND,
                x.nd.MaNhom,
                x.ls.ThoiGian,
                x.ls.DiaChiMay,
                x.ls.KetQua))
            .ToListAsync();

        return View(new LichSuDangNhapFilterViewModel
        {
            TuKhoa = tuKhoa,
            KetQua = ketQua,
            TuNgay = tuNgay,
            DenNgay = denNgay,
            Trang = trang,
            TongTrang = tongTrang,
            TongSo = tongSo,
            DanhSach = danhSach
        });
    }
}
