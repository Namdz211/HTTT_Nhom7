using System.ComponentModel.DataAnnotations;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Models;

public class DangNhapViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
    [Display(Name = "Tên đăng nhập")]
    public string TenDangNhap { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu")]
    public string MatKhau { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public class DoiMatKhauViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu hiện tại")]
    public string MatKhauCu { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
    [MinLength(8, ErrorMessage = "Mật khẩu mới tối thiểu 8 ký tự")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu mới")]
    public string MatKhauMoi { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu mới")]
    [Compare(nameof(MatKhauMoi), ErrorMessage = "Mật khẩu xác nhận không khớp")]
    [DataType(DataType.Password)]
    [Display(Name = "Xác nhận mật khẩu mới")]
    public string XacNhanMatKhau { get; set; } = "";
}

public class TaiKhoanFormViewModel
{
    public string? MaND { get; set; }

    [Required(ErrorMessage = "Tên đăng nhập không được để trống")]
    [StringLength(30)]
    [Display(Name = "Tên đăng nhập")]
    public string TenDangNhap { get; set; } = "";

    [Display(Name = "Mật khẩu")]
    [DataType(DataType.Password)]
    public string? MatKhauMoi { get; set; }

    [Required(ErrorMessage = "Chọn nhóm người dùng")]
    [Display(Name = "Nhóm người dùng")]
    public string MaNhom { get; set; } = "CBQ";

    [Display(Name = "Phạm vi đơn vị (để trống nếu toàn Học viện)")]
    public string? PhamViDonVi { get; set; }

    [Display(Name = "Mã học viên liên kết (nếu thuộc nhóm Học viên)")]
    public string? MaHV { get; set; }

    [Display(Name = "Trạng thái")]
    public byte TrangThai { get; set; }
}

public class PhanQuyenDongViewModel
{
    public string MaQuyen { get; set; } = "";
    public string TenQuyen { get; set; } = "";
    public bool Xem { get; set; }
    public bool Them { get; set; }
    public bool Sua { get; set; }
    public bool Xoa { get; set; }
    public bool Duyet { get; set; }
}

public class PhanQuyenNhomViewModel
{
    public string MaNhom { get; set; } = "CBQ";
    public List<NHOMNGUOIDUNG> CacNhom { get; set; } = [];
    public List<PhanQuyenDongViewModel> DongQuyen { get; set; } = [];
}

public class LichSuDangNhapFilterViewModel
{
    public string? TuKhoa { get; set; }
    public byte? KetQua { get; set; }
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
    public int Trang { get; set; } = 1;
    public int TongTrang { get; set; } = 1;
    public int TongSo { get; set; }
    public List<LichSuDangNhapDong> DanhSach { get; set; } = [];
}

public record LichSuDangNhapDong(long MaLS, string MaND, string TenDangNhap, string MaNhom, DateTime ThoiGian, string? DiaChiMay, byte? KetQua);

public class TongQuanViewModel
{
    public int SoHocVien { get; set; }
    public int SoDangVien { get; set; }
    public int SoTieuChi { get; set; }
    public int SoCanhBaoChuaXuLy { get; set; }
    public int SoCanhBaoMuc3 { get; set; }
    public List<CANHBAO> CanhBaoMuc3 { get; set; } = [];

    public List<ViecCanLamItem> ViecCanLam { get; set; } = [];
    public List<MocPhanBoViewModel> PhanBoTienTrinh { get; set; } = [];
    public List<BuocHuongDanVaiTro> LoTrinhVaiTro { get; set; } = [];
    public Services.TrangThaiHoSoKetQua? TienTrinhCaNhan { get; set; }
}

public record ViecCanLamItem(
    string TieuDe,
    string MoTa,
    int SoLuong,
    string MauNhan,
    string Controller,
    string Action);

public record MocPhanBoViewModel(
    string TenGiaiDoan,
    int SoLuong,
    string MauThanh,
    string Controller,
    string Action);

public record BuocHuongDanVaiTro(
    int ThuTu,
    string TieuDe,
    string MoTaNgan,
    string Controller,
    string Action);

public class HoSoTongHopViewModel
{
    public string? TuKhoa { get; set; }
    public List<HOCVIEN> KetQuaTimKiem { get; set; } = [];
    public HOCVIEN? HocVien { get; set; }
    public Services.TrangThaiHoSoKetQua? TienTrinh { get; set; }
    public string? KetLuanThamTraChe { get; set; }
    public List<CANHBAO> CanhBaoLienQuan { get; set; } = [];
    public List<BuocHuongDanVaiTro> HanhDongTiepTheo { get; set; } = [];
    public string? ThongBaoLoi { get; set; }
}
