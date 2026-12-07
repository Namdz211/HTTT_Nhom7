using System.Security.Cryptography;
using System.Text;

namespace QuanLyHoSoPhatTrienDang.Services.BaoMat;

/// <summary>Hàm băm dùng chung: SHA-256 và HMAC-SHA256, kết quả hex chữ thường 64 ký tự.</summary>
public static class Bam
{
    public static string Sha256Hex(string noiDung) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(noiDung))).ToLowerInvariant();

    public static string HmacSha256Hex(byte[] khoa, string noiDung) =>
        Convert.ToHexString(HMACSHA256.HashData(khoa, Encoding.UTF8.GetBytes(noiDung))).ToLowerInvariant();
}
