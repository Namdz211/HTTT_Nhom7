using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class BanTuKiemDiemController(
    AppDbContext db,
    ChinhThucService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CUY10", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index() => View(await service.DanhSachBanTuKdAsync());

    [Quyen("CUY10", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        await NapDuBiAsync();
        return View(new BANTUKD
        {
            SoBanKD = $"BKD-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}",
            NgayViet = DateTime.Today,
            TuDanhGia = "Đủ tư cách đảng viên chính thức"
        });
    }

    [Quyen("CUY10", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(BANTUKD model)
    {
        if (!ModelState.IsValid) { await NapDuBiAsync(); return View(model); }
        try
        {
            await service.ThemBanTuKdAsync(model);
            TempData["ThongBao"] = $"Đã tiếp nhận bản tự kiểm điểm {model.SoBanKD}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await NapDuBiAsync();
            return View(model);
        }
    }

    [Quyen("CUY10", HanhDongQuyen.Duyet)]
    [HttpPost]
    public async Task<IActionResult> Duyet(string id, int soPhienBan)
    {
        try
        {
            await service.DuyetBanTuKdAsync(id, soPhienBan);
            TempData["ThongBao"] = $"Đã duyệt khóa bản tự kiểm điểm {id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    private async Task NapDuBiAsync()
    {
        ViewBag.DuBi = await phamVi.LocDangVien(db.DANGVIEN.AsNoTracking())
            .Where(d => d.MaHV != null && d.NgayChinhThuc == null)
            .OrderBy(d => d.MaHV).ToListAsync();
    }
}
