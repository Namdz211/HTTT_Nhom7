using Microsoft.AspNetCore.Mvc;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class BaoCaoController(BaoCaoService service) : Controller
{
    [Quyen("CBT09", HanhDongQuyen.Xem)]
    [HttpGet]
    public async Task<IActionResult> Index(string namHoc = "2025-2026", string? yKien = null)
    {
        var vm = new BaoCaoTongHopViewModel
        {
            NamHoc = namHoc,
            YKienBaoCao = yKien,
            TheoDonVi = await service.TongHopTheoDonViAsync(namHoc),
            HoSoTon = await service.ThongKeHoSoTonAsync()
        };
        return View(vm);
    }

    [Quyen("CBT09", HanhDongQuyen.Xem)]
    [HttpPost]
    public async Task<IActionResult> InBaoCao(string namHoc, string? yKienBaoCao)
    {
        var vm = new BaoCaoTongHopViewModel
        {
            NamHoc = namHoc,
            YKienBaoCao = yKienBaoCao,
            TheoDonVi = await service.TongHopTheoDonViAsync(namHoc),
            HoSoTon = await service.ThongKeHoSoTonAsync()
        };
        return View(vm);
    }

    [Quyen("CBT09", HanhDongQuyen.Xem)]
    [HttpGet]
    public async Task<IActionResult> XuatCsvGiaDanh(string namHoc = "2025-2026")
    {
        var bytes = await service.XuatCsvGiaDanhAsync(namHoc);
        return File(bytes, "text/csv; charset=utf-8", $"BaoCaoGiaDanh_{namHoc}.csv");
    }
}
