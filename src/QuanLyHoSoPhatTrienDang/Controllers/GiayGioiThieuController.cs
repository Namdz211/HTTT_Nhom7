using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class GiayGioiThieuController(
    AppDbContext db,
    HoSoVaoDangService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CUY06", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index() => View(await service.DanhSachGiayGtAsync());

    [Quyen("CUY06", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        await NapDanhMucAsync();
        return View(new GIAYGT
        {
            SoGiayGT = $"GGT-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}",
            NgayLap = DateTime.Today,
            NgayCungHocTap = DateTime.Today.AddMonths(-14)
        });
    }

    [Quyen("CUY06", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(GIAYGT model)
    {
        if (!ModelState.IsValid)
        {
            await NapDanhMucAsync();
            return View(model);
        }
        try
        {
            await service.ThemGiayGtAsync(model);
            TempData["ThongBao"] = $"Đã lập giấy giới thiệu {model.SoGiayGT}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await NapDanhMucAsync();
            return View(model);
        }
    }

    [Quyen("CUY06", HanhDongQuyen.Xem)]
    public async Task<IActionResult> InHoSoDeNghi(string maHV)
    {
        var hv = await phamVi.KiemTraHocVienAsync(db, maHV);
        ViewBag.Don = await db.DONXIN.AsNoTracking().FirstOrDefaultAsync(d => d.MaHV == hv.MaHV);
        ViewBag.LyLich = await db.LYLICH.AsNoTracking().FirstOrDefaultAsync(l => l.MaHV == hv.MaHV);
        ViewBag.GiayGt = await db.GIAYGT.AsNoTracking().Where(g => g.MaHV == hv.MaHV).ToListAsync();
        return View(hv);
    }

    private async Task NapDanhMucAsync()
    {
        ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
        ViewBag.DangVien = await phamVi.LocDangVien(db.DANGVIEN.AsNoTracking())
            .Where(d => d.NgayChinhThuc != null)
            .OrderBy(d => d.MaDV).ToListAsync();
    }
}
