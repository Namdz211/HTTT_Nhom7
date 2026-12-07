using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

[Authorize]
public class CanhBaoController(
    CanhBaoService service,
    PhanQuyenService phanQuyen,
    INguoiDungHienTai nguoiDung) : Controller
{
    [Quyen("CBT12", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(byte? mucDo, string? loaiCB, byte? trangThai)
    {
        ViewBag.MucDo = mucDo;
        ViewBag.LoaiCB = loaiCB;
        ViewBag.TrangThai = trangThai;
        ViewBag.ThoiHanQuyDinh = await service.KiemTraThoiHanQuyDinhAsync();
        return View(await service.DanhSachCanhBaoAsync(mucDo, loaiCB, trangThai));
    }

    [Quyen("CBT12", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> XacNhanXuLy(long id)
    {
        try
        {
            await service.XacNhanXuLyAsync(id);
            TempData["ThongBao"] = $"Đã xác nhận xử lý cảnh báo #{id}.";
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ChayQuetNgay()
    {
        var duocPhep =
            await phanQuyen.CoQuyenAsync(nguoiDung.MaNhom, "CBT12", HanhDongQuyen.Sua) ||
            await phanQuyen.CoQuyenAsync(nguoiDung.MaNhom, "QTR08", HanhDongQuyen.Sua);
        if (!duocPhep)
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View("~/Views/TaiKhoan/TuChoiTruyCap.cshtml");
        }

        var soMoi = await service.QuetVaSinhCanhBaoAsync();
        TempData["ThongBao"] = soMoi > 0
            ? $"Đã quét và sinh {soMoi} cảnh báo mới."
            : "Quét hoàn tất: không có cảnh báo mới phát sinh hôm nay.";
        return RedirectToAction(nameof(Index));
    }
}
