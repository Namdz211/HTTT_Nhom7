using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class PhieuXacMinhController(
    AppDbContext db,
    ThamTraService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CBT02", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index() => View(await service.DanhSachPhieuXmAsync());

    [Quyen("CBT02", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        await NapLyLichAsync();
        return View(new PhieuXacMinhNhapViewModel
        {
            SoPhieuXM = $"PXM-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}",
            NgayXacMinh = DateTime.Today
        });
    }

    [Quyen("CBT02", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(PhieuXacMinhNhapViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await NapLyLichAsync();
            return View(model);
        }
        try
        {
            await service.ThemPhieuXacMinhAsync(model);
            TempData["ThongBao"] = $"Đã lưu phiếu xác minh {model.SoPhieuXM}.";
            return RedirectToAction(nameof(ChiTiet), new { id = model.SoPhieuXM });
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await NapLyLichAsync();
            return View(model);
        }
    }

    [Quyen("CBT02", HanhDongQuyen.Xem)]
    public async Task<IActionResult> ChiTiet(string id)
    {
        try { return View(await service.LayPhieuXacMinhGiaiMaAsync(id)); }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [Quyen("CBT02", HanhDongQuyen.Duyet)]
    [HttpPost]
    public async Task<IActionResult> Duyet(string id, int soPhienBan)
    {
        try
        {
            await service.DuyetPhieuXacMinhAsync(id, soPhienBan);
            TempData["ThongBao"] = $"Đã duyệt khóa phiếu xác minh {id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(ChiTiet), new { id });
    }

    [Quyen("CBT02", HanhDongQuyen.Xem)]
    public async Task<IActionResult> InPhieu(string id) =>
        View(await service.LayPhieuXacMinhGiaiMaAsync(id));

    private async Task NapLyLichAsync()
    {
        var hvQuery = phamVi.LocHocVien(db.HOCVIEN.AsNoTracking());
        ViewBag.LyLich = await (from l in db.LYLICH.AsNoTracking()
                                join h in hvQuery on l.MaHV equals h.MaHV
                                select new { l.SoLyLich, h.MaHV, h.HoTen }).ToListAsync();
    }
}
