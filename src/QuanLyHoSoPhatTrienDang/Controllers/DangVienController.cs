using System.Text;
using Microsoft.AspNetCore.Mvc;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class DangVienController(
    AppDbContext db,
    DangVienService service,
    PhamViService phamVi) : Controller
{
    [Quyen("CUY01", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(string? tuKhoa, string? chiBo, string? loai, int trang = 1)
    {
        ViewBag.TuKhoa = tuKhoa;
        ViewBag.ChiBo = chiBo;
        ViewBag.Loai = loai;
        ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
        var kq = await service.TimKiemAsync(tuKhoa, chiBo, loai, trang);
        return View(kq);
    }

    [Quyen("CUY01", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
        return View(new DANGVIEN { NgayVaoDang = DateTime.Today });
    }

    [Quyen("CUY01", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(DANGVIEN model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
            return View(model);
        }

        try
        {
            await service.ThemAsync(model);
            TempData["ThongBao"] = $"Đã thêm đảng viên {model.HoTen} ({model.MaDV}).";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
            return View(model);
        }
    }

    [Quyen("CUY01", HanhDongQuyen.Sua)]
    [HttpGet]
    public async Task<IActionResult> Sua(string id)
    {
        try
        {
            var dv = await service.LayTheoMaAsync(id);
            ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
            return View(dv);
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

    [Quyen("CUY01", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> Sua(DANGVIEN model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
            return View(model);
        }

        try
        {
            await service.SuaAsync(model);
            TempData["ThongBao"] = $"Đã cập nhật đảng viên {model.MaDV}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.CacDonVi = await phamVi.DanhSachDonViAsync(db);
            return View(model);
        }
    }

    [Quyen("CUY01", HanhDongQuyen.Xoa)]
    [HttpPost]
    public async Task<IActionResult> Xoa(string id)
    {
        try
        {
            await service.XoaAsync(id);
            TempData["ThongBao"] = $"Đã xóa đảng viên {id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            TempData["Loi"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [Quyen("CUY01", HanhDongQuyen.Them)]
    [HttpGet]
    public IActionResult NhapCsv() => View();

    [Quyen("CUY01", HanhDongQuyen.Them)]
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

    [Quyen("CUY01", HanhDongQuyen.Xem)]
    [HttpGet]
    public IActionResult TaiMauCsv()
    {
        var chiBoMau = User.FindFirst(NguoiDungWeb.ClaimPhamViDonVi)?.Value ?? "Đại đội 1";
        var sb = new StringBuilder();
        sb.AppendLine("MaDV,HoTen,ChucVu,ChiBo,NgayVaoDang,NgayChinhThuc,MaHV");
        sb.AppendLine($"DV900001,Nguyễn Văn Cán Bộ,Giảng viên,{chiBoMau},2020-05-19,2021-05-19,");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "MauNhapDangVien.csv");
    }
}
