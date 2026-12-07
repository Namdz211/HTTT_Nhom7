namespace QuanLyHoSoPhatTrienDang.Services;

public record MucThucDon(
    string MaQuyen,
    string NhomMuc,
    string Nhan,
    string Controller,
    string Action,
    bool DaXayDung = false,
    string? TuKhoa = null,
    int BuocSo = 0);

public record ThongTinBuocQuyTrinh(int Buoc, string TenNgan, string ControllerMacDinh, string ActionMacDinh);

/// <summary>
/// Thực đơn hệ thống tổ chức theo 6 nhóm quy trình dễ tiếp cận (giữ nguyên toàn bộ 44 mã quyền).
/// </summary>
public static class ThucDonHeThong
{
    public static readonly IReadOnlyList<ThongTinBuocQuyTrinh> TamBuoc =
    [
        new(1, "1. DS Nguồn", "DanhSachNguon", "Index"),
        new(2, "2. Bồi dưỡng", "BoiDuong", "Index"),
        new(3, "3. Đơn & Lý lịch", "DonXin", "Index"),
        new(4, "4. Đoàn & Giấy GT", "NqGioiThieuDoan", "Index"),
        new(5, "5. Thẩm tra & Ý kiến", "PhieuXacMinh", "Index"),
        new(6, "6. Xét kết nạp", "NqKetNap", "Index"),
        new(7, "7. Lễ kết nạp / Dự bị", "DangVien", "Index"),
        new(8, "8. Công nhận chính thức", "NqChinhThuc", "Index")
    ];

    public static readonly IReadOnlyList<MucThucDon> TatCa =
    [
        // 0. Cá nhân & tài khoản
        new("HVI01", "0. Hồ sơ cá nhân", "Hồ sơ phát triển Đảng của tôi", "HoSoCuaToi", "Index", true, "ca nhan ho so xem"),
        new("HVI03", "0. Hồ sơ cá nhân", "Theo dõi tiến trình 8 bước", "HoSoCuaToi", "TienTrinh", true, "tien trinh 8 buoc"),
        new("HVI02", "0. Hồ sơ cá nhân", "Gửi yêu cầu đính chính dữ liệu", "HoSoCuaToi", "GuiYeuCau", true, "dinh chinh sua thong tin"),
        new("HT01", "0. Hồ sơ cá nhân", "Đổi mật khẩu tài khoản", "TaiKhoan", "DoiMatKhau", true, "doi mat khau bao mat"),

        // Giai đoạn 1: Tạo nguồn & Bồi dưỡng
        new("CBQ01", "Giai đoạn 1: Nguồn & Bồi dưỡng", "Danh sách học viên", "HocVien", "Index", true, "hoc vien nhap csv them sua", 1),
        new("CBQ02", "Giai đoạn 1: Nguồn & Bồi dưỡng", "Kết quả học tập & rèn luyện (1.1)", "KetQuaHocTap", "Index", true, "diem ky luat xep loai 1.1", 1),
        new("CBT01", "Giai đoạn 1: Nguồn & Bồi dưỡng", "Tiêu chí xét nguồn theo năm học", "TieuChi", "Index", true, "tieu chi bieu thuc nam hoc", 1),
        new("CBQ03", "Giai đoạn 1: Nguồn & Bồi dưỡng", "Lập danh sách nguồn PTĐ (1.2)", "DanhSachNguon", "Index", true, "lap danh sach nguon 1.2", 1),
        new("CUY02", "Giai đoạn 1: Nguồn & Bồi dưỡng", "Chi bộ xét thông qua nguồn (1.3)", "DanhSachNguon", "Index", true, "duyet thong qua nguon 1.3", 1),
        new("CBQ04", "Giai đoạn 1: Nguồn & Bồi dưỡng", "Chứng nhận bồi dưỡng Đảng (1.4)", "BoiDuong", "Index", true, "boi duong giay chung nhan 1.4", 2),

        // Giai đoạn 2: Hồ sơ xin vào Đảng & Thẩm tra
        new("CUY03", "Giai đoạn 2: Hồ sơ & Thẩm tra", "Đơn xin vào Đảng (1.5)", "DonXin", "Index", true, "don xin vao dang 1.5", 3),
        new("CUY04", "Giai đoạn 2: Hồ sơ & Thẩm tra", "Lý lịch người xin vào Đảng (1.6)", "LyLich", "Index", true, "ly lich than nhan ma hoa 1.6", 3),
        new("CUY05", "Giai đoạn 2: Hồ sơ & Thẩm tra", "NQ giới thiệu đoàn viên ưu tú (1.7)", "NqGioiThieuDoan", "Index", true, "nghi quyet doan 1.7", 4),
        new("CUY06", "Giai đoạn 2: Hồ sơ & Thẩm tra", "Giấy giới thiệu của Đảng viên (1.8)", "GiayGioiThieu", "Index", true, "giay gioi thieu 12 thang 1.8", 4),
        new("CBT02", "Giai đoạn 2: Hồ sơ & Thẩm tra", "Phiếu thẩm tra xác minh (2.1)", "PhieuXacMinh", "Index", true, "phieu xac minh tham tra 2.1", 5),
        new("CBT03", "Giai đoạn 2: Hồ sơ & Thẩm tra", "Kết luận thẩm tra lý lịch (2.2)", "KetLuanThamTra", "Index", true, "ket luan tham tra 2.2", 5),
        new("CUY07", "Giai đoạn 2: Hồ sơ & Thẩm tra", "Tổng hợp ý kiến quần chúng (2.3)", "TongHopYKien", "Index", true, "tong hop y kien 2.3", 5),

        // Giai đoạn 3: Kết nạp & Công nhận chính thức
        new("CUY08", "Giai đoạn 3: Kết nạp & Chính thức", "NQ chi bộ xét kết nạp (2.4)", "NqKetNap", "Index", true, "nghi quyet ket nap 2/3 2.4", 6),
        new("CBT04", "Giai đoạn 3: Kết nạp & Chính thức", "Thẩm định hồ sơ kết nạp (2.5)", "NqKetNap", "Index", true, "tham dinh ho so 2.5", 6),
        new("CBT05", "Giai đoạn 3: Kết nạp & Chính thức", "NQ Đảng ủy xét kết nạp (2.6)", "NqDangUyKn", "Index", true, "nghi quyet dang uy ket nap 2.6", 6),
        new("CBT06", "Giai đoạn 3: Kết nạp & Chính thức", "Quyết định kết nạp Đảng (2.7)", "NqDangUyKn", "Index", true, "quyet dinh ket nap 60 ngay 2.7", 6),
        new("CUY09", "Giai đoạn 3: Kết nạp & Chính thức", "Ghi nhận lễ kết nạp (2.8)", "NqKetNap", "Index", true, "le ket nap dang vien du bi 2.8", 7),
        new("CUY01", "Giai đoạn 3: Kết nạp & Chính thức", "Danh sách Đảng viên", "DangVien", "Index", true, "dang vien du bi chinh thuc", 7),
        new("CUY10", "Giai đoạn 3: Kết nạp & Chính thức", "Bản tự kiểm điểm ĐV dự bị (3.1)", "BanTuKiemDiem", "Index", true, "tu kiem diem 12 thang 3.1", 8),
        new("CUY11", "Giai đoạn 3: Kết nạp & Chính thức", "Bản nhận xét ĐV dự bị (3.2)", "BanNhanXet", "Index", true, "ban nhan xet 3.2", 8),
        new("CUY12", "Giai đoạn 3: Kết nạp & Chính thức", "Tổng hợp ý kiến ĐV dự bị (3.3)", "TongHopYKienDb", "Index", true, "tong hop du bi 3.3", 8),
        new("CUY13", "Giai đoạn 3: Kết nạp & Chính thức", "NQ chi bộ công nhận chính thức (3.4)", "NqChinhThuc", "Index", true, "nghi quyet chinh thuc 3.4", 8),
        new("CBT07", "Giai đoạn 3: Kết nạp & Chính thức", "NQ Đảng ủy chính thức (3.5)", "NqDangUyCt", "Index", true, "dang uy chinh thuc 3.5", 8),
        new("CBT08", "Giai đoạn 3: Kết nạp & Chính thức", "Quyết định công nhận chính thức (3.6)", "NqDangUyCt", "Index", true, "quyet dinh chinh thuc 3.6", 8),

        // Theo dõi, Báo cáo & Hỗ trợ ra quyết định
        new("CBT09", "Theo dõi, Kế hoạch & Báo cáo", "Báo cáo thống kê & Xuất giả danh (3.7)", "BaoCao", "Index", true, "bao cao csv hmac gia danh 3.7"),
        new("CBT10", "Theo dõi, Kế hoạch & Báo cáo", "Kế hoạch phát triển Đảng", "KeHoach", "Index", true, "ke hoach chi tieu"),
        new("CBT11", "Theo dõi, Kế hoạch & Báo cáo", "Theo dõi kế hoạch – thực tế", "KeHoachThucTe", "Index", true, "do lech ke hoach thuc te"),
        new("CBT12", "Theo dõi, Kế hoạch & Báo cáo", "Cảnh báo quá hạn & thiếu HS", "CanhBao", "Index", true, "canh bao tre han thieu ho so"),
        new("CBT13", "Theo dõi, Kế hoạch & Báo cáo", "Phân tích xu hướng nguồn (ISR)", "PhanTich", "Index", true, "phan tich giam diem xu huong isr"),
        new("CBT14", "Theo dõi, Kế hoạch & Báo cáo", "Thu thập bổ sung hồ sơ (ISR)", "ThuThapBoSung", "Index", true, "thu thap bo sung isr"),
        new("DC01", "Theo dõi, Kế hoạch & Báo cáo", "Xử lý yêu cầu điều chỉnh dữ liệu", "YeuCauDieuChinh", "Index", true, "xu ly yeu cau dinh chinh"),

        // Quản trị & Giám sát
        new("QTR01", "Quản trị hệ thống & An ninh", "Quản lý tài khoản người dùng", "QuanTriTaiKhoan", "Index", true, "tai khoan mo khoa"),
        new("QTR02", "Quản trị hệ thống & An ninh", "Ma trận phân quyền nhóm", "PhanQuyen", "Index", true, "phan quyen nhom"),
        new("QTR03", "Quản trị hệ thống & An ninh", "Lịch sử đăng nhập", "LichSuDangNhap", "Index", true, "lich su dang nhap sai"),
        new("QTR04", "Quản trị hệ thống & An ninh", "Nhật ký thao tác bất biến", "NhatKy", "Index", true, "nhat ky thao tac"),
        new("QTR07", "Quản trị hệ thống & An ninh", "Kiểm tra toàn vẹn dữ liệu", "NhatKy", "ToanVen", true, "toan ven chuoi bam crc"),
        new("QTR06", "Quản trị hệ thống & An ninh", "Giám sát sự kiện an ninh (ISR)", "GiamSat", "Index", true, "giam sat rui ro isr"),
        new("QTR05", "Quản trị hệ thống & An ninh", "Sao lưu & phục hồi CSDL", "SaoLuu", "Index", true, "sao luu phuc hoi bak"),
        new("QTR08", "Quản trị hệ thống & An ninh", "Tác vụ định kỳ (quét/xóa 24 tháng)", "TacVuDinhKy", "Index", true, "tac vu dinh ky 24 thang"),
    ];

    public static IEnumerable<IGrouping<string, MucThucDon>> LayTheoQuyenXem(ISet<string> quyenXem) =>
        TatCa.Where(m => quyenXem.Contains(m.MaQuyen))
             .GroupBy(m => m.NhomMuc);

    public static int LayBuocHienTai(string controller) => controller.ToUpperInvariant() switch
    {
        "HOCVIEN" or "KETQUAHOCTAP" or "TIEUCHI" or "DANHSACHNGUON" => 1,
        "BOIDUONG" => 2,
        "DONXIN" or "LYLICH" => 3,
        "NQGIOITHIEUDOAN" or "GIAYGIOITHIEU" => 4,
        "PHIEUXACMINH" or "KETLUANTHAMTRA" or "TONGHOPYKIEN" => 5,
        "NQKETNAP" or "NQDANGUYKN" => 6,
        "DANGVIEN" => 7,
        "BANTUKIEMDIEM" or "BANNHANXET" or "TONGHOPYKIENDB" or "NQCHINHTHUC" or "NQDANGUYCT" => 8,
        _ => 0
    };
}
