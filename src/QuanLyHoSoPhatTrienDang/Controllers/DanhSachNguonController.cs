using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class DanhSachNguonController(
    AppDbContext db,
    DeXuatNguonService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CBQ03", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(string? namHoc, string? donVi)
    {
        ViewBag.NamHoc = namHoc;
        ViewBag.DonVi = donVi;
        ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
        var ds = await service.DanhSachTheoPhamViAsync(namHoc, donVi);
        return View(ds);
    }

    [Quyen("CBQ03", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao(string? namHoc, string? donVi, string? maTC)
    {
        var cacDonVi = await phamVi.DanhSachDonViAsync(db);
        var cacTieuChi = await db.TIEUCHIXET.AsNoTracking().OrderByDescending(t => t.NamHoc).ToListAsync();

        var dvMacDinh = !string.IsNullOrWhiteSpace(donVi) ? donVi : cacDonVi.FirstOrDefault() ?? "Đại đội 1";
        var nhMacDinh = !string.IsNullOrWhiteSpace(namHoc) ? namHoc : "2025-2026";
        var tcMacDinh = !string.IsNullOrWhiteSpace(maTC)
            ? maTC
            : cacTieuChi.FirstOrDefault(t => t.NamHoc == nhMacDinh)?.MaTC ?? cacTieuChi.FirstOrDefault()?.MaTC ?? "";

        var vm = new LapDanhSachNguonViewModel
        {
            SoDS = $"DSN-{DateTime.Today:yyMMdd}-{Random.Shared.Next(100, 999)}",
            NgayLap = DateTime.Today,
            NamHoc = nhMacDinh,
            DotXet = 1,
            DonVi = dvMacDinh,
            MaTC = tcMacDinh
        };

        if (!string.IsNullOrWhiteSpace(tcMacDinh))
        {
            try
            {
                vm.UngVien = await service.DeXuatUngVienAsync(nhMacDinh, dvMacDinh, tcMacDinh);
            }
            catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        ViewBag.CacDonVi = cacDonVi;
        ViewBag.CacTieuChi = cacTieuChi;
        return View(vm);
    }

    [Quyen("CBQ03", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(LapDanhSachNguonViewModel model, string? hanhDong)
    {
        if (hanhDong == "Loc")
        {
            return RedirectToAction(nameof(Tao), new { namHoc = model.NamHoc, donVi = model.DonVi, maTC = model.MaTC });
        }

        if (!ModelState.IsValid)
        {
            ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
            ViewBag.CacTieuChi = await db.TIEUCHIXET.AsNoTracking().OrderByDescending(t => t.NamHoc).ToListAsync();
            return View(model);
        }

        try
        {
            var daChon = model.UngVien.Where(u => u.Chon).Select(u => new CT_DSNGUON
            {
                SoDS = model.SoDS.Trim(),
                MaHV = u.MaHV.Trim(),
                DanhGia = u.DanhGia?.Trim(),
                DeXuat = u.DeXuat?.Trim()
            }).ToList();

            var ds = new DSNGUON
            {
                SoDS = model.SoDS.Trim(),
                NgayLap = model.NgayLap,
                NamHoc = model.NamHoc.Trim(),
                DotXet = model.DotXet,
                DonVi = model.DonVi.Trim()
            };

            await service.LapDanhSachAsync(ds, daChon);
            TempData["ThongBao"] = $"Đã lập danh sách nguồn {ds.SoDS} gồm {daChon.Count} học viên.";
            return RedirectToAction(nameof(ChiTiet), new { id = ds.SoDS });
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
            ViewBag.CacTieuChi = await db.TIEUCHIXET.AsNoTracking().OrderByDescending(t => t.NamHoc).ToListAsync();
            return View(model);
        }
    }

    [Quyen("CBQ03", HanhDongQuyen.Xem)]
    public async Task<IActionResult> ChiTiet(string id)
    {
        try
        {
            var (ds, ct) = await service.LayChiTietAsync(id);
            ViewBag.DanhSach = ds;
            return View(ct);
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [Quyen("CBQ03", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> CapNhatChiTiet(string soDS, int soPhienBan, List<CT_DSNGUON> chiTiet)
    {
        try
        {
            await service.CapNhatYKienChiTietAsync(soDS, soPhienBan, chiTiet);
            TempData["ThongBao"] = $"Đã cập nhật đánh giá chi tiết danh sách {soDS}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
        }
        return RedirectToAction(nameof(ChiTiet), new { id = soDS });
    }

    [Quyen("CUY02", HanhDongQuyen.Duyet)]
    [HttpGet]
    public async Task<IActionResult> XetThongQua(string id)
    {
        try
        {
            var (ds, ct) = await service.LayChiTietAsync(id);
            if (ds.TrangThaiDuyet == TrangThaiDuyet.DaDuyet)
            {
                TempData["Loi"] = "Danh sách nguồn này đã được xét thông qua và khóa.";
                return RedirectToAction(nameof(ChiTiet), new { id });
            }
            ViewBag.ChiTiet = ct;
            return View(new XetThongQuaNguonViewModel
            {
                SoDS = ds.SoDS,
                DonVi = ds.DonVi,
                NamHoc = ds.NamHoc,
                DotXet = ds.DotXet,
                SoPhienBan = ds.SoPhienBan
            });
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [Quyen("CUY02", HanhDongQuyen.Duyet)]
    [HttpPost]
    public async Task<IActionResult> XetThongQua(XetThongQuaNguonViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var (_, ct) = await service.LayChiTietAsync(model.SoDS);
            ViewBag.ChiTiet = ct;
            return View(model);
        }

        try
        {
            await service.XetThongQuaAsync(model.SoDS, model.YKienChiBo, model.NgayThongQua, model.SoPhienBan);
            TempData["ThongBao"] = $"Chi bộ đã thông qua và khóa danh sách nguồn {model.SoDS}.";
            return RedirectToAction(nameof(ChiTiet), new { id = model.SoDS });
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            var (_, ct) = await service.LayChiTietAsync(model.SoDS);
            ViewBag.ChiTiet = ct;
            return View(model);
        }
    }

    [Quyen("CBQ03", HanhDongQuyen.Xoa)]
    [HttpPost]
    public async Task<IActionResult> Xoa(string id)
    {
        try
        {
            await service.XoaDanhSachAsync(id);
            TempData["ThongBao"] = $"Đã xóa danh sách nguồn {id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [Quyen("CBQ03", HanhDongQuyen.Xem)]
    public async Task<IActionResult> InThongBao(string id)
    {
        var (ds, ct) = await service.LayChiTietAsync(id);
        ViewBag.DanhSach = ds;
        return View(ct);
    }
}
