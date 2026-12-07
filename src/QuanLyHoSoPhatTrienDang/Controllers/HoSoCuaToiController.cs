using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class HoSoCuaToiController(
    AppDbContext db,
    INguoiDungHienTai nguoiDung,
    TrangThaiHoSoService trangThaiSvc,
    HoSoVaoDangService hoSoSvc,
    YeuCauDieuChinhService yeuCauSvc) : Controller
{
    [Quyen("HVI01", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index()
    {
        var maHV = nguoiDung.MaHV?.Trim();
        if (string.IsNullOrWhiteSpace(maHV))
            return View("KhongLienKet");

        var hv = await db.HOCVIEN.AsNoTracking().FirstOrDefaultAsync(h => h.MaHV == maHV);
        if (hv == null) return NotFound();

        var ll = await db.LYLICH.AsNoTracking().FirstOrDefaultAsync(l => l.MaHV == maHV);
        var lyLichVm = ll != null ? await hoSoSvc.LayLyLichGiaiMaAsync(ll.SoLyLich, ghiNhatKyXem: false) : null;

        var vm = new HoSoCuaToiViewModel
        {
            HocVien = hv,
            KetQua = await db.KETQUAHTRL.AsNoTracking().Where(k => k.MaHV == maHV)
                .OrderByDescending(k => k.NamHoc).ThenByDescending(k => k.HocKy).ToListAsync(),
            GiayBoiDuong = await db.GIAYCNBD.AsNoTracking().FirstOrDefaultAsync(g => g.MaHV == maHV),
            DonXin = await db.DONXIN.AsNoTracking().FirstOrDefaultAsync(d => d.MaHV == maHV),
            LyLich = lyLichVm,
            DangVien = await db.DANGVIEN.AsNoTracking().FirstOrDefaultAsync(d => d.MaHV == maHV),
            YeuCau = await db.YEUCAUDIEUCHINH.AsNoTracking().Where(y => y.MaHV == maHV)
                .OrderByDescending(y => y.NgayTao).ToListAsync()
        };
        return View(vm);
    }

    [Quyen("HVI03", HanhDongQuyen.Xem)]
    public async Task<IActionResult> TienTrinh()
    {
        var maHV = nguoiDung.MaHV?.Trim();
        if (string.IsNullOrWhiteSpace(maHV))
            return View("KhongLienKet");

        ViewBag.HocVien = await db.HOCVIEN.AsNoTracking().FirstOrDefaultAsync(h => h.MaHV == maHV);
        return View(await trangThaiSvc.ComputeTrangThaiHoSoAsync(maHV));
    }

    [Quyen("HVI02", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> GuiYeuCau()
    {
        var maHV = nguoiDung.MaHV?.Trim();
        if (string.IsNullOrWhiteSpace(maHV))
            return View("KhongLienKet");

        ViewBag.LichSu = await db.YEUCAUDIEUCHINH.AsNoTracking()
            .Where(y => y.MaHV == maHV).OrderByDescending(y => y.NgayTao).ToListAsync();
        return View(new GuiYeuCauDieuChinhViewModel { MaHV = maHV, BangDuLieu = "HOCVIEN", MaBanGhi = maHV });
    }

    [Quyen("HVI02", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> GuiYeuCau(GuiYeuCauDieuChinhViewModel model)
    {
        var maHV = nguoiDung.MaHV?.Trim();
        if (string.IsNullOrWhiteSpace(maHV)) return Forbid();
        model.MaHV = maHV;

        if (!ModelState.IsValid)
        {
            ViewBag.LichSu = await db.YEUCAUDIEUCHINH.AsNoTracking()
                .Where(y => y.MaHV == maHV).OrderByDescending(y => y.NgayTao).ToListAsync();
            return View(model);
        }

        try
        {
            await yeuCauSvc.GuiYeuCauAsync(maHV, model.BangDuLieu, model.MaBanGhi, model.TruongDuLieu, model.NoiDungDeNghi, "HocVien");
            TempData["ThongBao"] = "Đã gửi yêu cầu điều chỉnh dữ liệu tới cán bộ phụ trách.";
            return RedirectToAction(nameof(GuiYeuCau));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.LichSu = await db.YEUCAUDIEUCHINH.AsNoTracking()
                .Where(y => y.MaHV == maHV).OrderByDescending(y => y.NgayTao).ToListAsync();
            return View(model);
        }
    }
}
