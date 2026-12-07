namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>Lỗi do vi phạm quy tắc nghiệp vụ/kiểm soát; thông báo hiển thị thẳng cho người dùng.</summary>
public class LoiNghiepVu(string thongBao) : Exception(thongBao);

/// <summary>Bản ghi TrangThaiDuyet = 3: muốn sửa phải lập yêu cầu điều chỉnh (mục 4.1.4b).</summary>
public class BanGhiDaKhoa(string? thongBao = null)
    : LoiNghiepVu(thongBao ?? "Bản ghi đã khóa. Muốn sửa phải lập yêu cầu điều chỉnh (YEUCAUDIEUCHINH).");

/// <summary>Khóa lạc quan: bản ghi đã bị người khác sửa trước (mục 10.1).</summary>
public class XungDotPhienBan(string? thongBao = null)
    : LoiNghiepVu(thongBao ?? "Bản ghi đã được người khác cập nhật (số phiên bản đã thay đổi). Hãy tải lại và nhập lại.");

/// <summary>Không có quyền chức năng hoặc ngoài phạm vi đơn vị.</summary>
public class KhongCoQuyen(string? thongBao = null) : Exception(thongBao ?? "Không có quyền thực hiện thao tác này.");
