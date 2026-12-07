using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Filters;

/// <summary>
/// Bộ lọc kiểm tra phân quyền động theo bảng PHANQUYEN (MaNhom × MaQuyen × HanhDong).
/// Nếu chưa đăng nhập -> 401/Challenge về trang đăng nhập; nếu thiếu quyền -> 403 Forbidden.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class QuyenAttribute : TypeFilterAttribute
{
    public QuyenAttribute(string maQuyen, HanhDongQuyen hanhDong = HanhDongQuyen.Xem)
        : base(typeof(KiemTraQuyenFilter))
    {
        Arguments = [maQuyen, hanhDong];
    }

    private sealed class KiemTraQuyenFilter(
        string maQuyen,
        HanhDongQuyen hanhDong,
        INguoiDungHienTai nguoiDung,
        PhanQuyenService phanQuyen,
        AppDbContext db) : IAsyncAuthorizationFilter
    {
        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            if (!nguoiDung.DaDangNhap || string.IsNullOrWhiteSpace(nguoiDung.MaND))
            {
                context.Result = new ChallengeResult();
                return;
            }

            // Kiểm tra tài khoản còn hoạt động trong CSDL (phòng trường hợp vừa bị khóa giữa phiên)
            var trangThai = await db.NGUOIDUNG.AsNoTracking()
                .Where(u => u.MaND == nguoiDung.MaND)
                .Select(u => u.TrangThai)
                .FirstOrDefaultAsync();
            if (trangThai != 0)
            {
                context.Result = TuChoi($"Tài khoản hiện không ở trạng thái hoạt động.");
                return;
            }

            if (!await phanQuyen.CoQuyenAsync(nguoiDung.MaNhom, maQuyen, hanhDong))
            {
                context.Result = TuChoi($"Bạn không có quyền '{hanhDong}' cho chức năng [{maQuyen}].");
            }
        }

        private static ViewResult TuChoi(string thongBao) => new()
        {
            ViewName = "~/Views/TaiKhoan/TuChoiTruyCap.cshtml",
            StatusCode = StatusCodes.Status403Forbidden,
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary())
            {
                ["ThongBao"] = thongBao
            }
        };
    }
}
