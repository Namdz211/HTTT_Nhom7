namespace QuanLyHoSoPhatTrienDang.Services;

public record MucThucDon(
    string MaQuyen,
    string NhomMuc,
    string Nhan,
    string Controller,
    string Action,
    bool DaXayDung = false);

/// <summary>
/// Cấu trúc 6 nhóm thực đơn đúng Bảng 6 và BO_SUNG (mỗi nhóm chỉ thấy mục có quyền Xem).
/// </summary>
public static class ThucDonHeThong
{
    public static readonly IReadOnlyList<MucThucDon> TatCa =
    [
        // 1. Dùng chung
        new("HT01", "Tài khoản cá nhân", "Đổi mật khẩu", "TaiKhoan", "DoiMatKhau", true),

        // 2. Cán bộ quản lý học viên (CBQ)
        new("CBQ01", "Quản lý học viên & Nguồn", "Danh mục học viên", "HocVien", "Index", true),
        new("CBQ02", "Quản lý học viên & Nguồn", "1.1 Kết quả học tập, rèn luyện", "KetQuaHocTap", "Index", true),
        new("CBQ03", "Quản lý học viên & Nguồn", "1.2 Lập danh sách nguồn PTĐ", "DanhSachNguon", "Index", true),
        new("CBQ04", "Quản lý học viên & Nguồn", "1.4 Bồi dưỡng nhận thức về Đảng", "BoiDuong", "Index", true),

        // 3. Chi ủy (CUY)
        new("CUY01", "Công tác Chi ủy", "Danh mục đảng viên", "DangVien", "Index", true),
        new("CUY02", "Công tác Chi ủy", "1.3 Xét thông qua DS nguồn", "DanhSachNguon", "Index", true),
        new("CUY03", "Công tác Chi ủy", "1.5 Tiếp nhận đơn xin vào Đảng", "DonXin", "Index", true),
        new("CUY04", "Công tác Chi ủy", "1.6 Tiếp nhận lý lịch", "LyLich", "Index", true),
        new("CUY05", "Công tác Chi ủy", "1.7 NQ giới thiệu đoàn viên ưu tú", "NqGioiThieuDoan", "Index", true),
        new("CUY06", "Công tác Chi ủy", "1.8 Lập giấy giới thiệu", "GiayGioiThieu", "Index", true),
        new("CUY07", "Công tác Chi ủy", "2.3 Tổng hợp ý kiến kết nạp", "TongHopYKien", "Index", true),
        new("CUY08", "Công tác Chi ủy", "2.4 NQ chi bộ đề nghị kết nạp", "NqKetNap", "Index", true),
        new("CUY09", "Công tác Chi ủy", "2.8 Ghi nhận lễ kết nạp", "NqKetNap", "Index", true),
        new("CUY10", "Công tác Chi ủy", "3.1 Bản tự kiểm điểm dự bị", "BanTuKiemDiem", "Index", true),
        new("CUY11", "Công tác Chi ủy", "3.2 Bản nhận xét ĐV dự bị", "BanNhanXet", "Index", true),
        new("CUY12", "Công tác Chi ủy", "3.3 Tổng hợp ý kiến ĐV dự bị", "TongHopYKienDb", "Index", true),
        new("CUY13", "Công tác Chi ủy", "3.4 NQ chi bộ công nhận chính thức", "NqChinhThuc", "Index", true),

        // 4. Cán bộ tổ chức (CBT)
        new("CBT01", "Cán bộ tổ chức & Thẩm tra", "Tiêu chí xét theo đợt", "TieuChi", "Index", true),
        new("CBT02", "Cán bộ tổ chức & Thẩm tra", "2.1 Phiếu thẩm tra xác minh", "PhieuXacMinh", "Index", true),
        new("CBT03", "Cán bộ tổ chức & Thẩm tra", "2.2 Kết luận thẩm tra lý lịch", "KetLuanThamTra", "Index", true),
        new("CBT04", "Cán bộ tổ chức & Thẩm tra", "2.5 Thẩm định hồ sơ kết nạp", "NqKetNap", "Index", true),
        new("CBT05", "Cán bộ tổ chức & Thẩm tra", "2.6 NQ Đảng ủy kết nạp", "NqDangUyKn", "Index", true),
        new("CBT06", "Cán bộ tổ chức & Thẩm tra", "2.7 Quyết định kết nạp", "NqDangUyKn", "Index", true),
        new("CBT07", "Cán bộ tổ chức & Thẩm tra", "3.5 NQ Đảng ủy chính thức", "NqDangUyCt", "Index", true),
        new("CBT08", "Cán bộ tổ chức & Thẩm tra", "3.6 Quyết định công nhận chính thức", "NqDangUyCt", "Index", true),
        new("CBT09", "Cán bộ tổ chức & Thẩm tra", "3.7 Báo cáo kết quả PTĐ", "BaoCao", "Index", true),
        new("CBT10", "Hỗ trợ ra quyết định & ISR", "Kế hoạch phát triển Đảng", "KeHoach", "Index", true),
        new("CBT11", "Hỗ trợ ra quyết định & ISR", "Theo dõi kế hoạch – thực tế", "KeHoachThucTe", "Index", true),
        new("CBT12", "Hỗ trợ ra quyết định & ISR", "Cảnh báo thời hạn", "CanhBao", "Index", true),
        new("CBT13", "Hỗ trợ ra quyết định & ISR", "Phân tích tổng hợp nguồn (I)", "PhanTich", "Index", true),
        new("CBT14", "Hỗ trợ ra quyết định & ISR", "Yêu cầu thu thập bổ sung (R)", "ThuThapBoSung", "Index", true),

        // Điều chỉnh dữ liệu (CBQ, CUY, CBT)
        new("DC01", "Yêu cầu điều chỉnh", "Xử lý yêu cầu điều chỉnh", "YeuCauDieuChinh", "Index", true),

        // 5. Học viên (HVI)
        new("HVI01", "Hồ sơ cá nhân (Học viên)", "Xem hồ sơ của tôi", "HoSoCuaToi", "Index", true),
        new("HVI02", "Hồ sơ cá nhân (Học viên)", "Gửi yêu cầu điều chỉnh", "HoSoCuaToi", "GuiYeuCau", true),
        new("HVI03", "Hồ sơ cá nhân (Học viên)", "Theo dõi tiến trình hồ sơ", "HoSoCuaToi", "TienTrinh", true),

        // 6. Quản trị hệ thống (QTR)
        new("QTR01", "Quản trị & Giám sát", "Quản lý tài khoản", "QuanTriTaiKhoan", "Index", true),
        new("QTR02", "Quản trị & Giám sát", "Phân quyền nhóm", "PhanQuyen", "Index", true),
        new("QTR03", "Quản trị & Giám sát", "Lịch sử đăng nhập", "LichSuDangNhap", "Index", true),
        new("QTR04", "Quản trị & Giám sát", "Nhật ký thao tác", "NhatKy", "Index", true),
        new("QTR05", "Quản trị & Giám sát", "Sao lưu / Phục hồi", "SaoLuu", "Index", true),
        new("QTR06", "Quản trị & Giám sát", "Giám sát sự kiện (S)", "GiamSat", "Index", true),
        new("QTR07", "Quản trị & Giám sát", "Kiểm tra toàn vẹn dữ liệu", "NhatKy", "ToanVen", true),
        new("QTR08", "Quản trị & Giám sát", "Tác vụ định kỳ – Chạy ngay", "TacVuDinhKy", "Index", true),
    ];

    public static IEnumerable<IGrouping<string, MucThucDon>> LayTheoQuyenXem(ISet<string> quyenXem) =>
        TatCa.Where(m => quyenXem.Contains(m.MaQuyen))
             .GroupBy(m => m.NhomMuc);
}
