using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class BanNhanXetController(
    AppDbContext db,
    ChinhThucService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CUY11", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index() => View(await service.DanhSachBanNhanXetAsync());

    [Quyen("CUY11", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        await NapDanhMucAsync();
        return View(new BANNHANXET
        {
            SoBanNX = $"BNX-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}",
            NgayLap = DateTime.Today,
            YKienDeNghi = "Đề nghị chi bộ xét công nhận đảng viên chính thức"
        });
    }

    [Quyen("CUY11", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(BANNHANXET model)
    {
        if (!ModelState.IsValid) { await NapDanhMucAsync(); return View(model); }
        try
        {
            await service.ThemBanNhanXetAsync(model);
            TempData["ThongBao"] = $"Đã lưu bản nhận xét {model.SoBanNX}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await NapDanhMucAsync();
            return View(model);
        }
    }

    [Quyen("CUY11", HanhDongQuyen.Duyet)]
    [HttpPost]
    public async Task<IActionResult> Duyet(string id, int soPhienBan)
    {
        try
        {
            await service.DuyetBanNhanXetAsync(id, soPhienBan);
            TempData["ThongBao"] = $"Đã duyệt khóa bản nhận xét {id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    private async Task NapDanhMucAsync()
    {
        ViewBag.DuBi = await phamVi.LocDangVien(db.DANGVIEN.AsNoTracking())
            .Where(d => d.MaHV != null && d.NgayChinhThuc == null).OrderBy(d => d.MaHV).ToListAsync();
        ViewBag.ChinhThuc = await phamVi.LocDangVien(db.DANGVIEN.AsNoTracking())
            .Where(d => d.NgayChinhThuc != null).OrderBy(d => d.MaDV).ToListAsync();
    }
}
