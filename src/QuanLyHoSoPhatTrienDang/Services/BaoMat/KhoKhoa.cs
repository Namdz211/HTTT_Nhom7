using System.Security.Cryptography;

namespace QuanLyHoSoPhatTrienDang.Services.BaoMat;

/// <summary>
/// Kho khóa tệp cục bộ, NẰM NGOÀI CSDL và ngoài thư mục web (mục 11.2 RT1).
/// Đường dẫn thư mục lấy từ cấu hình "BaoMat:ThuMucKhoa" (appsettings / User Secrets);
/// mặc định %LOCALAPPDATA%\QLHoSoPhatTrienDang\khoa.
/// Hai khóa 256 bit: aes.key (mã hóa trường nhạy cảm), hmac.key (giả danh hóa BiDanh).
/// </summary>
public class KhoKhoa
{
    public const string TenKhoaAes = "aes.key";
    public const string TenKhoaHmac = "hmac.key";
    public string ThuMuc { get; }

    public KhoKhoa(string? thuMuc)
    {
        ThuMuc = string.IsNullOrWhiteSpace(thuMuc)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QLHoSoPhatTrienDang", "khoa")
            : Environment.ExpandEnvironmentVariables(thuMuc);
    }

    public byte[] KhoaAes => Doc(TenKhoaAes);
    public byte[] KhoaHmac => Doc(TenKhoaHmac);

    public bool DaCoKhoa => File.Exists(Path.Combine(ThuMuc, TenKhoaAes)) && File.Exists(Path.Combine(ThuMuc, TenKhoaHmac));

    /// <summary>Tạo khóa lần đầu. KHÔNG ghi đè khóa cũ (mất khóa = mất dữ liệu đã mã hóa).</summary>
    public IReadOnlyList<string> TaoKhoaNeuChuaCo()
    {
        Directory.CreateDirectory(ThuMuc);
        var daTao = new List<string>();
        foreach (var ten in new[] { TenKhoaAes, TenKhoaHmac })
        {
            var duongDan = Path.Combine(ThuMuc, ten);
            if (File.Exists(duongDan)) continue;
            File.WriteAllText(duongDan, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
            daTao.Add(duongDan);
        }
        return daTao;
    }

    private byte[] Doc(string ten)
    {
        var duongDan = Path.Combine(ThuMuc, ten);
        if (!File.Exists(duongDan))
            throw new InvalidOperationException($"Chưa có tệp khóa {ten} trong {ThuMuc}. Chạy: dotnet run -- tao-khoa");
        var khoa = Convert.FromBase64String(File.ReadAllText(duongDan).Trim());
        if (khoa.Length != 32) throw new InvalidOperationException($"Tệp khóa {ten} không đủ 256 bit");
        return khoa;
    }
}
