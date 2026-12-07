using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class PhanQuyenController(AppDbContext db, PhanQuyenService phanQuyen) : Controller
{
    [Quyen("QTR02", HanhDongQuyen.Xem)]
    [HttpGet]
    public async Task<IActionResult> Index(string maNhom = "CBQ")
    {
        var cacNhom = await db.NHOMNGUOIDUNG.AsNoTracking().OrderBy(n => n.MaNhom).ToListAsync();
        if (cacNhom.All(n => n.MaNhom != maNhom))
            maNhom = cacNhom.FirstOrDefault()?.MaNhom ?? "CBQ";

        var tatCaQuyen = await db.QUYEN.AsNoTracking().OrderBy(q => q.MaQuyen).ToListAsync();
        var bang = await phanQuyen.LayBangQuyenNhomAsync(maNhom);

        var vm = new PhanQuyenNhomViewModel
        {
            MaNhom = maNhom,
            CacNhom = cacNhom,
            DongQuyen = tatCaQuyen.Select(q =>
            {
                bang.TryGetValue(q.MaQuyen.Trim(), out var pq);
                return new PhanQuyenDongViewModel
                {
                    MaQuyen = q.MaQuyen.Trim(),
                    TenQuyen = q.TenQuyen,
                    Xem = pq?.Xem == true,
                    Them = pq?.Them == true,
                    Sua = pq?.Sua == true,
                    Xoa = pq?.Xoa == true,
                    Duyet = pq?.Duyet == true
                };
            }).ToList()
        };

        return View(vm);
    }

    [Quyen("QTR02", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> Luu(PhanQuyenNhomViewModel model)
    {
        try
        {
            var danhSach = model.DongQuyen.Select(d => new PHANQUYEN
            {
                MaNhom = model.MaNhom,
                MaQuyen = d.MaQuyen,
                Xem = d.Xem,
                Them = d.Them,
                Sua = d.Sua,
                Xoa = d.Xoa,
                Duyet = d.Duyet
            });
            await phanQuyen.LuuPhanQuyenAsync(model.MaNhom, danhSach);
            TempData["ThongBao"] = $"Đã lưu phân quyền cho nhóm {model.MaNhom}.";
        }
        catch (LoiNghiepVu ex)
        {
            TempData["Loi"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { maNhom = model.MaNhom });
    }
}
