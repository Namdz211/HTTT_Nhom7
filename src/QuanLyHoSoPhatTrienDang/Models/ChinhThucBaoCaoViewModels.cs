using System.ComponentModel.DataAnnotations;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Models;

public class QuyetDinhChinhThucViewModel
{
    public string SoNQDUCT { get; set; } = "";
    public string SoNQCT { get; set; } = "";
    public string MaHV { get; set; } = "";
    public string HoTenHV { get; set; } = "";
    public int SoPhienBan { get; set; }

    [Required(ErrorMessage = "Nhập số quyết định công nhận chính thức")]
    [Display(Name = "Số quyết định công nhận chính thức")]
    public string SoQDChinhThuc { get; set; } = "";

    [Display(Name = "Ngày quyết định công nhận chính thức")]
    [DataType(DataType.Date)]
    public DateTime NgayQDChinhThuc { get; set; } = DateTime.Today;
}

public class BaoCaoTongHopViewModel
{
    public string NamHoc { get; set; } = "2025-2026";
    public string? YKienBaoCao { get; set; }
    public List<BaoCaoDonViDong> TheoDonVi { get; set; } = [];
    public ThongKeTonKhau HoSoTon { get; set; } = new(0, 0, 0, 0);
}

public class LapKeHoachViewModel
{
    [Required(ErrorMessage = "Nhập mã kế hoạch")]
    [StringLength(15)]
    [Display(Name = "Mã kế hoạch")]
    public string MaKH { get; set; } = "";

    [Required]
    [Display(Name = "Năm học")]
    public string NamHoc { get; set; } = "2026-2027";

    [Required]
    [Display(Name = "Đơn vị")]
    public string DonVi { get; set; } = "";

    [Range(0, 1000)]
    [Display(Name = "Chỉ tiêu nguồn")]
    public short ChiTieuNguon { get; set; } = 15;

    [Range(0, 1000)]
    [Display(Name = "Chỉ tiêu kết nạp")]
    public short ChiTieuKetNap { get; set; } = 8;

    public List<ChiTietKeHoachDong> ChiTiet { get; set; } = [];
}

public class ChiTietKeHoachDong
{
    public bool Chon { get; set; }
    public string MaHV { get; set; } = "";
    public string HoTen { get; set; } = "";
    public DateTime? MocBoiDuong { get; set; }
    public DateTime? MocNopHoSo { get; set; }
    public DateTime? MocThamTra { get; set; }
    public DateTime? MocXetKetNap { get; set; }
    public DateTime? MocQuyetDinh { get; set; }
}
