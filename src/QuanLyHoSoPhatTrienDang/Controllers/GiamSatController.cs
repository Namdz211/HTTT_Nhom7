using Microsoft.AspNetCore.Mvc;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class GiamSatController(GiamSatService service) : Controller
{
    [Quyen("QTR06", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(string? nguon, byte? tuDiem)
    {
        ViewBag.Nguon = nguon;
        ViewBag.TuDiem = tuDiem;
        return View(await service.DanhSachSuKienAsync(nguon, tuDiem));
    }

    [Quyen("QTR06", HanhDongQuyen.Xem)]
    [HttpPost]
    public async Task<IActionResult> QuetNgay()
    {
        var moi = await service.QuetSuKienGiamSatAsync();
        TempData["ThongBao"] = moi.Count > 0
            ? $"Phát hiện {moi.Count} sự kiện giám sát mới."
            : "Quét giám sát hoàn tất: không phát hiện sự kiện bất thường mới.";
        return RedirectToAction(nameof(Index));
    }
}
