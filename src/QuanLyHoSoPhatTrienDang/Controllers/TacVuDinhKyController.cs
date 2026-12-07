using Microsoft.AspNetCore.Mvc;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class TacVuDinhKyController(
    CanhBaoService canhBao,
    GiamSatService giamSat,
    GioiHanLuuTruService gioiHanLuuTru,
    SaoLuuService saoLuu) : Controller
{
    [Quyen("QTR08", HanhDongQuyen.Xem)]
    public IActionResult Index() => View();

    [Quyen("QTR08", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> ChayCanhBao()
    {
        var soMoi = await canhBao.QuetVaSinhCanhBaoAsync();
        TempData["ThongBao"] = $"Đã chạy quét cảnh báo thời hạn & kế hoạch: sinh {soMoi} cảnh báo mới.";
        return RedirectToAction(nameof(Index));
    }

    [Quyen("QTR08", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> ChayGiamSat()
    {
        var ds = await giamSat.QuetSuKienGiamSatAsync();
        TempData["ThongBao"] = $"Đã chạy quét giám sát ISR: phát hiện {ds.Count} sự kiện mới.";
        return RedirectToAction(nameof(Index));
    }

    [Quyen("QTR08", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> ChayXoaLuuTru()
    {
        var soXoa = await gioiHanLuuTru.XoaTruongNhayCamQuaHanAsync();
        TempData["ThongBao"] = $"Đã kiểm tra giới hạn lưu trữ 24 tháng: ẩn danh/xóa trường nhạy cảm của {soXoa} hồ sơ quá hạn không kết nạp.";
        return RedirectToAction(nameof(Index));
    }

    [Quyen("QTR08", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> ChaySaoLuu()
    {
        var path = await saoLuu.SaoLuuDayDuAsync();
        TempData["ThongBao"] = $"Đã sao lưu CSDL tới: {path}";
        return RedirectToAction(nameof(Index));
    }
}
