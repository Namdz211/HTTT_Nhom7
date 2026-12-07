using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class LyLichController(
    AppDbContext db,
    HoSoVaoDangService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CUY04", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(string? tuKhoa)
    {
        ViewBag.TuKhoa = tuKhoa;
        return View(await service.DanhSachLyLichAsync(tuKhoa));
    }

    [Quyen("CUY04", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
        return View(new LyLichNhapViewModel { SoLyLich = $"LL-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}" });
    }

    [Quyen("CUY04", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(LyLichNhapViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
            return View(model);
        }

        try
        {
            await service.LuuLyLichAsync(model, laSua: false);
            TempData["ThongBao"] = $"Đã lưu và mã hóa lý lịch {model.SoLyLich}.";
            return RedirectToAction(nameof(ChiTiet), new { id = model.SoLyLich });
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
            return View(model);
        }
    }

    [Quyen("CUY04", HanhDongQuyen.Xem)]
    public async Task<IActionResult> ChiTiet(string id)
    {
        try { return View(await service.LayLyLichGiaiMaAsync(id, ghiNhatKyXem: true)); }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [Quyen("CUY04", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> Sua(LyLichNhapViewModel model)
    {
        try
        {
            await service.LuuLyLichAsync(model, laSua: true);
            TempData["ThongBao"] = $"Đã cập nhật lý lịch {model.SoLyLich}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(ChiTiet), new { id = model.SoLyLich });
    }

    [Quyen("CUY04", HanhDongQuyen.Duyet)]
    [HttpPost]
    public async Task<IActionResult> Duyet(string id, int soPhienBan)
    {
        try
        {
            await service.DuyetLyLichAsync(id, soPhienBan);
            TempData["ThongBao"] = $"Đã duyệt và khóa lý lịch {id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(ChiTiet), new { id });
    }
}
