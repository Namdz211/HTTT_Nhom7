using Microsoft.AspNetCore.Mvc;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class BoiDuongController(
    AppDbContext db,
    BoiDuongService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CBQ04", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(string? tuKhoa, string? donVi)
    {
        ViewBag.TuKhoa = tuKhoa;
        ViewBag.DonVi = donVi;
        ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
        var ds = await service.DanhSachAsync(tuKhoa, donVi);
        return View(ds);
    }

    [Quyen("CBQ04", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        ViewBag.UngVien = await service.HocVienChuaCoGiayTrongNguonDaDuyetAsync();
        return View(new GIAYCNBD
        {
            SoGiayCN = $"CNBD-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}",
            NgayCap = DateTime.Today,
            TuNgay = DateTime.Today.AddDays(-14),
            DenNgay = DateTime.Today.AddDays(-7),
            XepLoai = "Giỏi",
            CoQuanCap = "Trung tâm Bồi dưỡng chính trị Học viện"
        });
    }

    [Quyen("CBQ04", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(GIAYCNBD model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.UngVien = await service.HocVienChuaCoGiayTrongNguonDaDuyetAsync();
            return View(model);
        }

        try
        {
            await service.ThemAsync(model);
            TempData["ThongBao"] = $"Đã cấp giấy chứng nhận bồi dưỡng {model.SoGiayCN} cho {model.MaHV}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.UngVien = await service.HocVienChuaCoGiayTrongNguonDaDuyetAsync();
            return View(model);
        }
    }

    [Quyen("CBQ04", HanhDongQuyen.Sua)]
    [HttpGet]
    public async Task<IActionResult> Sua(string id)
    {
        try
        {
            var g = await service.LayTheoSoAsync(id);
            return View(g);
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [Quyen("CBQ04", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> Sua(GIAYCNBD model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            await service.SuaAsync(model);
            TempData["ThongBao"] = $"Đã cập nhật giấy chứng nhận {model.SoGiayCN}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [Quyen("CBQ04", HanhDongQuyen.Duyet)]
    [HttpPost]
    public async Task<IActionResult> Duyet(string id, int soPhienBan)
    {
        try
        {
            await service.DuyetKhoaAsync(id, soPhienBan);
            TempData["ThongBao"] = $"Đã duyệt và khóa giấy chứng nhận {id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [Quyen("CBQ04", HanhDongQuyen.Xem)]
    public async Task<IActionResult> InDanhSachDangKy()
    {
        var ds = await service.HocVienChuaCoGiayTrongNguonDaDuyetAsync();
        return View(ds);
    }
}
