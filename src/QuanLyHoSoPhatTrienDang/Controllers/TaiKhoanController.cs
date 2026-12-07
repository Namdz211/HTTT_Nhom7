using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class TaiKhoanController(XacThucService xacThuc, INguoiDungHienTai nguoiDung) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult DangNhap(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new DangNhapViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> DangNhap(DangNhapViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var ketQua = await xacThuc.DangNhapAsync(model.TenDangNhap, model.MatKhau, ip);
        if (!ketQua.ThanhCong || ketQua.Principal == null)
        {
            ModelState.AddModelError(string.Empty, ketQua.ThongBaoLoi ?? "Đăng nhập thất bại.");
            return View(model);
        }

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            ketQua.Principal,
            new AuthenticationProperties { IsPersistent = false });

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> DangXuat()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(DangNhap));
    }

    [Quyen("HT01", HanhDongQuyen.Sua)]
    [HttpGet]
    public IActionResult DoiMatKhau() => View(new DoiMatKhauViewModel());

    [Quyen("HT01", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> DoiMatKhau(DoiMatKhauViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            await xacThuc.DoiMatKhauAsync(nguoiDung.MaND, model.MatKhauCu, model.MatKhauMoi);
            TempData["ThongBao"] = "Đổi mật khẩu thành công.";
            return RedirectToAction("Index", "Home");
        }
        catch (LoiNghiepVu ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult TuChoiTruyCap()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
