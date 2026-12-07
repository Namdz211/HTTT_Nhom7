namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Tự động tính Xếp loại học tập và Xếp loại năng lực chỉ huy theo ngưỡng trong bảng THAMSO.
/// </summary>
public class XepLoaiService(ThamSoService thamSo)
{
    public string? TinhXepLoaiHT(decimal? diemTB)
    {
        if (!diemTB.HasValue) return null;
        var xs = thamSo.LayDecimal("XEPLOAI_XUATSAC", 9.0m);
        var gioi = thamSo.LayDecimal("XEPLOAI_GIOI", 8.0m);
        var kha = thamSo.LayDecimal("XEPLOAI_KHA", 7.0m);
        var tb = thamSo.LayDecimal("XEPLOAI_TB", 5.0m);

        var d = diemTB.Value;
        if (d >= xs) return "Xuất sắc";
        if (d >= gioi) return "Giỏi";
        if (d >= kha) return "Khá";
        if (d >= tb) return "Trung bình";
        return "Yếu";
    }

    public string? TinhXepLoaiNLCH(decimal? diemNLCH)
    {
        if (!diemNLCH.HasValue) return null;
        var tot = thamSo.LayDecimal("NLCH_TOT", 8.0m);
        var kha = thamSo.LayDecimal("NLCH_KHA", 6.5m);

        var d = diemNLCH.Value;
        if (d >= tot) return "Tốt";
        if (d >= kha) return "Khá";
        return "Trung bình";
    }
}
