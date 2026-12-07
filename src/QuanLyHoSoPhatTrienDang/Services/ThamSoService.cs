using System.Globalization;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>Đọc tham số hệ thống (bảng THAMSO) và danh mục ngày lễ. Không hard-code ngưỡng trong mã.</summary>
public class ThamSoService(AppDbContext db)
{
    private Dictionary<string, string>? _bang;

    private Dictionary<string, string> Bang =>
        _bang ??= db.THAMSO.AsNoTracking().ToDictionary(t => t.Ma.Trim(), t => t.GiaTri);

    public string Lay(string ma, string macDinh = "") => Bang.TryGetValue(ma, out var v) ? v : macDinh;

    public int LayInt(string ma, int macDinh) =>
        int.TryParse(Lay(ma), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : macDinh;

    public decimal LayDecimal(string ma, decimal macDinh) =>
        decimal.TryParse(Lay(ma), NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : macDinh;

    /// <summary>Ngày tính toán: NGAY_TINH_TOAN nếu đặt (để tái hiện thử nghiệm 7.3), nếu không là hôm nay.</summary>
    public DateTime HomNay()
    {
        var gt = Lay("NGAY_TINH_TOAN");
        return DateTime.TryParseExact(gt, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d : DateTime.Today;
    }

    public NgayLamViec NgayLamViec() => new(db.DANHMUCNGAYLE.AsNoTracking().Select(n => n.Ngay).ToList());

    public void XoaBoNhoDem() => _bang = null;
}
