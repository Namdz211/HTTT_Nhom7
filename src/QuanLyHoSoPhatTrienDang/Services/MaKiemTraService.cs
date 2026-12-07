using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// MaKiemTra = SHA-256 (hex 64) trên các trường nghiệp vụ theo THỨ TỰ CỐ ĐỊNH dưới đây,
/// cộng TrangThaiDuyet, cộng các dòng con (nếu bảng có bảng chi tiết – MAU_THUAN C5).
/// Tính trên giá trị đang lưu (trường mã hóa là bản mã – MAU_THUAN C6).
/// </summary>
public class MaKiemTraService(AppDbContext db)
{
    /// <summary>Danh sách trường nghiệp vụ từng bảng giao dịch, đúng thứ tự từ điển dữ liệu (mục 3.3).</summary>
    public static readonly IReadOnlyDictionary<string, string[]> TruongCuaBang = new Dictionary<string, string[]>
    {
        ["DSNGUON"] = ["SoDS", "NgayLap", "NamHoc", "DotXet", "DonVi", "YKienChiBo", "NgayThongQua"],
        ["GIAYCNBD"] = ["SoGiayCN", "MaHV", "NgayCap", "TuNgay", "DenNgay", "XepLoai", "CoQuanCap"],
        ["DONXIN"] = ["SoDon", "MaHV", "NgayLamDon", "NhanThuc", "NgayTiepNhan", "CoBanSaoCCCD", "CoBanSaoKhaiSinh", "CoPhieuTTDauVao"],
        ["LYLICH"] = ["SoLyLich", "MaHV", "NgayKhai", "DanToc", "TonGiao", "QueQuan", "NoiO", "TrinhDoHocVan", "LichSuBanThan", "KetLuanThamTra", "NgayThamTra"],
        ["NQGIOITHIEUDOAN"] = ["SoNQDoan", "MaHV", "NgayHop", "ToChucDoan", "TongSoUyVien", "SoCoMat", "SoTanThanh", "NoiDungGioiThieu", "NgayTiepNhan"],
        ["PHIEUXACMINH"] = ["SoPhieuXM", "SoLyLich", "NgayXacMinh", "DiaDiem", "NguoiXacMinh", "NguoiCungCap", "ChucVuNguoiCC", "YKienXacNhan"],
        ["TONGHOPYKIEN"] = ["SoBanTH", "MaHV", "NgayTongHop", "ToChucDoanThe", "SoThamGia", "SoTanThanh", "UuDiem", "KhuyetDiem", "YKienChiUyNoiCT", "NgayChiUyNX"],
        ["NQKETNAP"] = ["SoNQ", "MaHV", "MaDVGiupDo", "NgayHop", "TongSoDV", "SoCoMat", "SoTanThanh", "NoiDung", "KetQuaThamDinh", "NgayLeKetNap"],
        ["NQDANGUYKN"] = ["SoNQDU", "SoNQ", "NgayHop", "TongSoCapUy", "SoCoMat", "SoTanThanh", "NoiDung", "SoQDKetNap", "NgayQDKetNap"],
        ["BANTUKD"] = ["SoBanKD", "MaHV", "NgayViet", "UuDiem", "KhuyetDiem", "PhuongHuong", "TuDanhGia"],
        ["BANNHANXET"] = ["SoBanNX", "MaDV", "MaHV", "NgayLap", "UuDiem", "KhuyetDiem", "YKienDeNghi"],
        ["TONGHOPYKIENDB"] = ["SoBanTHDB", "MaHV", "NgayTongHop", "ToChucDoanThe", "SoThamGia", "SoTanThanh", "UuDiem", "KhuyetDiem", "YKienChiUyNoiCT"],
        ["NQCHINHTHUC"] = ["SoNQCT", "SoNQ", "NgayHop", "TongSoDV", "SoCoMat", "SoTanThanh", "NoiDung"],
        ["NQDANGUYCT"] = ["SoNQDUCT", "SoNQCT", "NgayHop", "TongSoCapUy", "SoCoMat", "SoTanThanh", "KetQuaThamDinh", "NoiDung", "SoQDChinhThuc", "NgayQDChinhThuc"],
        // Bảng chi tiết (gộp vào mã của bản ghi cha)
        ["CT_DSNGUON"] = ["SoDS", "MaHV", "DanhGia", "DeXuat"],
        ["CT_LYLICH"] = ["SoLyLich", "STT", "HoTenTN", "QuanHe", "NamSinh", "QueQuanTN", "NoiO", "NgheNghiep", "DanTocTN", "TonGiaoTN", "HoanCanhKT", "LichSuChinhTri"],
        ["CT_PHIEUXACMINH"] = ["SoPhieuXM", "STT", "HoTenTN", "QuanHe", "NoiDungXM", "KetQuaXM"],
    };

    /// <summary>Chuỗi chuẩn hóa của một bản ghi: "Truong=GiaTri" mỗi dòng.</summary>
    public static string ChuanHoa(string bang, object banGhi)
    {
        var sb = new StringBuilder();
        foreach (var truong in TruongCuaBang[bang])
            sb.Append(truong).Append('=').Append(GiaTri(banGhi.GetType().GetProperty(truong)!.GetValue(banGhi))).Append('\n');
        return sb.ToString();
    }

    public static string Tinh(string bang, IBanGhiGiaoDich banGhi, IEnumerable<object>? cacDongCon = null, string? bangCon = null)
    {
        var sb = new StringBuilder(ChuanHoa(bang, banGhi));
        sb.Append("TrangThaiDuyet=").Append(banGhi.TrangThaiDuyet).Append('\n');
        if (cacDongCon != null && bangCon != null)
            foreach (var con in cacDongCon.Select(c => ChuanHoa(bangCon, c)).OrderBy(c => c, StringComparer.Ordinal))
                sb.Append('#').Append(bangCon).Append('\n').Append(con);
        return Bam.Sha256Hex(sb.ToString());
    }

    private static string GiaTri(object? v) => v switch
    {
        null => "<null>",
        DateTime d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        bool b => b ? "1" : "0",
        decimal m => m.ToString("0.####", CultureInfo.InvariantCulture),
        string s => s.TrimEnd(),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => v.ToString() ?? ""
    };

    public static string? BangConCua(string bang) => bang switch
    {
        "DSNGUON" => "CT_DSNGUON",
        "LYLICH" => "CT_LYLICH",
        "PHIEUXACMINH" => "CT_PHIEUXACMINH",
        _ => null
    };

    /// <summary>Lấy các dòng con của bản ghi cha (để tính mã).</summary>
    public async Task<List<object>> DongConAsync(string bang, string khoa) => bang switch
    {
        "DSNGUON" => (await db.CT_DSNGUON.AsNoTracking().Where(c => c.SoDS == khoa).ToListAsync()).Cast<object>().ToList(),
        "LYLICH" => (await db.CT_LYLICH.AsNoTracking().Where(c => c.SoLyLich == khoa).ToListAsync()).Cast<object>().ToList(),
        "PHIEUXACMINH" => (await db.CT_PHIEUXACMINH.AsNoTracking().Where(c => c.SoPhieuXM == khoa).ToListAsync()).Cast<object>().ToList(),
        _ => []
    };

    /// <summary>Quét toàn bảng, trả danh sách khóa bản ghi có MaKiemTra sai (bị sửa ngoài ứng dụng).</summary>
    public async Task<List<string>> KiemTraBangAsync(string bang)
    {
        var sai = new List<string>();
        var bangCon = BangConCua(bang);
        foreach (var (khoa, banGhi) in await TaiBangAsync(bang))
        {
            var con = bangCon == null ? null : await DongConAsync(bang, khoa);
            if (banGhi.MaKiemTra != Tinh(bang, banGhi, con, bangCon)) sai.Add(khoa);
        }
        return sai;
    }

    public static IEnumerable<string> CacBangGiaoDich => TruongCuaBang.Keys.Where(k => !k.StartsWith("CT_"));

    private async Task<List<(string Khoa, IBanGhiGiaoDich BanGhi)>> TaiBangAsync(string bang)
    {
        async Task<List<(string, IBanGhiGiaoDich)>> Tai<T>(IQueryable<T> q, Func<T, string> khoa) where T : class, IBanGhiGiaoDich =>
            (await q.AsNoTracking().ToListAsync()).Select(x => (khoa(x), (IBanGhiGiaoDich)x)).ToList();
        return bang switch
        {
            "DSNGUON" => await Tai(db.DSNGUON, x => x.SoDS),
            "GIAYCNBD" => await Tai(db.GIAYCNBD, x => x.SoGiayCN),
            "DONXIN" => await Tai(db.DONXIN, x => x.SoDon),
            "LYLICH" => await Tai(db.LYLICH, x => x.SoLyLich),
            "NQGIOITHIEUDOAN" => await Tai(db.NQGIOITHIEUDOAN, x => x.SoNQDoan),
            "PHIEUXACMINH" => await Tai(db.PHIEUXACMINH, x => x.SoPhieuXM),
            "TONGHOPYKIEN" => await Tai(db.TONGHOPYKIEN, x => x.SoBanTH),
            "NQKETNAP" => await Tai(db.NQKETNAP, x => x.SoNQ),
            "NQDANGUYKN" => await Tai(db.NQDANGUYKN, x => x.SoNQDU),
            "BANTUKD" => await Tai(db.BANTUKD, x => x.SoBanKD),
            "BANNHANXET" => await Tai(db.BANNHANXET, x => x.SoBanNX),
            "TONGHOPYKIENDB" => await Tai(db.TONGHOPYKIENDB, x => x.SoBanTHDB),
            "NQCHINHTHUC" => await Tai(db.NQCHINHTHUC, x => x.SoNQCT),
            "NQDANGUYCT" => await Tai(db.NQDANGUYCT, x => x.SoNQDUCT),
            _ => throw new ArgumentException($"Bảng {bang} không có MaKiemTra")
        };
    }
}
