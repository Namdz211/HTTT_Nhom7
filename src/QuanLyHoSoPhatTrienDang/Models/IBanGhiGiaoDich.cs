namespace QuanLyHoSoPhatTrienDang.Models;

/// <summary>
/// 7 trường kiểm soát của bảng giao dịch (mục 4.3 + SoPhienBan – MAU_THUAN C1).
/// TrangThaiDuyet: 0 nháp, 1 đã nhập, 2 đã thẩm định, 3 đã duyệt – khóa.
/// </summary>
public interface IBanGhiGiaoDich
{
    byte TrangThaiDuyet { get; set; }
    string? NguoiTao { get; set; }
    DateTime NgayTao { get; set; }
    string? NguoiSua { get; set; }
    DateTime? NgaySua { get; set; }
    string? MaKiemTra { get; set; }
    int SoPhienBan { get; set; }
}

/// <summary>Hằng số trạng thái duyệt dùng chung.</summary>
public static class TrangThaiDuyet
{
    public const byte Nhap = 0;
    public const byte DaNhap = 1;
    public const byte DaThamDinh = 2;
    public const byte DaDuyet = 3;

    public static string Ten(byte? giaTri) => giaTri switch
    {
        0 => "Nháp",
        1 => "Đã nhập",
        2 => "Đã thẩm định",
        3 => "Đã duyệt – khóa",
        _ => "—"
    };
}
