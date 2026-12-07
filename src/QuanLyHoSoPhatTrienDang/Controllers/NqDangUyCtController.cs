using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class NqDangUyCtController(
    AppDbContext db,
    ChinhThucService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CBT07", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index() => View(await service.DanhSachNqDangUyCtAsync());

    [Quyen("CBT07", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        await NapNqChinhThucAsync();
        return View(new NQDANGUYCT
        {
            SoNQDUCT = $"NQDUCT-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}",
            NgayHop = DateTime.Today,
            TongSoCapUy = 9,
            SoCoMat = 9,
            SoTanThanh = 9,
            KetQuaThamDinh = "Đạt"
        });
    }

    [Quyen("CBT07", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(NQDANGUYCT model)
    {
        if (!ModelState.IsValid) { await NapNqChinhThucAsync(); return View(model); }
        try
        {
            await service.ThemNqDangUyCtAsync(model);
            TempData["ThongBao"] = $"Đã lưu nghị quyết Đảng ủy {model.SoNQDUCT}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await NapNqChinhThucAsync();
            return View(model);
        }
    }

    [Quyen("CBT08", HanhDongQuyen.Sua)]
    [HttpGet]
    public async Task<IActionResult> QuyetDinh(string id)
    {
        var du = await db.NQDANGUYCT.AsNoTracking().FirstOrDefaultAsync(x => x.SoNQDUCT == id.Trim());
        if (du == null) return NotFound();
        var ct = await db.NQCHINHTHUC.AsNoTracking().FirstAsync(c => c.SoNQCT == du.SoNQCT);
        var kn = await db.NQKETNAP.AsNoTracking().FirstAsync(k => k.SoNQ == ct.SoNQ);
        var hv = await phamVi.KiemTraHocVienAsync(db, kn.MaHV);

        return View(new QuyetDinhChinhThucViewModel
        {
            SoNQDUCT = du.SoNQDUCT,
            SoNQCT = du.SoNQCT,
            MaHV = hv.MaHV,
            HoTenHV = hv.HoTen,
            SoPhienBan = du.SoPhienBan,
            SoQDChinhThuc = du.SoQDChinhThuc ?? $"QDCT-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}",
            NgayQDChinhThuc = du.NgayQDChinhThuc ?? DateTime.Today
        });
    }

    [Quyen("CBT08", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> QuyetDinh(QuyetDinhChinhThucViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var canhBao = await service.GhiQuyetDinhCongNhanAsync(
                model.SoNQDUCT, model.SoQDChinhThuc, model.NgayQDChinhThuc, model.SoPhienBan);
            TempData["ThongBao"] = $"Đã công nhận đảng viên chính thức ({model.SoQDChinhThuc}) và khóa hồ sơ.";
            if (!string.IsNullOrEmpty(canhBao)) TempData["Loi"] = canhBao;
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    private async Task NapNqChinhThucAsync()
    {
        var hvQuery = phamVi.LocHocVien(db.HOCVIEN.AsNoTracking());
        var daCoDu = db.NQDANGUYCT.AsNoTracking().Select(d => d.SoNQCT);
        ViewBag.NqCt = await (from ct in db.NQCHINHTHUC.AsNoTracking()
                              join kn in db.NQKETNAP.AsNoTracking() on ct.SoNQ equals kn.SoNQ
                              join h in hvQuery on kn.MaHV equals h.MaHV
                              where !daCoDu.Contains(ct.SoNQCT)
                              select new { ct.SoNQCT, kn.MaHV, h.HoTen }).ToListAsync();
    }
}
