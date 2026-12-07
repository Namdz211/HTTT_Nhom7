using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class SaoLuuController(AppDbContext db, SaoLuuService service) : Controller
{
    [Quyen("QTR05", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index()
    {
        ViewBag.ThuMuc = service.ThuMucSaoLuu;
        ViewBag.CacTep = service.DanhSachTep();
        ViewBag.LichSu = await db.SUKIENGIAMSAT.AsNoTracking()
            .Where(s => s.NguonSK == "SaoLuu")
            .OrderByDescending(s => s.ThoiGian).Take(20).ToListAsync();
        return View();
    }

    [Quyen("QTR05", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> SaoLuuNgay()
    {
        try
        {
            var duongDan = await service.SaoLuuDayDuAsync();
            TempData["ThongBao"] = $"Đã sao lưu CSDL thành công tại: {duongDan}";
        }
        catch (Exception ex)
        {
            TempData["Loi"] = $"Sao lưu thất bại: {ex.Message}";
        }
        return RedirectToAction(nameof(Index));
    }
}
