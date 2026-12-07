namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>Người dùng đang thao tác (lấy từ phiên đăng nhập hoặc tác vụ nền).</summary>
public interface INguoiDungHienTai
{
    bool DaDangNhap { get; }
    string MaND { get; }
    string TenDangNhap { get; }
    string MaNhom { get; }
    /// <summary>NULL = toàn Học viện (chỉ CBT, Quản trị – MAU_THUAN E2).</summary>
    string? PhamViDonVi { get; }
    /// <summary>Mã học viên của tài khoản nhóm Học viên.</summary>
    string? MaHV { get; }
}

/// <summary>Tài khoản hệ thống cho tác vụ nền (MAU_THUAN E7).</summary>
public class NguoiDungHeThong : INguoiDungHienTai
{
    public const string Ma = "ND00000000";
    public bool DaDangNhap => true;
    public string MaND => Ma;
    public string TenDangNhap => "hethong";
    public string MaNhom => "QTR";
    public string? PhamViDonVi => null;
    public string? MaHV => null;
}

/// <summary>Người dùng cố định (dùng trong test và công cụ dòng lệnh).</summary>
public record NguoiDungCoDinh(string MaND, string MaNhom, string? PhamViDonVi = null, string? MaHV = null,
    string TenDangNhap = "test") : INguoiDungHienTai
{
    public bool DaDangNhap => true;
}
