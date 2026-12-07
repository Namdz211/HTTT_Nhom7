namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Tính ngày làm việc: bỏ thứ Bảy, Chủ nhật và ngày lễ (danh sách ngày lễ là tham số – DANHMUCNGAYLE).
/// Quy ước đếm: các ngày làm việc trong khoảng (batDau, ketThuc] – không tính ngày bắt đầu
/// (đã đối chiếu khớp bảng thứ hai mục 7.3 – MAU_THUAN G4).
/// </summary>
public class NgayLamViec(IEnumerable<DateTime> ngayLe)
{
    private readonly HashSet<DateTime> _ngayLe = ngayLe.Select(d => d.Date).ToHashSet();

    public bool LaNgayLamViec(DateTime ngay) =>
        ngay.DayOfWeek != DayOfWeek.Saturday && ngay.DayOfWeek != DayOfWeek.Sunday && !_ngayLe.Contains(ngay.Date);

    /// <summary>Số ngày làm việc trong (batDau, ketThuc]. Âm nếu ketThuc &lt; batDau.</summary>
    public int Dem(DateTime batDau, DateTime ketThuc)
    {
        if (ketThuc.Date < batDau.Date) return -Dem(ketThuc, batDau);
        var dem = 0;
        for (var d = batDau.Date.AddDays(1); d <= ketThuc.Date; d = d.AddDays(1))
            if (LaNgayLamViec(d)) dem++;
        return dem;
    }

    /// <summary>Ngày làm việc thứ soNgay sau batDau (hạn chót).</summary>
    public DateTime Cong(DateTime batDau, int soNgay)
    {
        var d = batDau.Date;
        var dem = 0;
        while (dem < soNgay)
        {
            d = d.AddDays(1);
            if (LaNgayLamViec(d)) dem++;
        }
        return d;
    }
}
