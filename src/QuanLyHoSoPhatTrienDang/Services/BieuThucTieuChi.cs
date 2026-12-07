using System.Globalization;
using System.Text;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Bộ phân tích & đánh giá biểu thức tiêu chí xét nguồn AN TOÀN (không dùng eval hay chạy mã động).
/// Hỗ trợ biến: DiemTB, DiemNLCH, XepLoaiHT, XepLoaiRL, XepLoaiNLCH.
/// Toán tử: AND, OR, NOT, ngoặc (), so sánh >=, <=, >, <, =, !=, <>.
/// </summary>
public static class BieuThucTieuChi
{
    private enum LoaiToken
    {
        DinhDanh,
        So,
        Chuoi,
        ToanTuSoSanh,
        And,
        Or,
        Not,
        MoNgoac,
        DongNgoac,
        Het
    }

    private sealed record Token(LoaiToken Loai, string GiaTri);

    private static readonly HashSet<string> BienChoPhep = new(StringComparer.OrdinalIgnoreCase)
    {
        "DiemTB", "DiemNLCH", "XepLoaiHT", "XepLoaiRL", "XepLoaiNLCH"
    };

    public static void KiemTraCuPhap(string? bieuThuc)
    {
        if (string.IsNullOrWhiteSpace(bieuThuc))
            throw new LoiNghiepVu("Biểu thức tiêu chí không được để trống.");

        var tokens = TachToken(bieuThuc);
        var parser = new Parser(tokens);
        _ = parser.ParseOr();
        if (parser.HienTai.Loai != LoaiToken.Het)
            throw new LoiNghiepVu($"Cú pháp biểu thức không hợp lệ tại '{parser.HienTai.GiaTri}'.");
    }

    public static bool DanhGia(string? bieuThuc, KETQUAHTRL kq)
    {
        if (string.IsNullOrWhiteSpace(bieuThuc)) return false;
        var tokens = TachToken(bieuThuc);
        var parser = new Parser(tokens);
        var cay = parser.ParseOr();
        if (parser.HienTai.Loai != LoaiToken.Het)
            throw new LoiNghiepVu($"Cú pháp biểu thức không hợp lệ tại '{parser.HienTai.GiaTri}'.");
        return cay(kq);
    }

    private static List<Token> TachToken(string s)
    {
        var ds = new List<Token>();
        var i = 0;
        while (i < s.Length)
        {
            var c = s[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }

            if (c == '(') { ds.Add(new(LoaiToken.MoNgoac, "(")); i++; continue; }
            if (c == ')') { ds.Add(new(LoaiToken.DongNgoac, ")")); i++; continue; }

            if (i + 1 < s.Length)
            {
                var hai = s.Substring(i, 2);
                if (hai is ">=" or "<=" or "!=" or "<>")
                {
                    ds.Add(new(LoaiToken.ToanTuSoSanh, hai));
                    i += 2;
                    continue;
                }
            }
            if (c is '>' or '<' or '=')
            {
                ds.Add(new(LoaiToken.ToanTuSoSanh, c.ToString()));
                i++;
                continue;
            }

            if (c == '\'')
            {
                i++;
                var sb = new StringBuilder();
                var dong = false;
                while (i < s.Length)
                {
                    if (s[i] == '\'' && i + 1 < s.Length && s[i + 1] == '\'')
                    {
                        sb.Append('\'');
                        i += 2;
                    }
                    else if (s[i] == '\'')
                    {
                        dong = true;
                        i++;
                        break;
                    }
                    else
                    {
                        sb.Append(s[i++]);
                    }
                }
                if (!dong) throw new LoiNghiepVu("Chuỗi trong biểu thức thiếu dấu nháy đóng '. ");
                ds.Add(new(LoaiToken.Chuoi, sb.ToString()));
                continue;
            }

            if (char.IsDigit(c))
            {
                var start = i;
                while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
                var soStr = s[start..i];
                if (!decimal.TryParse(soStr, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
                    throw new LoiNghiepVu($"Số không hợp lệ '{soStr}' trong biểu thức.");
                ds.Add(new(LoaiToken.So, soStr));
                continue;
            }

            if (char.IsLetter(c) || c == '_')
            {
                var start = i;
                while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_')) i++;
                var word = s[start..i];
                if (word.Equals("AND", StringComparison.OrdinalIgnoreCase)) ds.Add(new(LoaiToken.And, "AND"));
                else if (word.Equals("OR", StringComparison.OrdinalIgnoreCase)) ds.Add(new(LoaiToken.Or, "OR"));
                else if (word.Equals("NOT", StringComparison.OrdinalIgnoreCase)) ds.Add(new(LoaiToken.Not, "NOT"));
                else if (BienChoPhep.Contains(word)) ds.Add(new(LoaiToken.DinhDanh, word));
                else throw new LoiNghiepVu($"Tên trường hoặc từ khóa '{word}' không được phép trong biểu thức tiêu chí.");
                continue;
            }

            throw new LoiNghiepVu($"Ký tự '{c}' không hợp lệ trong biểu thức tiêu chí.");
        }
        ds.Add(new(LoaiToken.Het, ""));
        return ds;
    }

    private sealed class Parser(List<Token> tokens)
    {
        private int _pos;
        public Token HienTai => tokens[_pos];
        private Token Tiep() => tokens[_pos++];

        public Func<KETQUAHTRL, bool> ParseOr()
        {
            var left = ParseAnd();
            while (HienTai.Loai == LoaiToken.Or)
            {
                Tiep();
                var right = ParseAnd();
                var l = left;
                left = kq => l(kq) || right(kq);
            }
            return left;
        }

        private Func<KETQUAHTRL, bool> ParseAnd()
        {
            var left = ParseNot();
            while (HienTai.Loai == LoaiToken.And)
            {
                Tiep();
                var right = ParseNot();
                var l = left;
                left = kq => l(kq) && right(kq);
            }
            return left;
        }

        private Func<KETQUAHTRL, bool> ParseNot()
        {
            if (HienTai.Loai == LoaiToken.Not)
            {
                Tiep();
                var inner = ParseNot();
                return kq => !inner(kq);
            }
            return ParsePrimary();
        }

        private Func<KETQUAHTRL, bool> ParsePrimary()
        {
            if (HienTai.Loai == LoaiToken.MoNgoac)
            {
                Tiep();
                var expr = ParseOr();
                if (HienTai.Loai != LoaiToken.DongNgoac)
                    throw new LoiNghiepVu("Thiếu dấu ngoặc đóng ')' trong biểu thức.");
                Tiep();
                return expr;
            }
            return ParseSoSanh();
        }

        private Func<KETQUAHTRL, bool> ParseSoSanh()
        {
            if (HienTai.Loai != LoaiToken.DinhDanh)
                throw new LoiNghiepVu($"Mong đợi tên trường (DiemTB, DiemNLCH, XepLoaiRL...), gặp '{HienTai.GiaTri}'.");
            var tenBien = Tiep().GiaTri;

            if (HienTai.Loai != LoaiToken.ToanTuSoSanh)
                throw new LoiNghiepVu($"Thiếu toán tử so sánh sau '{tenBien}'.");
            var op = Tiep().GiaTri;

            var laTruongSo = tenBien.Equals("DiemTB", StringComparison.OrdinalIgnoreCase) ||
                             tenBien.Equals("DiemNLCH", StringComparison.OrdinalIgnoreCase);

            if (laTruongSo)
            {
                if (HienTai.Loai != LoaiToken.So)
                    throw new LoiNghiepVu($"Trường số '{tenBien}' phải so sánh với giá trị số.");
                var nguong = decimal.Parse(Tiep().GiaTri, CultureInfo.InvariantCulture);
                return kq =>
                {
                    var val = tenBien.Equals("DiemTB", StringComparison.OrdinalIgnoreCase) ? kq.DiemTB : kq.DiemNLCH;
                    if (!val.HasValue) return false;
                    return op switch
                    {
                        ">=" => val.Value >= nguong,
                        "<=" => val.Value <= nguong,
                        ">" => val.Value > nguong,
                        "<" => val.Value < nguong,
                        "=" => val.Value == nguong,
                        "!=" or "<>" => val.Value != nguong,
                        _ => false
                    };
                };
            }

            if (HienTai.Loai != LoaiToken.Chuoi)
                throw new LoiNghiepVu($"Trường chuỗi '{tenBien}' phải so sánh với hằng chuỗi trong nháy đơn '...'.");
            if (op is not ("=" or "!=" or "<>"))
                throw new LoiNghiepVu($"Trường chuỗi '{tenBien}' chỉ hỗ trợ toán tử '=' hoặc '!='.");
            var mucTieu = Tiep().GiaTri;
            return kq =>
            {
                var val = tenBien.ToLowerInvariant() switch
                {
                    "xeploaiht" => kq.XepLoaiHT,
                    "xeploairl" => kq.XepLoaiRL,
                    "xeploainlch" => kq.XepLoaiNLCH,
                    _ => null
                };
                var bangNhau = string.Equals(val?.Trim(), mucTieu.Trim(), StringComparison.OrdinalIgnoreCase);
                return op == "=" ? bangNhau : !bangNhau;
            };
        }
    }
}
