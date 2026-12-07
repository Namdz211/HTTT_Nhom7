using QuanLyHoSoPhatTrienDang.Services.BaoMat;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Giả danh hóa khi xuất thống kê (mục 11.2 RT4): BiDanh = HMAC-SHA256(hmac.key, MaHV).
/// </summary>
public class GiaDanhService(KhoKhoa khoKhoa)
{
    public string TaoBiDanh(string maHV)
    {
        var hex = Bam.HmacSha256Hex(khoKhoa.KhoaHmac, maHV.Trim());
        return "BD-" + hex[..16].ToUpperInvariant();
    }
}
