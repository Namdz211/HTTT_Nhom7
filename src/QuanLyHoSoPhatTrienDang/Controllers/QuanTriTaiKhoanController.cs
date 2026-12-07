using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;

namespace QuanLyHoSoPhatTrienDang.Controllers;

public class QuanTriTaiKhoanController(
    AppDbContext db,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung) : Controller
{
    [Quyen("QTR01", HanhDongQuyen.Xem)]
    public async Task<IActionResult> Index(string? tuKhoa, string? maNhom, byte? trangThai)
    {
        var q = db.NGUOIDUNG.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var tk = tuKhoa.Trim();
            q = q.Where(u => (u.TenDangNhap != null && u.TenDangNhap.Contains(tk)) || u.MaND.Contains(tk));
        }
        if (!string.IsNullOrWhiteSpace(maNhom))
            q = q.Where(u => u.MaNhom == maNhom.Trim());
        if (trangThai.HasValue)
            q = q.Where(u => u.TrangThai == trangThai.Value);

        ViewBag.TuKhoa = tuKhoa;
        ViewBag.MaNhom = maNhom;
        ViewBag.TrangThai = trangThai;
        ViewBag.CacNhom = await db.NHOMNGUOIDUNG.AsNoTracking().OrderBy(n => n.MaNhom).ToListAsync();

        var danhSach = await q.OrderBy(u => u.MaND).ToListAsync();
        return View(danhSach);
    }

    [Quyen("QTR01", HanhDongQuyen.Them)]
    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        await NapDanhMucFormAsync();
        return View(new TaiKhoanFormViewModel { TrangThai = 0 });
    }

    [Quyen("QTR01", HanhDongQuyen.Them)]
    [HttpPost]
    public async Task<IActionResult> Tao(TaiKhoanFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.MatKhauMoi) || model.MatKhauMoi.Length < 8)
            ModelState.AddModelError(nameof(model.MatKhauMoi), "Mật khẩu tối thiểu 8 ký tự.");

        var ten = model.TenDangNhap.Trim();
        if (await db.NGUOIDUNG.AnyAsync(u => u.TenDangNhap == ten))
            ModelState.AddModelError(nameof(model.TenDangNhap), "Tên đăng nhập đã tồn tại.");

        await KiemTraRangBuocTaiKhoanAsync(model);
        if (!ModelState.IsValid)
        {
            await NapDanhMucFormAsync();
            return View(model);
        }

        var maMoi = await SinhMaNguoiDungAsync();
        var phamVi = model.MaNhom is "CBT" or "QTR"
            ? (string.IsNullOrWhiteSpace(model.PhamViDonVi) ? null : model.PhamViDonVi.Trim())
            : model.PhamViDonVi?.Trim();

        var nd = new NGUOIDUNG
        {
            MaND = maMoi,
            TenDangNhap = ten,
            MatKhauHash = MatKhau.Bam(model.MatKhauMoi!),
            MaNhom = model.MaNhom,
            PhamViDonVi = phamVi,
            MaHV = model.MaNhom == "HVI" ? model.MaHV?.Trim() : null,
            TrangThai = model.TrangThai,
            SoLanSai = 0
        };

        db.NGUOIDUNG.Add(nd);
        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(nguoiDung.MaND, "NGUOIDUNG", maMoi, 'I', null,
            $"{{\"TenDangNhap\":\"{ten}\",\"MaNhom\":\"{nd.MaNhom}\"}}");

        TempData["ThongBao"] = $"Đã tạo tài khoản {ten} ({maMoi}).";
        return RedirectToAction(nameof(Index));
    }

    [Quyen("QTR01", HanhDongQuyen.Sua)]
    [HttpGet]
    public async Task<IActionResult> Sua(string id)
    {
        var nd = await db.NGUOIDUNG.AsNoTracking().FirstOrDefaultAsync(u => u.MaND == id.Trim());
        if (nd == null) return NotFound();

        await NapDanhMucFormAsync();
        return View(new TaiKhoanFormViewModel
        {
            MaND = nd.MaND,
            TenDangNhap = nd.TenDangNhap ?? "",
            MaNhom = nd.MaNhom,
            PhamViDonVi = nd.PhamViDonVi,
            MaHV = nd.MaHV,
            TrangThai = nd.TrangThai ?? 0
        });
    }

    [Quyen("QTR01", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> Sua(string id, TaiKhoanFormViewModel model)
    {
        var nd = await db.NGUOIDUNG.FirstOrDefaultAsync(u => u.MaND == id.Trim());
        if (nd == null) return NotFound();

        if (nd.MaND == NguoiDungHeThong.Ma)
        {
            TempData["Loi"] = "Không được phép sửa tài khoản hệ thống mặc định.";
            return RedirectToAction(nameof(Index));
        }

        if (!string.IsNullOrWhiteSpace(model.MatKhauMoi) && model.MatKhauMoi.Length < 8)
            ModelState.AddModelError(nameof(model.MatKhauMoi), "Mật khẩu mới tối thiểu 8 ký tự.");

        var ten = model.TenDangNhap.Trim();
        if (await db.NGUOIDUNG.AnyAsync(u => u.TenDangNhap == ten && u.MaND != nd.MaND))
            ModelState.AddModelError(nameof(model.TenDangNhap), "Tên đăng nhập đã tồn tại.");

        await KiemTraRangBuocTaiKhoanAsync(model);
        if (!ModelState.IsValid)
        {
            model.MaND = nd.MaND;
            await NapDanhMucFormAsync();
            return View(model);
        }

        var cu = $"{{\"MaNhom\":\"{nd.MaNhom}\",\"PhamViDonVi\":\"{nd.PhamViDonVi}\",\"TrangThai\":{nd.TrangThai}}}";
        nd.TenDangNhap = ten;
        nd.MaNhom = model.MaNhom;
        nd.PhamViDonVi = string.IsNullOrWhiteSpace(model.PhamViDonVi) ? null : model.PhamViDonVi.Trim();
        nd.MaHV = model.MaNhom == "HVI" ? model.MaHV?.Trim() : null;
        nd.TrangThai = model.TrangThai;
        if (model.TrangThai == 0) nd.SoLanSai = 0;
        if (!string.IsNullOrWhiteSpace(model.MatKhauMoi))
            nd.MatKhauHash = MatKhau.Bam(model.MatKhauMoi);

        await db.SaveChangesAsync();
        var moi = $"{{\"MaNhom\":\"{nd.MaNhom}\",\"PhamViDonVi\":\"{nd.PhamViDonVi}\",\"TrangThai\":{nd.TrangThai}}}";
        await nhatKy.GhiAsync(nguoiDung.MaND, "NGUOIDUNG", nd.MaND, 'U', cu, moi);

        TempData["ThongBao"] = $"Đã cập nhật tài khoản {ten}.";
        return RedirectToAction(nameof(Index));
    }

    [Quyen("QTR01", HanhDongQuyen.Sua)]
    [HttpPost]
    public async Task<IActionResult> DoiTrangThai(string id, byte trangThai)
    {
        var nd = await db.NGUOIDUNG.FirstOrDefaultAsync(u => u.MaND == id.Trim());
        if (nd == null) return NotFound();
        if (nd.MaND == NguoiDungHeThong.Ma)
        {
            TempData["Loi"] = "Không thể thay đổi trạng thái tài khoản hệ thống.";
            return RedirectToAction(nameof(Index));
        }
        if (nd.MaND == nguoiDung.MaND && trangThai != 0)
        {
            TempData["Loi"] = "Không thể tự khóa tài khoản đang đăng nhập.";
            return RedirectToAction(nameof(Index));
        }

        var cu = nd.TrangThai;
        nd.TrangThai = trangThai;
        if (trangThai == 0) nd.SoLanSai = 0;
        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(nguoiDung.MaND, "NGUOIDUNG", nd.MaND, 'U',
            $"{{\"TrangThai\":{cu}}}", $"{{\"TrangThai\":{trangThai}}}");

        TempData["ThongBao"] = trangThai == 0 ? $"Đã mở khóa tài khoản {nd.TenDangNhap}." : $"Đã khóa tài khoản {nd.TenDangNhap}.";
        return RedirectToAction(nameof(Index));
    }

    private async Task KiemTraRangBuocTaiKhoanAsync(TaiKhoanFormViewModel model)
    {
        if (model.MaNhom is "CBQ" or "CUY" && string.IsNullOrWhiteSpace(model.PhamViDonVi))
            ModelState.AddModelError(nameof(model.PhamViDonVi), "Nhóm CBQ và Chi ủy bắt buộc gán Phạm vi đơn vị.");

        if (model.MaNhom == "HVI")
        {
            if (string.IsNullOrWhiteSpace(model.MaHV))
            {
                ModelState.AddModelError(nameof(model.MaHV), "Tài khoản học viên phải liên kết Mã học viên.");
            }
            else
            {
                var hv = await db.HOCVIEN.AsNoTracking().FirstOrDefaultAsync(h => h.MaHV == model.MaHV.Trim());
                if (hv == null)
                    ModelState.AddModelError(nameof(model.MaHV), $"Không tồn tại học viên {model.MaHV}.");
                else if (string.IsNullOrWhiteSpace(model.PhamViDonVi))
                    model.PhamViDonVi = hv.DonVi;
            }
        }
    }

    private async Task NapDanhMucFormAsync()
    {
        ViewBag.CacNhom = await db.NHOMNGUOIDUNG.AsNoTracking().OrderBy(n => n.MaNhom).ToListAsync();
        ViewBag.CacDonVi = await db.HOCVIEN.AsNoTracking()
            .Where(h => h.DonVi != null)
            .Select(h => h.DonVi!)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync();
    }

    private async Task<string> SinhMaNguoiDungAsync()
    {
        var maLonNhat = await db.NGUOIDUNG.AsNoTracking()
            .Where(u => u.MaND.StartsWith("ND"))
            .OrderByDescending(u => u.MaND)
            .Select(u => u.MaND)
            .FirstOrDefaultAsync();
        var so = 1;
        if (maLonNhat != null && int.TryParse(maLonNhat[2..], out var hienTai))
            so = hienTai + 1;
        return $"ND{so:D8}";
    }
}
