using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class KeHoachController(
    AppDbContext db,
    KeHoachService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CBT10", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(string? namHoc)
    {
        ViewBag.NamHoc = namHoc;
        return View(await service.DanhSachKeHoachAsync(namHoc));
    }

    [Quyen("CBT10", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao(string? donVi, string namHoc = "2026-2027")
    {
        var cacDonVi = await phamVi.DanhSachDonViAsync(db);
        var dvMacDinh = !string.IsNullOrWhiteSpace(donVi) ? donVi : cacDonVi.FirstOrDefault() ?? "Đại đội 1";

        var hvs = await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking())
            .Where(h => h.DonVi == dvMacDinh)
            .OrderBy(h => h.MaHV)
            .Take(20)
            .ToListAsync();

        var vm = new LapKeHoachViewModel
        {
            MaKH = $"KH-{DateTime.Today:yyMM}-{Random.Shared.Next(10, 99)}",
            NamHoc = namHoc,
            DonVi = dvMacDinh,
            ChiTiet = hvs.Select((h, idx) => new ChiTietKeHoachDong
            {
                Chon = idx < 5,
                MaHV = h.MaHV,
                HoTen = h.HoTen,
                MocBoiDuong = new DateTime(2026, 9, 15),
                MocNopHoSo = new DateTime(2026, 10, 1),
                MocThamTra = new DateTime(2026, 11, 1),
                MocXetKetNap = new DateTime(2026, 12, 15).AddDays(idx * 7),
                MocQuyetDinh = new DateTime(2027, 2, 1).AddDays(idx * 7)
            }).ToList()
        };

        ViewBag.CacDonVi = cacDonVi;
        return View(vm);
    }

    [Quyen("CBT10", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(LapKeHoachViewModel model, string? hanhDong)
    {
        if (hanhDong == "TaiDonVi")
            return RedirectToAction(nameof(Tao), new { donVi = model.DonVi, namHoc = model.NamHoc });

        if (!ModelState.IsValid)
        {
            ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
            return View(model);
        }

        try
        {
            var kh = new KEHOACHPTD
            {
                MaKH = model.MaKH.Trim(),
                NamHoc = model.NamHoc.Trim(),
                DonVi = model.DonVi.Trim(),
                ChiTieuNguon = model.ChiTieuNguon,
                ChiTieuKetNap = model.ChiTieuKetNap
            };
            var ct = model.ChiTiet.Where(c => c.Chon).Select(c => new CT_KEHOACHPTD
            {
                MaKH = kh.MaKH,
                MaHV = c.MaHV.Trim(),
                MocBoiDuong = c.MocBoiDuong,
                MocNopHoSo = c.MocNopHoSo,
                MocThamTra = c.MocThamTra,
                MocXetKetNap = c.MocXetKetNap,
                MocQuyetDinh = c.MocQuyetDinh
            }).ToList();

            await service.LapKeHoachAsync(kh, ct);
            TempData["ThongBao"] = $"Đã lập kế hoạch {kh.MaKH} với {ct.Count} học viên.";
            return RedirectToAction(nameof(ChiTiet), new { id = kh.MaKH });
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
            return View(model);
        }
    }

    [Quyen("CBT10", HanhDongQuyen.Xem)]
    public async Task<IActionResult> ChiTiet(string id)
    {
        try
        {
            var (kh, ct) = await service.LayChiTietAsync(id);
            ViewBag.KeHoach = kh;
            return View(ct);
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [Quyen("CBT10", HanhDongQuyen.Duyet)]
    [HttpPost]
    public async Task<IActionResult> Duyet(string id)
    {
        try
        {
            await service.DuyetKeHoachAsync(id);
            TempData["ThongBao"] = $"Đã duyệt khóa kế hoạch {id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(ChiTiet), new { id });
    }
}
