using System.ComponentModel.DataAnnotations;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Models;

public class KetQuaHtrlViewModel
{
    [Required(ErrorMessage = "Chọn hoặc nhập mã học viên")]
    [Display(Name = "Mã học viên")]
    public string MaHV { get; set; } = "";

    public string? HoTen { get; set; }
    public string? DonVi { get; set; }

    [Required(ErrorMessage = "Năm học không được để trống")]
    [RegularExpression(@"^\d{4}-\d{4}$", ErrorMessage = "Năm học dạng yyyy-yyyy (vd 2025-2026)")]
    [Display(Name = "Năm học")]
    public string NamHoc { get; set; } = "2025-2026";

    [Range(1, 2, ErrorMessage = "Học kỳ chỉ nhận 1 hoặc 2")]
    [Display(Name = "Học kỳ")]
    public byte HocKy { get; set; } = 2;

    [Range(0, 10, ErrorMessage = "Điểm TB phải từ 0 đến 10")]
    [Display(Name = "Điểm trung bình")]
    public decimal? DiemTB { get; set; }

    public string? XepLoaiHT { get; set; }

    [Display(Name = "Xếp loại rèn luyện")]
    public string? XepLoaiRL { get; set; } = "Tốt";

    [Display(Name = "Khen thưởng")]
    public string? KhenThuong { get; set; }

    [Display(Name = "Hình thức kỷ luật (được mã hóa)")]
    public string? HinhThucKyLuat { get; set; }

    [Display(Name = "Ngày hết thời hạn kỷ luật")]
    [DataType(DataType.Date)]
    public DateTime? NgayHetKyLuat { get; set; }

    [Range(0, 10, ErrorMessage = "Điểm NLCH phải từ 0 đến 10")]
    [Display(Name = "Điểm năng lực chỉ huy")]
    public decimal? DiemNLCH { get; set; }

    public string? XepLoaiNLCH { get; set; }
}

public record UngVienNguonViewModel(
    string MaHV,
    string HoTen,
    string Lop,
    string DonVi,
    decimal? DiemTB,
    decimal? DiemNLCH,
    string? XepLoaiRL,
    bool DuocChon,
    string DanhGiaMacDinh,
    string DeXuatMacDinh);

public class LapDanhSachNguonViewModel
{
    [Required(ErrorMessage = "Số danh sách không được để trống")]
    [StringLength(15)]
    [Display(Name = "Số danh sách nguồn")]
    public string SoDS { get; set; } = "";

    [Display(Name = "Ngày lập")]
    [DataType(DataType.Date)]
    public DateTime NgayLap { get; set; } = DateTime.Today;

    [Required]
    [Display(Name = "Năm học")]
    public string NamHoc { get; set; } = "2025-2026";

    [Range(1, 12)]
    [Display(Name = "Đợt xét")]
    public byte DotXet { get; set; } = 1;

    [Required]
    [Display(Name = "Đơn vị")]
    public string DonVi { get; set; } = "";

    [Display(Name = "Tiêu chí áp dụng")]
    public string MaTC { get; set; } = "";

    public List<UngVienNguonDong> UngVien { get; set; } = [];
}

public class UngVienNguonDong
{
    public bool Chon { get; set; }
    public string MaHV { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string Lop { get; set; } = "";
    public decimal? DiemTB { get; set; }
    public decimal? DiemNLCH { get; set; }
    public string? XepLoaiRL { get; set; }
    public string? DanhGia { get; set; }
    public string? DeXuat { get; set; }
}

public class XetThongQuaNguonViewModel
{
    public string SoDS { get; set; } = "";
    public string DonVi { get; set; } = "";
    public string NamHoc { get; set; } = "";
    public byte? DotXet { get; set; }
    public int SoPhienBan { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập ý kiến kết luận của chi bộ")]
    [Display(Name = "Ý kiến chi bộ")]
    public string YKienChiBo { get; set; } = "";

    [Display(Name = "Ngày thông qua")]
    [DataType(DataType.Date)]
    public DateTime NgayThongQua { get; set; } = DateTime.Today;
}
