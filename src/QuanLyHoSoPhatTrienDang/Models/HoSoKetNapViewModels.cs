using System.ComponentModel.DataAnnotations;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Models;

public class LyLichNhapViewModel
{
    [Required(ErrorMessage = "Số lý lịch không được để trống")]
    [StringLength(15)]
    [Display(Name = "Số lý lịch")]
    public string SoLyLich { get; set; } = "";

    [Required(ErrorMessage = "Chọn học viên")]
    [Display(Name = "Học viên")]
    public string MaHV { get; set; } = "";

    [Display(Name = "Ngày khai")]
    [DataType(DataType.Date)]
    public DateTime NgayKhai { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Dân tộc không được để trống")]
    [Display(Name = "Dân tộc")]
    public string? DanToc { get; set; } = "Kinh";

    [Display(Name = "Tôn giáo (mã hóa AES-GCM)")]
    public string? TonGiao { get; set; } = "Không";

    [Required(ErrorMessage = "Quê quán không được để trống")]
    [Display(Name = "Quê quán")]
    public string? QueQuan { get; set; }

    [Required(ErrorMessage = "Nơi ở hiện nay không được để trống")]
    [Display(Name = "Nơi ở hiện nay (mã hóa AES-GCM)")]
    public string? NoiO { get; set; }

    [Required(ErrorMessage = "Trình độ học vấn không được để trống")]
    [Display(Name = "Trình độ học vấn")]
    public string? TrinhDoHocVan { get; set; } = "Đại học (đang đào tạo)";

    [Display(Name = "Lịch sử bản thân (mã hóa AES-GCM)")]
    public string? LichSuBanThan { get; set; }

    public int SoPhienBan { get; set; }
    public byte TrangThaiDuyet { get; set; } = 1;
    public string? KetLuanThamTra { get; set; }
    public DateTime? NgayThamTra { get; set; }
    public string? HoTenHV { get; set; }
    public string? DonViHV { get; set; }

    public List<CT_LYLICH> ThanNhan { get; set; } = [new CT_LYLICH { STT = 1 }];
}

public class PhieuXacMinhNhapViewModel
{
    [Required(ErrorMessage = "Số phiếu không được để trống")]
    [StringLength(15)]
    [Display(Name = "Số phiếu xác minh")]
    public string SoPhieuXM { get; set; } = "";

    [Required(ErrorMessage = "Chọn hồ sơ lý lịch")]
    [Display(Name = "Số lý lịch")]
    public string SoLyLich { get; set; } = "";

    [Display(Name = "Ngày xác minh")]
    [DataType(DataType.Date)]
    public DateTime NgayXacMinh { get; set; } = DateTime.Today;

    [Display(Name = "Địa điểm")]
    public string? DiaDiem { get; set; }

    [Required(ErrorMessage = "Người xác minh không được để trống")]
    [Display(Name = "Cán bộ xác minh")]
    public string NguoiXacMinh { get; set; } = "";

    [Display(Name = "Người cung cấp thông tin")]
    public string? NguoiCungCap { get; set; }

    [Display(Name = "Chức vụ người cung cấp")]
    public string? ChucVuNguoiCC { get; set; }

    [Display(Name = "Ý kiến xác nhận")]
    public string? YKienXacNhan { get; set; }

    public int SoPhienBan { get; set; }
    public byte TrangThaiDuyet { get; set; } = 1;
    public string? MaHV { get; set; }
    public string? HoTenHV { get; set; }

    public List<CT_PHIEUXACMINH> ChiTiet { get; set; } = [new CT_PHIEUXACMINH { STT = 1 }];
}

public class KetLuanThamTraViewModel
{
    public string SoLyLich { get; set; } = "";
    public string MaHV { get; set; } = "";
    public string HoTenHV { get; set; } = "";
    public string DonViHV { get; set; } = "";
    public int SoPhienBan { get; set; }

    [Required(ErrorMessage = "Nhập kết luận thẩm tra")]
    [Display(Name = "Kết luận thẩm tra lý lịch")]
    public string KetLuanThamTra { get; set; } = "";

    [Display(Name = "Ngày hoàn thành thẩm tra")]
    [DataType(DataType.Date)]
    public DateTime NgayThamTra { get; set; } = DateTime.Today;
}

public class ThamDinhKetNapViewModel
{
    public string SoNQ { get; set; } = "";
    public string MaHV { get; set; } = "";
    public string HoTenHV { get; set; } = "";
    public decimal? TyLeTanThanh { get; set; }
    public int SoPhienBan { get; set; }

    [Required(ErrorMessage = "Nhập kết quả thẩm định")]
    [Display(Name = "Kết quả thẩm định")]
    public string KetQuaThamDinh { get; set; } = "Đạt";

    public bool DuDieuKien { get; set; }
}

public class LeKetNapViewModel
{
    public string SoNQ { get; set; } = "";
    public string MaHV { get; set; } = "";
    public string HoTenHV { get; set; } = "";
    public int SoPhienBan { get; set; }

    [Display(Name = "Ngày tổ chức lễ kết nạp")]
    [DataType(DataType.Date)]
    public DateTime NgayLeKetNap { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Chọn đảng viên chính thức giúp đỡ")]
    [Display(Name = "Đảng viên giúp đỡ")]
    public string MaDVGiupDo { get; set; } = "";
}

public class QuyetDinhKetNapViewModel
{
    public string SoNQDU { get; set; } = "";
    public string SoNQ { get; set; } = "";
    public string MaHV { get; set; } = "";
    public string HoTenHV { get; set; } = "";
    public int SoPhienBan { get; set; }

    [Required(ErrorMessage = "Nhập số quyết định kết nạp")]
    [Display(Name = "Số quyết định kết nạp")]
    public string SoQDKetNap { get; set; } = "";

    [Display(Name = "Ngày quyết định kết nạp")]
    [DataType(DataType.Date)]
    public DateTime NgayQDKetNap { get; set; } = DateTime.Today;
}
