using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class DonXinController(
    AppDbContext db,
    HoSoVaoDangService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CUY03", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(string? tuKhoa)
    {
        ViewBag.TuKhoa = tuKhoa;
        return View(await service.DanhSachDonXinAsync(tuKhoa));
    }

    [Quyen("CUY03", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        await NapHocVienAsync();
        return View(new DONXIN
        {
            SoDon = $"DON-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}",
            NgayLamDon = DateTime.Today,
            NgayTiepNhan = DateTime.Today,
            CoBanSaoCCCD = true,
            CoBanSaoKhaiSinh = true,
            CoPhieuTTDauVao = true
        });
    }

    [Quyen("CUY03", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(DONXIN model)
    {
        if (!ModelState.IsValid)
        {
            await NapHocVienAsync();
            return View(model);
        }

        try
        {
            var canhBao = await service.ThemDonXinAsync(model);
            TempData["ThongBao"] = $"Đã tiếp nhận đơn {model.SoDon}.";
            if (!string.IsNullOrEmpty(canhBao)) TempData["Loi"] = canhBao;
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await NapHocVienAsync();
            return View(model);
        }
    }

    [Quyen("CUY03", HanhDongQuyen.Sua)]
    [HttpGet]
    public async Task<IActionResult> Sua(string id)
    {
        try { return View(await service.LayDonXinAsync(id)); }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [Quyen("CUY03", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> Sua(DONXIN model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            await service.SuaDonXinAsync(model);
            TempData["ThongBao"] = $"Đã cập nhật đơn {model.SoDon}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [Quyen("CUY03", HanhDongQuyen.Duyet)]
    [HttpPost]
    public async Task<IActionResult> Duyet(string id, int soPhienBan)
    {
        try
        {
            await service.DuyetDonXinAsync(id, soPhienBan);
            TempData["ThongBao"] = $"Đã duyệt và khóa đơn {id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    private async Task NapHocVienAsync()
    {
        var coGiay = db.GIAYCNBD.AsNoTracking().Select(g => g.MaHV);
        ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking())
            .Where(h => coGiay.Contains(h.MaHV))
            .OrderBy(h => h.MaHV).ToListAsync();
    }
}
