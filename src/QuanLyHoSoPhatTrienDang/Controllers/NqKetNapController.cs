using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class NqKetNapController(
    AppDbContext db,
    KetNapService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CUY08", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index() => View(await service.DanhSachNqKetNapAsync());

    [Quyen("CUY08", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
        return View(new NQKETNAP
        {
            SoNQ = $"NQKN-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}",
            NgayHop = DateTime.Today,
            TongSoDV = 12,
            SoCoMat = 12,
            SoTanThanh = 11
        });
    }

    [Quyen("CUY08", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(NQKETNAP model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
            return View(model);
        }
        try
        {
            await service.ThemNqKetNapAsync(model);
            TempData["ThongBao"] = $"Đã lưu nghị quyết chi bộ đề nghị kết nạp {model.SoNQ}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.HocVien = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).OrderBy(h => h.MaHV).Take(200).ToListAsync();
            return View(model);
        }
    }

    [Quyen("CBT04", HanhDongQuyen.Sua)]
    [HttpGet]
    public async Task<IActionResult> ThamDinh(string id)
    {
        var nq = await db.NQKETNAP.AsNoTracking().FirstOrDefaultAsync(n => n.SoNQ == id.Trim());
        if (nq == null) return NotFound();
        var hv = await phamVi.KiemTraHocVienAsync(db, nq.MaHV);
        return View(new ThamDinhKetNapViewModel
        {
            SoNQ = nq.SoNQ,
            MaHV = hv.MaHV,
            HoTenHV = hv.HoTen,
            TyLeTanThanh = nq.TyLeTanThanh,
            SoPhienBan = nq.SoPhienBan,
            KetQuaThamDinh = nq.KetQuaThamDinh ?? "Đạt",
            DuDieuKien = await service.KiemTraDuHoSoKetNapAsync(hv.MaHV)
        });
    }

    [Quyen("CBT04", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> ThamDinh(ThamDinhKetNapViewModel model)
    {
        try
        {
            await service.ThamDinhHoSoAsync(model.SoNQ, model.KetQuaThamDinh, model.SoPhienBan);
            TempData["ThongBao"] = $"Đã ghi kết quả thẩm định nghị quyết {model.SoNQ}: {model.KetQuaThamDinh}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [Quyen("CUY09", HanhDongQuyen.Sua)]
    [HttpGet]
    public async Task<IActionResult> LeKetNap(string id)
    {
        var nq = await db.NQKETNAP.AsNoTracking().FirstOrDefaultAsync(n => n.SoNQ == id.Trim());
        if (nq == null) return NotFound();
        var hv = await phamVi.KiemTraHocVienAsync(db, nq.MaHV);
        ViewBag.DangVien = await phamVi.LocDangVien(db.DANGVIEN.AsNoTracking())
            .Where(d => d.NgayChinhThuc != null).OrderBy(d => d.MaDV).ToListAsync();
        return View(new LeKetNapViewModel
        {
            SoNQ = nq.SoNQ,
            MaHV = hv.MaHV,
            HoTenHV = hv.HoTen,
            SoPhienBan = nq.SoPhienBan,
            NgayLeKetNap = nq.NgayLeKetNap ?? DateTime.Today,
            MaDVGiupDo = nq.MaDVGiupDo ?? ""
        });
    }

    [Quyen("CUY09", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> LeKetNap(LeKetNapViewModel model)
    {
        try
        {
            var dv = await service.GhiNhanLeKetNapAsync(model.SoNQ, model.NgayLeKetNap, model.MaDVGiupDo, model.SoPhienBan);
            TempData["ThongBao"] = $"Đã ghi nhận lễ kết nạp và tạo đảng viên dự bị {dv.MaDV} ({dv.HoTen}).";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.DangVien = await phamVi.LocDangVien(db.DANGVIEN.AsNoTracking())
                .Where(d => d.NgayChinhThuc != null).OrderBy(d => d.MaDV).ToListAsync();
            return View(model);
        }
    }

    [Quyen("CUY08", HanhDongQuyen.Duyet)]
    [HttpPost]
    public async Task<IActionResult> Duyet(string id, int soPhienBan)
    {
        try
        {
            await service.DuyetKhoaNqKetNapAsync(id, soPhienBan);
            TempData["ThongBao"] = $"Đã duyệt khóa nghị quyết {id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}
