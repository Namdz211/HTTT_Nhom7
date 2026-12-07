using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class NhatKyController(
    AppDbContext db,
    NhatKyService nhatKy,
    MaKiemTraService maKiemTra) : Controller
{
    private const int KichThuocTrang = 30;

    [Quyen("QTR04", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(string? maND, string? bangDuLieu, string? hanhDong, DateTime? tuNgay, DateTime? denNgay, int trang = 1)
    {
        if (trang < 1) trang = 1;
        var q = db.NHATKYTHAOTAC.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(maND)) q = q.Where(n => n.MaND.Contains(maND.Trim()));
        if (!string.IsNullOrWhiteSpace(bangDuLieu)) q = q.Where(n => n.BangDuLieu == bangDuLieu.Trim());
        if (!string.IsNullOrWhiteSpace(hanhDong)) q = q.Where(n => n.HanhDong == hanhDong.Trim());
        if (tuNgay.HasValue) q = q.Where(n => n.ThoiGian >= tuNgay.Value.Date);
        if (denNgay.HasValue) q = q.Where(n => n.ThoiGian < denNgay.Value.Date.AddDays(1));

        var tong = await q.CountAsync();
        var tongTrang = Math.Max(1, (int)Math.Ceiling(tong / (double)KichThuocTrang));
        if (trang > tongTrang) trang = tongTrang;

        var ds = await q.OrderByDescending(n => n.MaNK)
            .Skip((trang - 1) * KichThuocTrang)
            .Take(KichThuocTrang)
            .ToListAsync();

        return View(new NhatKyFilterViewModel
        {
            MaND = maND,
            BangDuLieu = bangDuLieu,
            HanhDong = hanhDong,
            TuNgay = tuNgay,
            DenNgay = denNgay,
            Trang = trang,
            TongTrang = tongTrang,
            TongSo = tong,
            DanhSach = ds
        });
    }

    [Quyen("QTR07", HanhDongQuyen.Xem)]
    [HttpGet]
    public IActionResult ToanVen() => View(new ToanVenDuLieuViewModel());

    [Quyen("QTR07", HanhDongQuyen.Xem)]
    [HttpPost]
    public async Task<IActionResult> KiemTraChuoi()
    {
        var kq = await nhatKy.KiemTraChuoiAsync();
        return View(nameof(ToanVen), new ToanVenDuLieuViewModel { KetQuaChuoi = kq });
    }

    [Quyen("QTR07", HanhDongQuyen.Xem)]
    [HttpPost]
    public async Task<IActionResult> KiemTraMaKiemTra()
    {
        var kq = new Dictionary<string, List<string>>();
        foreach (var bang in MaKiemTraService.CacBangGiaoDich)
            kq[bang] = await maKiemTra.KiemTraBangAsync(bang);

        return View(nameof(ToanVen), new ToanVenDuLieuViewModel { KetQuaMaKiemTra = kq });
    }
}
