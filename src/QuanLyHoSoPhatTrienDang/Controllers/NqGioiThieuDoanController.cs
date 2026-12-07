using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class NqGioiThieuDoanController(
    AppDbContext db,
    HoSoVaoDangService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CUY05", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index() => View(await service.DanhSachNqDoanAsync());

    [Quyen("CUY05", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
        return View(new NQGIOITHIEUDOAN
        {
            SoNQDoan = $"NQD-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}",
            NgayHop = DateTime.Today.AddDays(-2),
            NgayTiepNhan = DateTime.Today,
            ToChucDoan = "BCH Đoàn cơ sở Tiểu đoàn",
            TongSoUyVien = 9,
            SoCoMat = 9,
            SoTanThanh = 9
        });
    }

    [Quyen("CUY05", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(NQGIOITHIEUDOAN model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
            return View(model);
        }
        try
        {
            await service.ThemNqDoanAsync(model);
            TempData["ThongBao"] = $"Đã tiếp nhận nghị quyết Đoàn {model.SoNQDoan}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
            return View(model);
        }
    }

    [Quyen("CUY05", HanhDongQuyen.Duyet)]
    [HttpPost]
    public async Task<IActionResult> Duyet(string id, int soPhienBan)
    {
        try
        {
            await service.DuyetNqDoanAsync(id, soPhienBan);
            TempData["ThongBao"] = $"Đã duyệt khóa nghị quyết Đoàn {id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}
