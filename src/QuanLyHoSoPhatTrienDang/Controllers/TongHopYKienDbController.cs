using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class TongHopYKienDbController(
    AppDbContext db,
    ChinhThucService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CUY12", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index() => View(await service.DanhSachTongHopDbAsync());

    [Quyen("CUY12", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        await NapDuBiAsync();
        return View(new TONGHOPYKIENDB
        {
            SoBanTHDB = $"THDB-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}",
            NgayTongHop = DateTime.Today,
            ToChucDoanThe = "Chi đoàn / Chi hội",
            SoThamGia = 20,
            SoTanThanh = 20
        });
    }

    [Quyen("CUY12", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(TONGHOPYKIENDB model)
    {
        if (!ModelState.IsValid) { await NapDuBiAsync(); return View(model); }
        try
        {
            await service.ThemTongHopDbAsync(model);
            TempData["ThongBao"] = $"Đã lưu bản tổng hợp ý kiến dự bị {model.SoBanTHDB}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await NapDuBiAsync();
            return View(model);
        }
    }

    [Quyen("CUY12", HanhDongQuyen.Duyet)]
    [HttpPost]
    public async Task<IActionResult> Duyet(string id, int soPhienBan)
    {
        try
        {
            await service.DuyetTongHopDbAsync(id, soPhienBan);
            TempData["ThongBao"] = $"Đã duyệt khóa {id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    private async Task NapDuBiAsync()
    {
        ViewBag.DuBi = await phamVi.LocDangVien(db.DANGVIEN.AsNoTracking())
            .Where(d => d.MaHV != null && d.NgayChinhThuc == null).OrderBy(d => d.MaHV).ToListAsync();
    }
}
