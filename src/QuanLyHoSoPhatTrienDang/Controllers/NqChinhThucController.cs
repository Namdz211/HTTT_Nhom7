using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class NqChinhThucController(
    AppDbContext db,
    ChinhThucService service,
    TepQuetService tepQuet,
    PhamViService phamVi) : Controller
{
    [Quyen("CUY13", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index()
    {
        ViewBag.TepQuet = tepQuet;
        return View(await service.DanhSachNqChinhThucAsync());
    }

    [Quyen("CUY13", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        await NapNqKetNapAsync();
        return View(new NQCHINHTHUC
        {
            SoNQCT = $"NQCT-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}",
            NgayHop = DateTime.Today,
            TongSoDV = 12,
            SoCoMat = 12,
            SoTanThanh = 11
        });
    }

    [Quyen("CUY13", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(NQCHINHTHUC model, IFormFile? tepQuetFile)
    {
        if (!ModelState.IsValid) { await NapNqKetNapAsync(); return View(model); }
        try
        {
            if (tepQuetFile != null && tepQuetFile.Length > 0)
                await tepQuet.LuuTepAsync(tepQuetFile, "NQCHINHTHUC", model.SoNQCT);

            var canhBao = await service.ThemNqChinhThucAsync(model);
            TempData["ThongBao"] = $"Đã lưu nghị quyết công nhận chính thức {model.SoNQCT}.";
            if (!string.IsNullOrEmpty(canhBao)) TempData["Loi"] = canhBao;
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await NapNqKetNapAsync();
            return View(model);
        }
    }

    [Quyen("CUY13", HanhDongQuyen.Duyet)]
    [HttpPost]
    public async Task<IActionResult> Duyet(string id, int soPhienBan)
    {
        try
        {
            await service.DuyetNqChinhThucAsync(id, soPhienBan);
            TempData["ThongBao"] = $"Đã duyệt khóa {id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [Quyen("CUY13", HanhDongQuyen.Xem)]
    public IActionResult TaiTep(string id)
    {
        var path = tepQuet.TimTep("NQCHINHTHUC", id);
        return path == null ? NotFound() : PhysicalFile(path, "application/octet-stream", Path.GetFileName(path));
    }

    private async Task NapNqKetNapAsync()
    {
        var hvQuery = phamVi.LocHocVien(db.HOCVIEN.AsNoTracking());
        var daCoCt = db.NQCHINHTHUC.AsNoTracking().Select(c => c.SoNQ);
        ViewBag.NqKetNap = await (from n in db.NQKETNAP.AsNoTracking()
                                  join h in hvQuery on n.MaHV equals h.MaHV
                                  where n.NgayLeKetNap != null && !daCoCt.Contains(n.SoNQ)
                                  select new { n.SoNQ, n.MaHV, h.HoTen }).ToListAsync();
    }
}
