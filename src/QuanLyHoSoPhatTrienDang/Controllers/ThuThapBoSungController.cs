using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class ThuThapBoSungController(
    AppDbContext db,
    PhanTichIsrService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CBT14", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index() => View(await service.DanhSachThuThapAsync());

    [Quyen("CBT14", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao(long? maCB = null, string? maHV = null)
    {
        ViewBag.MaCB = maCB;
        ViewBag.MaHV = maHV;
        ViewBag.CanhBao = await db.CANHBAO.AsNoTracking()
            .Where(c => (c.TrangThai ?? 0) == 0 && (c.LoaiCB == "THIEU_HS" || c.LoaiCB == "LECH_KH"))
            .OrderByDescending(c => c.NgayPhatSinh).Take(30).ToListAsync();
        ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
        return View();
    }

    [Quyen("CBT14", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(long? maCB, string maHV, string noiDung, DateTime hanTraLoi)
    {
        try
        {
            await service.TaoYeuCauThuThapAsync(maCB, maHV, noiDung, hanTraLoi);
            TempData["ThongBao"] = $"Đã tạo yêu cầu thu thập bổ sung cho học viên {maHV}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
            return RedirectToAction(nameof(Tao), new { maCB, maHV });
        }
    }

    [Quyen("CBT14", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> GhiKetQua(long maYC, string ketQuaThuThap)
    {
        try
        {
            await service.GhiKetQuaThuThapAsync(maYC, ketQuaThuThap);
            TempData["ThongBao"] = $"Đã ghi kết quả thu thập cho yêu cầu #{maYC}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [Quyen("CBT14", HanhDongQuyen.Xem)]
    public async Task<IActionResult> InPhieu(long id)
    {
        var yc = await db.YEUCAUDIEUCHINH.AsNoTracking().FirstOrDefaultAsync(y => y.MaYC == id);
        if (yc == null) return NotFound();
        ViewBag.HocVien = await phamVi.KiemTraHocVienAsync(db, yc.MaHV);
        return View(yc);
    }
}
