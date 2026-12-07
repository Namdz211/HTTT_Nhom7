using System.Security.Cryptography;
using System.Text;

namespace QuanLyHoSoPhatTrienDang.Services.BaoMat;

/// <summary>
/// Băm mật khẩu PBKDF2-HMAC-SHA256. Định dạng lưu NGUOIDUNG.MatKhauHash CHAR(97):
/// salt_hex (16 byte = 32 ký tự) + '$' + hash_hex (32 byte = 64 ký tự).
/// Số vòng lặp cố định vì định dạng 97 ký tự không chứa số vòng (MAU_THUAN E1).
/// </summary>
public static class MatKhau
{
    public const int SoVongLap = 600_000;
    private const int DoDaiSalt = 16;
    private const int DoDaiBam = 32;

    public static string Bam(string matKhau)
    {
        var salt = RandomNumberGenerator.GetBytes(DoDaiSalt);
        return Convert.ToHexString(salt).ToLowerInvariant() + "$" + Convert.ToHexString(Tinh(matKhau, salt)).ToLowerInvariant();
    }

    public static bool KiemTra(string matKhau, string? daLuu)
    {
        if (string.IsNullOrEmpty(daLuu)) return false;
        var phan = daLuu.Trim().Split('$');
        if (phan.Length != 2 || phan[0].Length != DoDaiSalt * 2 || phan[1].Length != DoDaiBam * 2) return false;
        byte[] salt, bam;
        try { salt = Convert.FromHexString(phan[0]); bam = Convert.FromHexString(phan[1]); }
        catch (FormatException) { return false; }
        // So sánh thời gian hằng để không lộ thông tin qua thời gian phản hồi
        return CryptographicOperations.FixedTimeEquals(Tinh(matKhau, salt), bam);
    }

    private static byte[] Tinh(string matKhau, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(matKhau), salt, SoVongLap, HashAlgorithmName.SHA256, DoDaiBam);
}
