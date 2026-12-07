using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class NqDangUyKnController(
    AppDbContext db,
    KetNapService service,
    TepQuetService tepQuet,
    PhamViService phamVi) : Controller
{
    [Quyen("CBT05", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index()
    {
        ViewBag.TepQuet = tepQuet;
        return View(await service.DanhSachNqDangUyAsync());
    }

    [Quyen("CBT05", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        await NapNqChiBoAsync();
        return View(new NQDANGUYKN
        {
            SoNQDU = $"NQDU-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}",
            NgayHop = DateTime.Today,
            TongSoCapUy = 9,
            SoCoMat = 9,
            SoTanThanh = 9
        });
    }

    [Quyen("CBT05", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(NQDANGUYKN model, IFormFile? tepQuetFile)
    {
        if (!ModelState.IsValid)
        {
            await NapNqChiBoAsync();
            return View(model);
        }
        try
        {
            if (tepQuetFile != null && tepQuetFile.Length > 0)
                await tepQuet.LuuTepAsync(tepQuetFile, "NQDANGUYKN", model.SoNQDU);

            await service.ThemNqDangUyAsync(model);
            TempData["ThongBao"] = $"Đã ghi nhận nghị quyết Đảng ủy {model.SoNQDU}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await NapNqChiBoAsync();
            return View(model);
        }
    }

    [Quyen("CBT06", HanhDongQuyen.Sua)]
    [HttpGet]
    public async Task<IActionResult> QuyetDinh(string id)
    {
        var du = await db.NQDANGUYKN.AsNoTracking().FirstOrDefaultAsync(x => x.SoNQDU == id.Trim());
        if (du == null) return NotFound();
        var nqCb = await db.NQKETNAP.AsNoTracking().FirstAsync(n => n.SoNQ == du.SoNQ);
        var hv = await phamVi.KiemTraHocVienAsync(db, nqCb.MaHV);

        return View(new QuyetDinhKetNapViewModel
        {
            SoNQDU = du.SoNQDU,
            SoNQ = du.SoNQ,
            MaHV = hv.MaHV,
            HoTenHV = hv.HoTen,
            SoPhienBan = du.SoPhienBan,
            SoQDKetNap = du.SoQDKetNap ?? $"QDK-{DateTime.Today:yyMM}-{Random.Shared.Next(100, 999)}",
            NgayQDKetNap = du.NgayQDKetNap ?? DateTime.Today
        });
    }

    [Quyen("CBT06", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> QuyetDinh(QuyetDinhKetNapViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var canhBao = await service.GhiQuyetDinhKetNapAsync(
                model.SoNQDU, model.SoQDKetNap, model.NgayQDKetNap, model.SoPhienBan);
            TempData["ThongBao"] = $"Đã ghi quyết định kết nạp {model.SoQDKetNap} và khóa nghị quyết {model.SoNQDU}.";
            if (!string.IsNullOrEmpty(canhBao)) TempData["Loi"] = canhBao;
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [Quyen("CBT05", HanhDongQuyen.Xem)]
    public IActionResult TaiTep(string id)
    {
        var path = tepQuet.TimTep("NQDANGUYKN", id);
        if (path == null) return NotFound();
        return PhysicalFile(path, "application/octet-stream", Path.GetFileName(path));
    }

    private async Task NapNqChiBoAsync()
    {
        var hvQuery = phamVi.LocHocVien(db.HOCVIEN.AsNoTracking());
        ViewBag.NqChiBo = await (from n in db.NQKETNAP.AsNoTracking()
                                 join h in hvQuery on n.MaHV equals h.MaHV
                                 where n.KetQuaThamDinh == "Đạt"
                                 select new { n.SoNQ, n.MaHV, h.HoTen }).ToListAsync();
    }
}
