using System.Security.Claims;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Đọc thông tin người dùng hiện tại từ phiên đăng nhập HTTP (Cookie Claims).
/// </summary>
public class NguoiDungWeb(IHttpContextAccessor httpContextAccessor) : INguoiDungHienTai
{
    public const string ClaimMaND = "MaND";
    public const string ClaimPhamViDonVi = "PhamViDonVi";
    public const string ClaimMaHV = "MaHV";
    public const string ClaimTenNhom = "TenNhom";

    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public bool DaDangNhap => User?.Identity?.IsAuthenticated == true;
    public string MaND => User?.FindFirstValue(ClaimMaND) ?? "";
    public string TenDangNhap => User?.Identity?.Name ?? "";
    public string MaNhom => User?.FindFirstValue(ClaimTypes.Role) ?? "";
    public string? PhamViDonVi
    {
        get
        {
            var val = User?.FindFirstValue(ClaimPhamViDonVi);
            return string.IsNullOrWhiteSpace(val) ? null : val;
        }
    }
    public string? MaHV
    {
        get
        {
            var val = User?.FindFirstValue(ClaimMaHV);
            return string.IsNullOrWhiteSpace(val) ? null : val;
        }
    }
    public string TenNhom => User?.FindFirstValue(ClaimTenNhom) ?? MaNhom;
}
