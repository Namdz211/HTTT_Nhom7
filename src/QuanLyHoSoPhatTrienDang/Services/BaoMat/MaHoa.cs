using System.Security.Cryptography;
using System.Text;

namespace QuanLyHoSoPhatTrienDang.Services.BaoMat;

/// <summary>
/// Mã hóa trường nhạy cảm AES-256-GCM (mục 11.2 RT1).
/// Bản mã lưu dạng Base64: "nonce.tag.cipher" (nonce 12 byte ngẫu nhiên, tag 16 byte).
/// AAD = TenBang|KhoaBanGhi|TenTruong (MAU_THUAN F3): tráo bản mã sang bản ghi/trường khác sẽ bị từ chối.
/// </summary>
public class MaHoa(KhoKhoa khoKhoa)
{
    private const int DoDaiNonce = 12;
    private const int DoDaiTag = 16;

    public static string Aad(string tenBang, string khoaBanGhi, string tenTruong) => $"{tenBang}|{khoaBanGhi}|{tenTruong}";

    public string? MaHoaChuoi(string? banRo, string aad)
    {
        if (banRo == null) return null;
        var nonce = RandomNumberGenerator.GetBytes(DoDaiNonce);
        var duLieu = Encoding.UTF8.GetBytes(banRo);
        var banMa = new byte[duLieu.Length];
        var tag = new byte[DoDaiTag];
        using var aes = new AesGcm(khoKhoa.KhoaAes, DoDaiTag);
        aes.Encrypt(nonce, duLieu, banMa, tag, Encoding.UTF8.GetBytes(aad));
        return $"{Convert.ToBase64String(nonce)}.{Convert.ToBase64String(tag)}.{Convert.ToBase64String(banMa)}";
    }

    /// <summary>Giải mã; ném CryptographicException nếu sai khóa, sai AAD hoặc bản mã bị sửa.</summary>
    public string? GiaiMaChuoi(string? giaTriLuu, string aad)
    {
        if (giaTriLuu == null) return null;
        var phan = giaTriLuu.Split('.');
        if (phan.Length != 3) throw new CryptographicException("Giá trị không phải bản mã hợp lệ");
        var nonce = Convert.FromBase64String(phan[0]);
        var tag = Convert.FromBase64String(phan[1]);
        var banMa = Convert.FromBase64String(phan[2]);
        var banRo = new byte[banMa.Length];
        using var aes = new AesGcm(khoKhoa.KhoaAes, DoDaiTag);
        aes.Decrypt(nonce, banMa, tag, banRo, Encoding.UTF8.GetBytes(aad));
        return Encoding.UTF8.GetString(banRo);
    }

    /// <summary>Nhận dạng giá trị đã là bản mã (để không mã hóa hai lần).</summary>
    public static bool LaBanMa(string? giaTri)
    {
        if (string.IsNullOrEmpty(giaTri)) return false;
        var phan = giaTri.Split('.');
        return phan.Length == 3 && phan[0].Length == 16 && phan[1].Length == 24;
    }
}
