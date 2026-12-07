namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Lưu và đọc tệp quét văn bản/nghị quyết ở thư mục NGOÀI wwwroot, kiểm tra phần mở rộng và dung lượng.
/// </summary>
public class TepQuetService(IConfiguration configuration)
{
    public const long DungLuongToiDa = 10 * 1024 * 1024; // 10 MB
    private static readonly HashSet<string> DuoiHopLe = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".jpg", ".jpeg", ".png"
    };

    public string ThuMucLuu
    {
        get
        {
            var cauHinh = configuration["BaoMat:ThuMucTepQuet"];
            return string.IsNullOrWhiteSpace(cauHinh)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QLHoSoPhatTrienDang", "tepdinhkem")
                : Environment.ExpandEnvironmentVariables(cauHinh);
        }
    }

    public async Task<string> LuuTepAsync(IFormFile tep, string loai, string maBanGhi)
    {
        if (tep.Length == 0)
            throw new LoiNghiepVu("Tệp đính kèm rỗng.");
        if (tep.Length > DungLuongToiDa)
            throw new LoiNghiepVu("Dung lượng tệp vượt quá 10 MB.");

        var ext = Path.GetExtension(tep.FileName);
        if (string.IsNullOrEmpty(ext) || !DuoiHopLe.Contains(ext))
            throw new LoiNghiepVu("Chỉ chấp nhận tệp định dạng PDF, JPG, JPEG hoặc PNG.");

        Directory.CreateDirectory(ThuMucLuu);
        var tenAnToan = $"{loai}_{Sanitize(maBanGhi)}{ext.ToLowerInvariant()}";
        var duongDan = Path.Combine(ThuMucLuu, tenAnToan);
        using var fs = File.Create(duongDan);
        await tep.CopyToAsync(fs);
        return tenAnToan;
    }

    public string? TimTep(string loai, string maBanGhi)
    {
        if (!Directory.Exists(ThuMucLuu)) return null;
        var tienTo = $"{loai}_{Sanitize(maBanGhi)}";
        foreach (var ext in DuoiHopLe)
        {
            var path = Path.Combine(ThuMucLuu, tienTo + ext);
            if (File.Exists(path)) return path;
        }
        return null;
    }

    private static string Sanitize(string ma) =>
        string.Concat(ma.Trim().Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_'));
}
