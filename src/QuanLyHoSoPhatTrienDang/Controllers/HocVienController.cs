using System.Text;
using Microsoft.AspNetCore.Mvc;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class HocVienController(
    AppDbContext db,
    HocVienService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CBQ01", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(string? tuKhoa, string? donVi, int trang = 1)
    {
        ViewBag.TuKhoa = tuKhoa;
        ViewBag.DonVi = donVi;
        ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
        var kq = await service.TimKiemAsync(tuKhoa, donVi, trang);
        return View(kq);
    }

    [Quyen("CBQ01", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
        return View(new HOCVIEN { NgaySinh = new DateTime(2004, 1, 1), GioiTinh = "Nam" });
    }

    [Quyen("CBQ01", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(HOCVIEN model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
            return View(model);
        }

        try
        {
            await service.ThemAsync(model);
            TempData["ThongBao"] = $"Đã thêm học viên {model.HoTen} ({model.MaHV}).";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
            return View(model);
        }
    }

    [Quyen("CBQ01", HanhDongQuyen.Sua)]
    [HttpGet]
    public async Task<IActionResult> Sua(string id)
    {
        try
        {
            var hv = await service.LayTheoMaAsync(id);
            ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
            return View(hv);
        }
        catch (KhongCoQuyen ex)
        {
            TempData["Loi"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
        catch (LoiNghiepVu)
        {
            return NotFound();
        }
    }

    [Quyen("CBQ01", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> Sua(HOCVIEN model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
            return View(model);
        }

        try
        {
            await service.SuaAsync(model);
            TempData["ThongBao"] = $"Đã cập nhật học viên {model.MaHV}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
            return View(model);
        }
    }

    [Quyen("CBQ01", HanhDongQuyen.Xoa)]
    [HttpPost]
    public async Task<IActionResult> Xoa(string id)
    {
        try
        {
            await service.XoaAsync(id);
            TempData["ThongBao"] = $"Đã xóa học viên {id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [Quyen("CBQ01", HanhDongQuyen.Them)]
    [HttpGet]
    public IActionResult NhapCsv() => View();

    [Quyen("CBQ01", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> NhapCsv(IFormFile? tepCsv)
    {
        if (tepCsv == null || tepCsv.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Vui lòng chọn tệp CSV.");
            return View();
        }

        using var stream = tepCsv.OpenReadStream();
        var kq = await service.NhapCsvAsync(stream);
        ViewBag.KetQua = kq;
        if (kq.ThanhCong > 0)
            TempData["ThongBao"] = $"Đã nhập thành công {kq.ThanhCong}/{kq.TongDong} dòng.";
        return View();
    }

    [Quyen("CBQ01", HanhDongQuyen.Xem)]
    [HttpGet]
    public IActionResult TaiMauCsv()
    {
        var donViMau = User.FindFirst(NguoiDungWeb.ClaimPhamViDonVi)?.Value ?? "Đại đội 1";
        var sb = new StringBuilder();
        sb.AppendLine("MaHV,HoTen,NgaySinh,GioiTinh,Lop,DonVi,NgayVaoDoan");
        sb.AppendLine($"HV900001,Nguyễn Văn Mẫu,2004-05-10,Nam,K62-L01,{donViMau},2021-03-26");
        sb.AppendLine($"HV900002,Trần Thị Mẫu,2004-08-15,Nữ,K62-L01,{donViMau},2021-05-19");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "MauNhapHocVien.csv");
    }
}
