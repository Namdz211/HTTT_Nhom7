using System.Text;
using Microsoft.AspNetCore.Mvc;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class KetQuaHocTapController(
    AppDbContext db,
    KetQuaHocTapService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CBQ02", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(string? tuKhoa, string? namHoc, byte? hocKy, string? donVi, int trang = 1)
    {
        ViewBag.TuKhoa = tuKhoa;
        ViewBag.NamHoc = namHoc;
        ViewBag.HocKy = hocKy;
        ViewBag.DonVi = donVi;
        ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
        var kq = await service.TimKiemAsync(tuKhoa, namHoc, hocKy, donVi, trang);
        return View(kq);
    }

    [Quyen("CBQ02", HanhDongQuyen.Them)]
    [HttpGet]
    public IActionResult Tao() => View(new KetQuaHtrlViewModel());

    [Quyen("CBQ02", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(KetQuaHtrlViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            await service.LuuAsync(model, choPhepCapNhat: false);
            TempData["ThongBao"] = $"Đã lưu kết quả học tập, rèn luyện của {model.MaHV}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [Quyen("CBQ02", HanhDongQuyen.Sua)]
    [HttpGet]
    public async Task<IActionResult> Sua(string maHV, string namHoc, byte hocKy)
    {
        try
        {
            var vm = await service.LayChiTietAsync(maHV, namHoc, hocKy);
            return View(vm);
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [Quyen("CBQ02", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> Sua(KetQuaHtrlViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            await service.LuuAsync(model, choPhepCapNhat: true);
            TempData["ThongBao"] = $"Đã cập nhật kết quả của {model.MaHV} ({model.NamHoc}, HK{model.HocKy}).";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [Quyen("CBQ02", HanhDongQuyen.Them)]
    [HttpGet]
    public IActionResult NhapCsv() => View();

    [Quyen("CBQ02", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> NhapCsv(IFormFile? tepCsv)
    {
        if (tepCsv == null || tepCsv.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Vui lòng chọn tệp CSV phiếu điểm.");
            return View();
        }
        using var stream = tepCsv.OpenReadStream();
        var kq = await service.NhapCsvAsync(stream);
        ViewBag.KetQua = kq;
        if (kq.ThanhCong > 0)
            TempData["ThongBao"] = $"Đã nhập/cập nhật {kq.ThanhCong}/{kq.TongDong} dòng kết quả.";
        return View();
    }

    [Quyen("CBQ02", HanhDongQuyen.Xem)]
    [HttpGet]
    public IActionResult TaiMauCsv()
    {
        var sb = new StringBuilder();
        sb.AppendLine("MaHV,NamHoc,HocKy,DiemTB,XepLoaiRL,KhenThuong,HinhThucKyLuat,NgayHetKyLuat,DiemNLCH");
        sb.AppendLine("HV000001,2025-2026,2,8.45,Tốt,Giấy khen học tập,,,8.2");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "MauKetQuaHTRL.csv");
    }
}
