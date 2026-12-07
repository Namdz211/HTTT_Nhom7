using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;

namespace QuanLyHoSoPhatTrienDang.Services;

public record KetQuaDangNhap(bool ThanhCong, ClaimsPrincipal? Principal, string? ThongBaoLoi);

/// <summary>
/// Xác thực tài khoản: kiểm tra PBKDF2-HMAC-SHA256, khóa sau 5 lần sai,
/// ghi LICHSUDANGNHAP và hỗ trợ đổi mật khẩu.
/// </summary>
public class XacThucService(AppDbContext db, NhatKyService nhatKy)
{
    public const int SoLanSaiToiDa = 5;

    public async Task<KetQuaDangNhap> DangNhapAsync(string tenDangNhap, string matKhau, string? diaChiMay)
    {
        var ten = tenDangNhap.Trim();
        var nd = await db.NGUOIDUNG.FirstOrDefaultAsync(u => u.TenDangNhap == ten);
        if (nd == null)
            return new KetQuaDangNhap(false, null, "Tên đăng nhập hoặc mật khẩu không đúng.");

        var ip = string.IsNullOrWhiteSpace(diaChiMay) ? "127.0.0.1" : diaChiMay.Trim();
        if (ip.Length > 45) ip = ip[..45];

        if (nd.TrangThai is 1 or 2)
        {
            await GhiLichSuAsync(nd.MaND, ip, 0);
            var lyDo = nd.TrangThai == 2
                ? "Tài khoản đã bị tạm khóa do đăng nhập sai quá 5 lần. Liên hệ Quản trị để mở khóa."
                : "Tài khoản hiện đang bị khóa. Liên hệ Quản trị hệ thống.";
            return new KetQuaDangNhap(false, null, lyDo);
        }

        if (!MatKhau.KiemTra(matKhau, nd.MatKhauHash))
        {
            nd.SoLanSai = (byte)Math.Min(255, (nd.SoLanSai ?? 0) + 1);
            if (nd.SoLanSai >= SoLanSaiToiDa)
                nd.TrangThai = 2;
            await db.SaveChangesAsync();
            await GhiLichSuAsync(nd.MaND, ip, 0);

            if (nd.TrangThai == 2)
                return new KetQuaDangNhap(false, null, "Bạn đã nhập sai mật khẩu 5 lần liên tiếp. Tài khoản đã bị tạm khóa.");

            var conLai = SoLanSaiToiDa - nd.SoLanSai;
            return new KetQuaDangNhap(false, null, $"Tên đăng nhập hoặc mật khẩu không đúng (còn {conLai} lần thử).");
        }

        nd.SoLanSai = 0;
        await db.SaveChangesAsync();
        await GhiLichSuAsync(nd.MaND, ip, 1);

        var nhom = await db.NHOMNGUOIDUNG.AsNoTracking()
            .FirstOrDefaultAsync(n => n.MaNhom == nd.MaNhom);

        var claims = new List<Claim>
        {
            new(NguoiDungWeb.ClaimMaND, nd.MaND),
            new(ClaimTypes.Name, nd.TenDangNhap ?? nd.MaND),
            new(ClaimTypes.Role, nd.MaNhom),
            new(NguoiDungWeb.ClaimTenNhom, nhom?.TenNhom ?? nd.MaNhom),
        };
        if (!string.IsNullOrWhiteSpace(nd.PhamViDonVi))
            claims.Add(new Claim(NguoiDungWeb.ClaimPhamViDonVi, nd.PhamViDonVi));
        if (!string.IsNullOrWhiteSpace(nd.MaHV))
            claims.Add(new Claim(NguoiDungWeb.ClaimMaHV, nd.MaHV));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new KetQuaDangNhap(true, new ClaimsPrincipal(identity), null);
    }

    public async Task DoiMatKhauAsync(string maND, string matKhauCu, string matKhauMoi)
    {
        if (string.IsNullOrWhiteSpace(matKhauMoi) || matKhauMoi.Length < 8)
            throw new LoiNghiepVu("Mật khẩu mới phải có ít nhất 8 ký tự.");

        var nd = await db.NGUOIDUNG.FirstOrDefaultAsync(u => u.MaND == maND)
            ?? throw new LoiNghiepVu("Không tìm thấy tài khoản.");

        if (!MatKhau.KiemTra(matKhauCu, nd.MatKhauHash))
            throw new LoiNghiepVu("Mật khẩu hiện tại không đúng.");

        nd.MatKhauHash = MatKhau.Bam(matKhauMoi);
        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(maND, "NGUOIDUNG", nd.MaND, 'U', null, "{\"DoiMatKhau\":true}");
    }

    private async Task GhiLichSuAsync(string maND, string ip, byte ketQua)
    {
        db.LICHSUDANGNHAP.Add(new LICHSUDANGNHAP
        {
            MaND = maND,
            ThoiGian = DateTime.Now,
            DiaChiMay = ip,
            KetQua = ketQua
        });
        await db.SaveChangesAsync();
    }
}
