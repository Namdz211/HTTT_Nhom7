using Microsoft.AspNetCore.Mvc;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class PhanTichController(PhanTichIsrService service) : Controller
{
    [Quyen("CBT13", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(string namHoc = "2025-2026")
    {
        return View(await service.PhanTichNguonAsync(namHoc));
    }
}
