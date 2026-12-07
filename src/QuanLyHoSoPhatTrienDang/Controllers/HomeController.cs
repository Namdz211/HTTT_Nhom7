using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

[Authorize]
public class HomeController(
    AppDbContext db,
    PhamViService phamVi,
    INguoiDungHienTai nguoiDung,
    PhanQuyenService phanQuyen,
    TrangThaiHoSoService trangThaiHoSo,
    CheDuLieuService cheDuLieu) : Controller
{
    public async Task<IActionResult> Index()
    {
        var hvQuery = phamVi.LocHocVien(db.HOCVIEN.AsNoTracking());
        var dvQuery = phamVi.LocDangVien(db.DANGVIEN.AsNoTracking());
        var maHvQuery = hvQuery.Select(h => h.MaHV);

        var cbQuery = db.CANHBAO.AsNoTracking().Where(c => c.TrangThai == 0 || c.TrangThai == null);
        if (!phamVi.LaToanHocVien)
            cbQuery = cbQuery.Where(c => c.MaHV != null && maHvQuery.Contains(c.MaHV));

        var hienCanhBaoMuc3 = nguoiDung.MaNhom is "CBT" or "QTR";
        var canhBaoMuc3 = hienCanhBaoMuc3
            ? await cbQuery.Where(c => c.MucDo == 3).OrderByDescending(c => c.NgayPhatSinh).Take(10).ToListAsync()
            : [];

        var soCanhBaoChuaXuLy = await cbQuery.CountAsync();
        var soCanhBaoMuc3 = await cbQuery.CountAsync(c => c.MucDo == 3);

        var viecCanLam = new List<ViecCanLamItem>();
        var quyenXem = await phanQuyen.LayMaQuyenXemAsync(nguoiDung.MaNhom);

        // Thống kê nhanh theo từng khâu trong phạm vi để người dùng nắm được bức tranh tổng thể
        var soBoiDuong = await db.GIAYCNBD.AsNoTracking().Where(g => maHvQuery.Contains(g.MaHV)).Select(g => g.MaHV).Distinct().CountAsync();
        var soDonXin = await db.DONXIN.AsNoTracking().Where(d => maHvQuery.Contains(d.MaHV)).Select(d => d.MaHV).Distinct().CountAsync();
        var soNqKetNap = await db.NQKETNAP.AsNoTracking().Where(n => maHvQuery.Contains(n.MaHV)).Select(n => n.MaHV).Distinct().CountAsync();
        var soDuBi = await dvQuery.CountAsync(d => d.NgayChinhThuc == null);
        var soChinhThuc = await dvQuery.CountAsync(d => d.NgayChinhThuc != null);

        var phanBo = new List<MocPhanBoViewModel>
        {
            new("Đã cấp CN Bồi dưỡng", soBoiDuong, "bg-info", "BoiDuong", "Index"),
            new("Đã nộp đơn xin vào Đảng", soDonXin, "bg-primary", "DonXin", "Index"),
            new("Đang xét / Có NQ kết nạp", soNqKetNap, "bg-warning text-dark", "NqKetNap", "Index"),
            new("Đảng viên dự bị", soDuBi, "bg-secondary", "DangVien", "Index"),
            new("Đảng viên chính thức", soChinhThuc, "bg-success", "DangVien", "Index")
        };

        // Gợi ý việc cần làm ngay theo từng vai trò
        if (nguoiDung.MaNhom is "CUY" or "CBT")
        {
            var dsChoDuyet = await db.DSNGUON.AsNoTracking()
                .Where(d => d.TrangThaiDuyet != 3 && (phamVi.LaToanHocVien || d.DonVi == nguoiDung.PhamViDonVi))
                .CountAsync();
            if (dsChoDuyet > 0 && quyenXem.Contains("CUY02"))
                viecCanLam.Add(new("Danh sách nguồn chờ Chi bộ thông qua", "Cần rà soát, ghi ý kiến và chốt duyệt khóa DS nguồn (1.3).", dsChoDuyet, "bg-warning text-dark", "DanhSachNguon", "Index"));

            var ycChoXuLy = await (from y in db.YEUCAUDIEUCHINH.AsNoTracking()
                                   join h in hvQuery on y.MaHV equals h.MaHV
                                   where y.TrangThai == 0 || y.TrangThai == null
                                   select y.MaYC).CountAsync();
            if (ycChoXuLy > 0 && quyenXem.Contains("DC01"))
                viecCanLam.Add(new("Yêu cầu điều chỉnh dữ liệu chờ xử lý", "Học viên hoặc cán bộ đề nghị đính chính thông tin hồ sơ.", ycChoXuLy, "bg-primary", "YeuCauDieuChinh", "Index"));
        }

        if (nguoiDung.MaNhom == "CBT")
        {
            var llChoThamTra = await db.LYLICH.AsNoTracking().CountAsync(l => l.NgayThamTra == null);
            if (llChoThamTra > 0)
                viecCanLam.Add(new("Hồ sơ lý lịch chờ kết luận thẩm tra", "Cần cập nhật kết luận thẩm tra lý lịch (2.2).", llChoThamTra, "bg-info text-dark", "KetLuanThamTra", "Index"));

            var nqChoThamDinh = await db.NQKETNAP.AsNoTracking().CountAsync(n => n.KetQuaThamDinh == null && n.TrangThaiDuyet != 3);
            if (nqChoThamDinh > 0)
                viecCanLam.Add(new("Nghị quyết chi bộ chờ thẩm định", "Thẩm định hồ sơ đề nghị kết nạp Đảng (2.5).", nqChoThamDinh, "bg-warning text-dark", "NqKetNap", "Index"));

            if (soCanhBaoChuaXuLy > 0)
                viecCanLam.Add(new("Cảnh báo thời hạn / thiếu hồ sơ cần xử lý", "Kiểm tra cảnh báo quá hạn 60/30/30 ngày làm việc.", soCanhBaoChuaXuLy, "bg-danger", "CanhBao", "Index"));
        }

        if (nguoiDung.MaNhom == "CBQ")
        {
            var dsNhap = await db.DSNGUON.AsNoTracking()
                .CountAsync(d => d.TrangThaiDuyet == 1 && (phamVi.LaToanHocVien || d.DonVi == nguoiDung.PhamViDonVi));
            viecCanLam.Add(new("Lập & cập nhật nguồn phát triển Đảng", "Kiểm tra điểm học tập - rèn luyện (1.1) và lập DS nguồn (1.2).", dsNhap, "bg-primary", "DanhSachNguon", "Index"));
        }

        if (nguoiDung.MaNhom == "QTR")
        {
            var tkKhoa = await db.NGUOIDUNG.AsNoTracking().CountAsync(u => u.TrangThai == 1);
            if (tkKhoa > 0)
                viecCanLam.Add(new("Tài khoản đang bị tạm khóa", "Kiểm tra tài khoản nhập sai quá 5 lần để mở khóa.", tkKhoa, "bg-danger", "QuanTriTaiKhoan", "Index"));

            var skMoi = await db.SUKIENGIAMSAT.AsNoTracking().CountAsync(s => s.DiemRuiRo >= 70);
            viecCanLam.Add(new("Sự kiện giám sát an ninh (rủi ro cao)", "Theo dõi truy cập bất thường, xung đột đồng bộ.", skMoi, "bg-warning text-dark", "GiamSat", "Index"));
        }

        TrangThaiHoSoKetQua? tienTrinhCaNhan = null;
        if (nguoiDung.MaNhom == "HVI" && !string.IsNullOrWhiteSpace(nguoiDung.MaHV))
        {
            tienTrinhCaNhan = await trangThaiHoSo.ComputeTrangThaiHoSoAsync(nguoiDung.MaHV);
        }

        var vm = new TongQuanViewModel
        {
            SoHocVien = await hvQuery.CountAsync(),
            SoDangVien = await dvQuery.CountAsync(),
            SoTieuChi = await db.TIEUCHIXET.AsNoTracking().CountAsync(),
            SoCanhBaoChuaXuLy = soCanhBaoChuaXuLy,
            SoCanhBaoMuc3 = soCanhBaoMuc3,
            CanhBaoMuc3 = canhBaoMuc3,
            ViecCanLam = viecCanLam,
            PhanBoTienTrinh = phanBo,
            LoTrinhVaiTro = XayDungLoTrinhTheoVaiTro(nguoiDung.MaNhom),
            TienTrinhCaNhan = tienTrinhCaNhan
        };

        return View(vm);
    }

    /// <summary>
    /// Tra cứu hồ sơ 360° theo 1 học viên (hiển thị đủ 8 bước tiến trình & nút đi thẳng tới nghiệp vụ tiếp theo).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> TraCuuHoSo(string? tuKhoa, string? maHV)
    {
        if (nguoiDung.MaNhom == "HVI")
            return RedirectToAction("TienTrinh", "HoSoCuaToi");

        var vm = new HoSoTongHopViewModel { TuKhoa = tuKhoa?.Trim() };
        var hvQuery = phamVi.LocHocVien(db.HOCVIEN.AsNoTracking());

        if (!string.IsNullOrWhiteSpace(maHV))
        {
            try
            {
                var hv = await phamVi.KiemTraHocVienAsync(db, maHV);
                vm.HocVien = hv;
                vm.TienTrinh = await trangThaiHoSo.ComputeTrangThaiHoSoAsync(hv.MaHV);

                var lyLich = await db.LYLICH.AsNoTracking()
                    .Where(l => l.MaHV == hv.MaHV)
                    .OrderByDescending(l => l.NgayKhai)
                    .FirstOrDefaultAsync();
                if (lyLich != null && !string.IsNullOrWhiteSpace(lyLich.KetLuanThamTra))
                    vm.KetLuanThamTraChe = cheDuLieu.ApDungCheKetLuan(lyLich.KetLuanThamTra, hv.DonVi);

                vm.CanhBaoLienQuan = await db.CANHBAO.AsNoTracking()
                    .Where(c => c.MaHV == hv.MaHV && (c.TrangThai == 0 || c.TrangThai == null))
                    .OrderByDescending(c => c.NgayPhatSinh)
                    .Take(5)
                    .ToListAsync();

                var quyenXem = await phanQuyen.LayMaQuyenXemAsync(nguoiDung.MaNhom);
                vm.HanhDongTiepTheo = GoiYHanhDongTiepTheo(vm.TienTrinh.BuocHienTai, quyenXem);
            }
            catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
            {
                vm.ThongBaoLoi = ex.Message;
            }
        }
        else
        {
            var q = hvQuery;
            if (!string.IsNullOrWhiteSpace(vm.TuKhoa))
            {
                var tk = vm.TuKhoa;
                q = q.Where(h => h.MaHV.Contains(tk) || h.HoTen.Contains(tk) || h.Lop.Contains(tk));
            }
            vm.KetQuaTimKiem = await q.OrderBy(h => h.MaHV).Take(20).ToListAsync();

            // Nếu tìm đúng 1 học viên duy nhất thì mở thẳng hồ sơ 8 bước luôn cho tiện!
            if (vm.KetQuaTimKiem.Count == 1 && !string.IsNullOrWhiteSpace(vm.TuKhoa))
                return RedirectToAction(nameof(TraCuuHoSo), new { maHV = vm.KetQuaTimKiem[0].MaHV });
        }

        return View(vm);
    }

    public IActionResult DangXayDung(string? ma, string? ten)
    {
        ViewBag.MaQuyen = ma;
        ViewBag.TenChucNang = ten ?? "Chức năng đang xây dựng";
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    private static List<BuocHuongDanVaiTro> XayDungLoTrinhTheoVaiTro(string? maNhom) => maNhom switch
    {
        "CBQ" =>
        [
            new(1, "Quản lý danh sách học viên", "Thêm mới hoặc nhập hàng loạt từ CSV theo đại đội.", "HocVien", "Index"),
            new(2, "Nhập kết quả học tập & rèn luyện (1.1)", "Cập nhật điểm TB, xếp loại, khen thưởng/kỷ luật.", "KetQuaHocTap", "Index"),
            new(3, "Lập danh sách nguồn PTĐ (1.2)", "Lọc tự động học viên đạt tiêu chí (loại HV kỷ luật).", "DanhSachNguon", "Index"),
            new(4, "Cấp chứng nhận bồi dưỡng (1.4)", "Cấp GCN bồi dưỡng cho học viên trong nguồn đã duyệt.", "BoiDuong", "Index")
        ],
        "CUY" =>
        [
            new(1, "Xét thông qua DS nguồn (1.3)", "Họp Chi bộ duyệt danh sách nguồn để chuyển sang bồi dưỡng.", "DanhSachNguon", "Index"),
            new(2, "Tiếp nhận Đơn, Lý lịch & Giấy GT (1.5–1.8)", "Hoàn tất hồ sơ đầu vào (ĐV giới thiệu đủ 12 tháng).", "DonXin", "Index"),
            new(3, "Tổng hợp ý kiến & NQ kết nạp (2.3–2.4)", "Lập NQ chi bộ đạt tỷ lệ tán thành >= 2/3.", "NqKetNap", "Index"),
            new(4, "Lễ kết nạp (2.8) & Xét chính thức (3.1–3.4)", "Tạo ĐV dự bị và theo dõi sau đủ 12 tháng.", "NqChinhThuc", "Index")
        ],
        "CBT" =>
        [
            new(1, "Thiết lập Tiêu chí xét nguồn", "Cấu hình điều kiện điểm & xếp loại cho từng năm học.", "TieuChi", "Index"),
            new(2, "Thẩm tra lý lịch (2.1–2.2)", "Lập phiếu xác minh (mã hóa) & ghi kết luận thẩm tra.", "PhieuXacMinh", "Index"),
            new(3, "Thẩm định, NQ & QĐ Đảng ủy (2.5–2.7, 3.5–3.6)", "Kiểm tra điều kiện kết nạp & công nhận chính thức.", "NqDangUyKn", "Index"),
            new(4, "Theo dõi Kế hoạch, Cảnh báo & Báo cáo (3.7)", "Rà soát lệch kế hoạch, hạn 60/30/30 ngày và xuất CSV giả danh.", "BaoCao", "Index")
        ],
        "HVI" =>
        [
            new(1, "Xem hồ sơ phát triển Đảng của tôi", "Kiểm tra thông tin cá nhân, kết quả rèn luyện (chỉ đọc).", "HoSoCuaToi", "Index"),
            new(2, "Theo dõi tiến trình 8 bước", "Xem mình đang ở bước nào từ Nguồn đến Chính thức.", "HoSoCuaToi", "TienTrinh"),
            new(3, "Gửi yêu cầu đính chính thông tin", "Đề nghị sửa khi phát hiện sai sót dữ liệu cá nhân.", "HoSoCuaToi", "GuiYeuCau")
        ],
        "QTR" =>
        [
            new(1, "Quản lý tài khoản & Phân quyền", "Tạo/mở khóa tài khoản và cấu hình ma trận 44 quyền.", "QuanTriTaiKhoan", "Index"),
            new(2, "Nhật ký & Kiểm tra toàn vẹn", "Xác minh chuỗi băm SHA-256 nhật ký & MaKiemTra 14 bảng.", "NhatKy", "ToanVen"),
            new(3, "Giám sát an ninh ISR", "Quét truy cập bất thường, đăng nhập sai hoặc sửa ngoài giờ.", "GiamSat", "Index"),
            new(4, "Sao lưu & Tác vụ định kỳ", "Tạo tệp sao lưu .bak và chạy tác vụ xóa dữ liệu quá 24 tháng.", "SaoLuu", "Index")
        ],
        _ => []
    };

    private static List<BuocHuongDanVaiTro> GoiYHanhDongTiepTheo(int buocHienTai, HashSet<string> quyenXem)
    {
        var all = new List<(int ThuTu, string MaQuyen, string TieuDe, string MoTa, string Ctrl, string Act)>
        {
            (1, "CBQ03", "Đưa vào Danh sách nguồn PTĐ (1.2)", "Tạo danh sách nguồn hoặc kiểm tra DS nguồn hiện có.", "DanhSachNguon", "Index"),
            (2, "CBQ04", "Cấp Chứng nhận bồi dưỡng (1.4)", "Cấp GCN bồi dưỡng nhận thức về Đảng.", "BoiDuong", "Index"),
            (3, "CUY03", "Tiếp nhận Đơn xin & Lý lịch (1.5–1.6)", "Nhập đơn xin vào Đảng và lý lịch thân nhân.", "DonXin", "Index"),
            (4, "CUY05", "NQ Đoàn & Giấy giới thiệu (1.7–1.8)", "Cập nhật NQ giới thiệu Đoàn và Giấy GT (12 tháng).", "NqGioiThieuDoan", "Index"),
            (5, "CBT02", "Thẩm tra lý lịch & Tổng hợp ý kiến (2.1–2.3)", "Lập phiếu xác minh, kết luận thẩm tra và tổng hợp ý kiến.", "PhieuXacMinh", "Index"),
            (6, "CUY08", "Xét & Quyết định kết nạp (2.4–2.7)", "Lập NQ chi bộ (>=2/3), thẩm định và QĐ Đảng ủy.", "NqKetNap", "Index"),
            (7, "CUY09", "Ghi nhận Lễ kết nạp (2.8)", "Tổ chức lễ kết nạp và tạo hồ sơ ĐV dự bị.", "NqKetNap", "Index"),
            (8, "CUY10", "Thủ tục công nhận chính thức (3.1–3.6)", "Đủ 12 tháng dự bị -> tự kiểm điểm, nhận xét, NQ & QĐ chính thức.", "BanTuKiemDiem", "Index")
        };

        var ketQua = new List<BuocHuongDanVaiTro>();
        foreach (var item in all.Where(x => x.ThuTu >= Math.Max(1, buocHienTai)).Take(3))
        {
            if (quyenXem.Contains(item.MaQuyen))
                ketQua.Add(new(item.ThuTu, item.TieuDe, item.MoTa, item.Ctrl, item.Act));
        }
        return ketQua;
    }
}
