using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class TongHopYKienController(
    AppDbContext db,
    ThamTraService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CUY07", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index() => View(await service.DanhSachTongHopAsync());

    [Quyen("CUY07", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
        return View(new TONGHOPYKIEN
        {
            SoBanTH = $"THY-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}",
            NgayTongHop = DateTime.Today,
            NgayChiUyNX = DateTime.Today,
            ToChucDoanThe = "Chi đoàn / Chi hội phụ nữ / Công đoàn cơ sở",
            SoThamGia = 20,
            SoTanThanh = 20
        });
    }

    [Quyen("CUY07", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(TONGHOPYKIEN model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
            return View(model);
        }
        try
        {
            await service.ThemTongHopAsync(model);
            TempData["ThongBao"] = $"Đã lưu bản tổng hợp ý kiến {model.SoBanTH}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
            return View(model);
        }
    }

    [Quyen("CUY07", HanhDongQuyen.Duyet)]
    [HttpPost]
    public async Task<IActionResult> Duyet(string id, int soPhienBan)
    {
        try
        {
            await service.DuyetTongHopAsync(id, soPhienBan);
            TempData["ThongBao"] = $"Đã duyệt khóa bản tổng hợp {id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}
