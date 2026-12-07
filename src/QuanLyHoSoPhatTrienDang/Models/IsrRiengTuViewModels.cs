using System.ComponentModel.DataAnnotations;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Models;

public class NhatKyFilterViewModel
{
    public string? MaND { get; set; }
    public string? BangDuLieu { get; set; }
    public string? HanhDong { get; set; }
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
    public int Trang { get; set; } = 1;
    public int TongTrang { get; set; } = 1;
    public int TongSo { get; set; }
    public List<NHATKYTHAOTAC> DanhSach { get; set; } = [];
}

public class ToanVenDuLieuViewModel
{
    public KetQuaKiemTraChuoi? KetQuaChuoi { get; set; }
    public Dictionary<string, List<string>>? KetQuaMaKiemTra { get; set; }
}

public class GuiYeuCauDieuChinhViewModel
{
    [Required]
    [Display(Name = "Mã học viên")]
    public string MaHV { get; set; } = "";

    [Required(ErrorMessage = "Chọn bảng dữ liệu")]
    [Display(Name = "Bảng dữ liệu")]
    public string BangDuLieu { get; set; } = "LYLICH";

    [Required(ErrorMessage = "Nhập khóa bản ghi (vd: Số lý lịch, Số đơn...)")]
    [Display(Name = "Mã bản ghi")]
    public string MaBanGhi { get; set; } = "";

    [Required(ErrorMessage = "Nhập tên trường cần điều chỉnh")]
    [Display(Name = "Trường dữ liệu")]
    public string TruongDuLieu { get; set; } = "";

    [Required(ErrorMessage = "Nhập nội dung đề nghị điều chỉnh")]
    [Display(Name = "Nội dung đề nghị")]
    public string NoiDungDeNghi { get; set; } = "";
}

public class HoSoCuaToiViewModel
{
    public HOCVIEN HocVien { get; set; } = null!;
    public List<KETQUAHTRL> KetQua { get; set; } = [];
    public GIAYCNBD? GiayBoiDuong { get; set; }
    public DONXIN? DonXin { get; set; }
    public LyLichNhapViewModel? LyLich { get; set; }
    public DANGVIEN? DangVien { get; set; }
    public List<YEUCAUDIEUCHINH> YeuCau { get; set; } = [];
}
