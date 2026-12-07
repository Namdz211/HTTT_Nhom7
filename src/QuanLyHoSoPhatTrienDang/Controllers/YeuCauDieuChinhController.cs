using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class YeuCauDieuChinhController(
    AppDbContext db,
    YeuCauDieuChinhService service,
    PhamViService phamVi) : Controller
{
    [Quyen("DC01", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(byte? trangThai)
    {
        ViewBag.TrangThai = trangThai;
        return View(await service.DanhSachAsync(trangThai));
    }

    [Quyen("DC01", HanhDongQuyen.Sua)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
        return View(new GuiYeuCauDieuChinhViewModel());
    }

    [Quyen("DC01", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> Tao(GuiYeuCauDieuChinhViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
            return View(model);
        }
        try
        {
            await service.GuiYeuCauAsync(model.MaHV, model.BangDuLieu, model.MaBanGhi, model.TruongDuLieu, model.NoiDungDeNghi, "CanBo");
            TempData["ThongBao"] = "Đã lập yêu cầu điều chỉnh dữ liệu.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
            return View(model);
        }
    }

    [Quyen("DC01", HanhDongQuyen.Duyet)]
    [HttpGet]
    public async Task<IActionResult> XuLy(long id)
    {
        try { return View(await service.LayAsync(id)); }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [Quyen("DC01", HanhDongQuyen.Duyet)]
    [HttpPost]
    public async Task<IActionResult> DongY(long maYC, string giaTriMoi)
    {
        try
        {
            await service.DongYVaCapNhatAsync(maYC, giaTriMoi);
            TempData["ThongBao"] = $"Đã duyệt đồng ý yêu cầu #{maYC}, mở khóa tạm và cập nhật lại toàn vẹn dữ liệu.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
            return RedirectToAction(nameof(XuLy), new { id = maYC });
        }
    }

    [Quyen("DC01", HanhDongQuyen.Duyet)]
    [HttpPost]
    public async Task<IActionResult> TuChoi(long maYC, string lyDoTuChoi)
    {
        try
        {
            await service.TuChoiAsync(maYC, lyDoTuChoi);
            TempData["ThongBao"] = $"Đã từ chối yêu cầu #{maYC}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
            return RedirectToAction(nameof(XuLy), new { id = maYC });
        }
    }
}
