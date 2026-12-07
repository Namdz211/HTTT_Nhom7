using Microsoft.AspNetCore.Mvc;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class KeHoachThucTeController(
    AppDbContext db,
    KeHoachService service,
    PhamViService phamVi,
    ThamSoService thamSo) : Controller
{
    [Quyen("CBT11", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(string? maKH, string? namHoc, string? donVi)
    {
        ViewBag.MaKH = maKH;
        ViewBag.NamHoc = namHoc;
        ViewBag.DonVi = donVi;
        ViewBag.NgayTinh = thamSo.HomNay();
        ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
        ViewBag.SoSanhDonVi = await service.SoSanhTheoDonViAsync(string.IsNullOrWhiteSpace(namHoc) ? "2026-2027" : namHoc);
        return View(await service.TheoDoiLechKeHoachAsync(maKH, namHoc, donVi));
    }
}
