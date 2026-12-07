using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class TieuChiController(
    AppDbContext db,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung) : Controller
{
    [Quyen("CBT01", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index()
    {
        var ds = await db.TIEUCHIXET.AsNoTracking()
            .OrderByDescending(t => t.NamHoc).ThenBy(t => t.MaTC).ToListAsync();
        return View(ds);
    }

    [Quyen("CBT01", HanhDongQuyen.Them)]
    [HttpGet]
    public IActionResult Tao() => View(new TIEUCHIXET { NamHoc = "2025-2026", HieuLucTu = DateTime.Today });

    [Quyen("CBT01", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(TIEUCHIXET model)
    {
        try { BieuThucTieuChi.KiemTraCuPhap(model.BieuThuc); }
        catch (LoiNghiepVu ex) { ModelState.AddModelError(nameof(model.BieuThuc), ex.Message); }

        if (await db.TIEUCHIXET.AnyAsync(t => t.MaTC == model.MaTC.Trim()))
            ModelState.AddModelError(nameof(model.MaTC), "Mã tiêu chí đã tồn tại.");

        if (!ModelState.IsValid) return View(model);

        model.MaTC = model.MaTC.Trim();
        model.NamHoc = model.NamHoc.Trim();
        db.TIEUCHIXET.Add(model);
        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(nguoiDung.MaND, "TIEUCHIXET", model.MaTC, 'I', null,
            GiaoDichServiceBase.TomTatAnToan("TIEUCHIXET", model));

        TempData["ThongBao"] = $"Đã thêm tiêu chí {model.MaTC}.";
        return RedirectToAction(nameof(Index));
    }

    [Quyen("CBT01", HanhDongQuyen.Sua)]
    [HttpGet]
    public async Task<IActionResult> Sua(string id)
    {
        var tc = await db.TIEUCHIXET.AsNoTracking().FirstOrDefaultAsync(t => t.MaTC == id.Trim());
        return tc == null ? NotFound() : View(tc);
    }

    [Quyen("CBT01", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> Sua(TIEUCHIXET model)
    {
        try { BieuThucTieuChi.KiemTraCuPhap(model.BieuThuc); }
        catch (LoiNghiepVu ex) { ModelState.AddModelError(nameof(model.BieuThuc), ex.Message); }

        if (!ModelState.IsValid) return View(model);

        var cu = await db.TIEUCHIXET.FirstOrDefaultAsync(t => t.MaTC == model.MaTC.Trim());
        if (cu == null) return NotFound();

        var tomTatCu = GiaoDichServiceBase.TomTatAnToan("TIEUCHIXET", cu);
        cu.NamHoc = model.NamHoc.Trim();
        cu.TenTieuChi = model.TenTieuChi?.Trim();
        cu.BieuThuc = model.BieuThuc?.Trim();
        cu.NguongGiaTri = model.NguongGiaTri;
        cu.VanBanCanCu = model.VanBanCanCu?.Trim();
        cu.HieuLucTu = model.HieuLucTu;

        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(nguoiDung.MaND, "TIEUCHIXET", cu.MaTC, 'U', tomTatCu,
            GiaoDichServiceBase.TomTatAnToan("TIEUCHIXET", cu));

        TempData["ThongBao"] = $"Đã cập nhật tiêu chí {cu.MaTC}.";
        return RedirectToAction(nameof(Index));
    }

    [Quyen("CBT01", HanhDongQuyen.Xoa)]
    [HttpPost]
    public async Task<IActionResult> Xoa(string id)
    {
        var tc = await db.TIEUCHIXET.FirstOrDefaultAsync(t => t.MaTC == id.Trim());
        if (tc != null)
        {
            var cu = GiaoDichServiceBase.TomTatAnToan("TIEUCHIXET", tc);
            db.TIEUCHIXET.Remove(tc);
            await db.SaveChangesAsync();
            await nhatKy.GhiAsync(nguoiDung.MaND, "TIEUCHIXET", tc.MaTC, 'D', cu, null);
            TempData["ThongBao"] = $"Đã xóa tiêu chí {tc.MaTC}.";
        }
        return RedirectToAction(nameof(Index));
    }
}
