namespace QuanLyHoSoPhatTrienDang.Services.BaoMat;

/// <summary>
/// Danh sách trường nhạy cảm phải mã hóa (mục 11.2 RT1, CLAUDE.md), kèm độ dài BẢN RÕ tối đa theo từ điển.
/// Dùng chung cho: mã hóa khi lưu, che trong nhật ký, che với R*, xóa sau thời hạn lưu trữ.
/// </summary>
public static class TruongNhayCam
{
    public static readonly IReadOnlyDictionary<(string Bang, string Truong), int> DanhSach =
        new Dictionary<(string, string), int>
        {
            [("LYLICH", "TonGiao")] = 30,
            [("LYLICH", "NoiO")] = 200,
            [("LYLICH", "LichSuBanThan")] = int.MaxValue,
            [("CT_LYLICH", "TonGiaoTN")] = 30,
            [("CT_LYLICH", "LichSuChinhTri")] = int.MaxValue,
            [("CT_LYLICH", "NoiO")] = 200,
            [("CT_PHIEUXACMINH", "NoiDungXM")] = 1000,
            [("KETQUAHTRL", "HinhThucKyLuat")] = 100,
        };

    public static bool La(string bang, string truong) => DanhSach.ContainsKey((bang, truong));

    public static IEnumerable<string> CuaBang(string bang) =>
        DanhSach.Keys.Where(k => k.Bang == bang).Select(k => k.Truong);
}
