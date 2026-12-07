using System.Globalization;
using System.Text;

namespace QuanLyHoSoPhatTrienDang.Services;

public record LoiDongCsv(int SoDong, string NoiDungLoi);
public record KetQuaNhapLo(int TongDong, int ThanhCong, List<LoiDongCsv> LoiDong)
{
    public int SoLoi => LoiDong.Count;
}

/// <summary>
/// Dịch vụ đọc CSV dùng chung (hỗ trợ UTF-8 có/không BOM, dấu ngoặc kép, báo lỗi từng dòng).
/// </summary>
public class NhapLoCsvService
{
    public static List<string[]> DocCsv(Stream stream, bool boQuaTieuDe = true)
    {
        var ketQua = new List<string[]>();
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var laDongDau = true;
        while (!reader.EndOfStream)
        {
            var line = reader.ReadLine();
            if (line == null) break;
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (laDongDau)
            {
                laDongDau = false;
                if (boQuaTieuDe) continue;
            }
            ketQua.Add(TachDongCsv(line));
        }
        return ketQua;
    }

    public static string[] TachDongCsv(string dong)
    {
        var cot = new List<string>();
        var sb = new StringBuilder();
        var trongNgoac = false;
        for (var i = 0; i < dong.Length; i++)
        {
            var c = dong[i];
            if (c == '"')
            {
                if (trongNgoac && i + 1 < dong.Length && dong[i + 1] == '"')
                {
                    sb.Append('"');
                    i++;
                }
                else
                {
                    trongNgoac = !trongNgoac;
                }
            }
            else if (c == ',' && !trongNgoac)
            {
                cot.Add(sb.ToString().Trim());
                sb.Clear();
            }
            else
            {
                sb.Append(c);
            }
        }
        cot.Add(sb.ToString().Trim());
        return [.. cot];
    }

    public static bool ThuPhanTichNgay(string? chuoi, out DateTime ngay)
    {
        if (string.IsNullOrWhiteSpace(chuoi))
        {
            ngay = default;
            return false;
        }
        string[] dinhDang = ["yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "yyyy/MM/dd"];
        return DateTime.TryParseExact(chuoi.Trim(), dinhDang, CultureInfo.InvariantCulture, DateTimeStyles.None, out ngay);
    }
}
