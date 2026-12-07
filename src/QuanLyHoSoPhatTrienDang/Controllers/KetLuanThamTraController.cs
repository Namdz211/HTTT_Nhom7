using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class KetLuanThamTraController(
    AppDbContext db,
    ThamTraService service,
    PhamViService phamVi,
    CheDuLieuService cheDuLieu) : Controller
{
    [Quyen("CBT03", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index()
    {
        var hvQuery = phamVi.LocHocVien(db.HOCVIEN.AsNoTracking());
        var ds = await (from l in db.LYLICH.AsNoTracking()
                        join h in hvQuery on l.MaHV equals h.MaHV
                        orderby l.NgayKhai descending
                        select new { l, h }).ToListAsync();

        var kq = ds.Select(x => (
            LyLich: new LYLICH
            {
                SoLyLich = x.l.SoLyLich,
                MaHV = x.l.MaHV,
                NgayKhai = x.l.NgayKhai,
                NgayThamTra = x.l.NgayThamTra,
                KetLuanThamTra = cheDuLieu.ApDungCheKetLuan(x.l.KetLuanThamTra, x.h.DonVi),
                TrangThaiDuyet = x.l.TrangThaiDuyet,
                SoPhienBan = x.l.SoPhienBan
            },
            Hv: x.h)).ToList();

        return View(kq);
    }

    [Quyen("CBT03", HanhDongQuyen.Sua)]
    [HttpGet]
    public async Task<IActionResult> CapNhat(string id)
    {
        var ll = await db.LYLICH.AsNoTracking().FirstOrDefaultAsync(l => l.SoLyLich == id.Trim());
        if (ll == null) return NotFound();
        var hv = await phamVi.KiemTraHocVienAsync(db, ll.MaHV);

        return View(new KetLuanThamTraViewModel
        {
            SoLyLich = ll.SoLyLich,
            MaHV = hv.MaHV,
            HoTenHV = hv.HoTen,
            DonViHV = hv.DonVi,
            SoPhienBan = ll.SoPhienBan,
            KetLuanThamTra = ll.KetLuanThamTra ?? "",
            NgayThamTra = ll.NgayThamTra ?? DateTime.Today
        });
    }

    [Quyen("CBT03", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> CapNhat(KetLuanThamTraViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            await service.CapNhatKetLuanThamTraAsync(model);
            TempData["ThongBao"] = $"Đã cập nhật kết luận thẩm tra lý lịch {model.SoLyLich}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }
}
