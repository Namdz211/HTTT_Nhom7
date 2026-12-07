using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

[Authorize]
public class HomeController(AppDbContext db, PhamViService phamVi, INguoiDungHienTai nguoiDung) : Controller
{
    public async Task<IActionResult> Index()
    {
        var hvQuery = phamVi.LocHocVien(db.HOCVIEN.AsNoTracking());
        var dvQuery = phamVi.LocDangVien(db.DANGVIEN.AsNoTracking());

        var cbQuery = db.CANHBAO.AsNoTracking().Where(c => c.TrangThai == 0 || c.TrangThai == null);
        if (!phamVi.LaToanHocVien)
        {
            var maHVs = hvQuery.Select(h => h.MaHV);
            cbQuery = cbQuery.Where(c => c.MaHV != null && maHVs.Contains(c.MaHV));
        }

        var hienCanhBaoMuc3 = nguoiDung.MaNhom is "CBT" or "QTR";
        var canhBaoMuc3 = hienCanhBaoMuc3
            ? await cbQuery.Where(c => c.MucDo == 3).OrderByDescending(c => c.NgayPhatSinh).Take(10).ToListAsync()
            : [];

        var vm = new TongQuanViewModel
        {
            SoHocVien = await hvQuery.CountAsync(),
            SoDangVien = await dvQuery.CountAsync(),
            SoTieuChi = await db.TIEUCHIXET.AsNoTracking().CountAsync(),
            SoCanhBaoChuaXuLy = await cbQuery.CountAsync(),
            SoCanhBaoMuc3 = await cbQuery.CountAsync(c => c.MucDo == 3),
            CanhBaoMuc3 = canhBaoMuc3
        };

        return View(vm);
    }

    public IActionResult DangXayDung(string? ma, string? ten)
    {
        ViewBag.MaQuyen = ma;
        ViewBag.TenChucNang = ten ?? "Chức năng đang xây dựng";
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
