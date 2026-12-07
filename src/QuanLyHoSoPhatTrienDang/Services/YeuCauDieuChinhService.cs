using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Mô đun 12 (Bước 13): Quy trình 4 bước xử lý yêu cầu điều chỉnh dữ liệu (mục 4.1.4b):
/// 1) Gửi yêu cầu (HocVien / CanBo / CanhBao)
/// 2) Chống tự duyệt (NguoiTao != MaNDXuLy)
/// 3) Từ chối bắt buộc có lý do
/// 4) Đồng ý -> mở khóa tạm bằng SESSION_CONTEXT('MoKhoaTam') = 1 trong 1 giao tác,
///    cập nhật giá trị mới, tính lại MaKiemTra, giữ khóa và ghi nhật ký.
/// </summary>
public class YeuCauDieuChinhService(
    AppDbContext db,
    MaKiemTraService maKiemTra,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung,
    PhamViService phamVi,
    MaHoa maHoa)
    : GiaoDichServiceBase(db, maKiemTra, nhatKy, nguoiDung)
{
    public async Task<List<(YEUCAUDIEUCHINH Yc, HOCVIEN Hv)>> DanhSachAsync(byte? trangThai = null)
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        var q = from y in Db.YEUCAUDIEUCHINH.AsNoTracking()
                join h in hvQuery on y.MaHV equals h.MaHV
                select new { y, h };
        if (trangThai.HasValue)
            q = q.Where(x => (x.y.TrangThai ?? 0) == trangThai.Value);

        return (await q.OrderByDescending(x => x.y.NgayTao).ToListAsync())
            .Select(x => (x.y, x.h)).ToList();
    }

    public async Task<YEUCAUDIEUCHINH> LayAsync(long maYC)
    {
        var yc = await Db.YEUCAUDIEUCHINH.AsNoTracking().FirstOrDefaultAsync(y => y.MaYC == maYC)
            ?? throw new LoiNghiepVu($"Không tìm thấy yêu cầu #{maYC}.");
        await phamVi.KiemTraHocVienAsync(Db, yc.MaHV);
        return yc;
    }

    public async Task<YEUCAUDIEUCHINH> GuiYeuCauAsync(
        string maHV, string bangDuLieu, string maBanGhi, string truongDuLieu, string noiDungDeNghi, string nguonYeuCau = "HocVien")
    {
        var hv = await phamVi.KiemTraHocVienAsync(Db, maHV);
        if (nguonYeuCau is not ("HocVien" or "CanBo" or "CanhBao"))
            throw new LoiNghiepVu("Nguồn yêu cầu không hợp lệ.");

        var yc = new YEUCAUDIEUCHINH
        {
            MaHV = hv.MaHV,
            BangDuLieu = bangDuLieu.Trim().ToUpperInvariant(),
            MaBanGhi = maBanGhi.Trim(),
            TruongDuLieu = truongDuLieu.Trim(),
            NoiDungDeNghi = noiDungDeNghi.Trim(),
            TrangThai = 0,
            NguoiTao = NguoiDung.MaND,
            NgayTao = DateTime.Now,
            NguonYeuCau = nguonYeuCau
        };

        Db.YEUCAUDIEUCHINH.Add(yc);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "YEUCAUDIEUCHINH", yc.MaYC.ToString(), 'I', null, TomTatAnToan("YEUCAUDIEUCHINH", yc));
        return yc;
    }

    public async Task TuChoiAsync(long maYC, string lyDoTuChoi)
    {
        if (string.IsNullOrWhiteSpace(lyDoTuChoi))
            throw new LoiNghiepVu("Từ chối yêu cầu điều chỉnh bắt buộc phải ghi lý do.");

        var yc = await Db.YEUCAUDIEUCHINH.FirstOrDefaultAsync(y => y.MaYC == maYC)
            ?? throw new LoiNghiepVu($"Không tìm thấy yêu cầu #{maYC}.");
        await phamVi.KiemTraHocVienAsync(Db, yc.MaHV);

        if (yc.TrangThai is 1 or 2)
            throw new LoiNghiepVu("Yêu cầu này đã được xử lý trước đó.");
        if (string.Equals(yc.NguoiTao?.Trim(), NguoiDung.MaND.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new LoiNghiepVu("Không được phép tự từ chối/duyệt yêu cầu do chính mình tạo.");

        yc.TrangThai = 2;
        yc.LyDoTuChoi = lyDoTuChoi.Trim();
        yc.MaNDXuLy = NguoiDung.MaND;
        yc.NgayXuLy = DateTime.Now;
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "YEUCAUDIEUCHINH", maYC.ToString(), 'U', null, "{\"TrangThai\":2}");
    }

    public async Task DongYVaCapNhatAsync(long maYC, string giaTriMoi)
    {
        var yc = await Db.YEUCAUDIEUCHINH.FirstOrDefaultAsync(y => y.MaYC == maYC)
            ?? throw new LoiNghiepVu($"Không tìm thấy yêu cầu #{maYC}.");
        await phamVi.KiemTraHocVienAsync(Db, yc.MaHV);

        if (yc.TrangThai is 1 or 2)
            throw new LoiNghiepVu("Yêu cầu này đã được xử lý trước đó.");
        if (string.Equals(yc.NguoiTao?.Trim(), NguoiDung.MaND.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new LoiNghiepVu("Không được phép tự duyệt yêu cầu do chính mình tạo (chống tự duyệt).");
        if (string.IsNullOrWhiteSpace(yc.BangDuLieu) || string.IsNullOrWhiteSpace(yc.MaBanGhi) || string.IsNullOrWhiteSpace(yc.TruongDuLieu))
            throw new LoiNghiepVu("Yêu cầu thiếu thông tin bảng, mã bản ghi hoặc trường dữ liệu cần sửa.");

        await MoKhoaTamThucThiAsync(async () =>
        {
            var bang = yc.BangDuLieu.Trim().ToUpperInvariant();
            var khoa = yc.MaBanGhi.Trim();
            var truong = yc.TruongDuLieu.Trim();

            if (bang == "HOCVIEN")
            {
                var hv = await Db.HOCVIEN.FirstOrDefaultAsync(h => h.MaHV == khoa)
                    ?? throw new LoiNghiepVu($"Không tìm thấy học viên {khoa}.");
                GanTruongString(hv, truong, giaTriMoi);
                await Db.SaveChangesAsync();
            }
            else if (bang == "LYLICH")
            {
                var ll = await Db.LYLICH.FirstOrDefaultAsync(l => l.SoLyLich == khoa)
                    ?? throw new LoiNghiepVu($"Không tìm thấy lý lịch {khoa}.");
                var gtLuu = TruongNhayCam.La("LYLICH", truong)
                    ? maHoa.MaHoaChuoi(giaTriMoi.Trim(), MaHoa.Aad("LYLICH", khoa, truong))!
                    : giaTriMoi.Trim();
                GanTruongString(ll, truong, gtLuu);
                var con = await Db.CT_LYLICH.AsNoTracking().Where(c => c.SoLyLich == khoa).ToListAsync();
                ChuanBiSua("LYLICH", ll, cacDongCon: con, choPhepMoKhoa: true);
                await Db.SaveChangesAsync();
                await NhatKy.GhiAsync(NguoiDung.MaND, "LYLICH", khoa, 'U', null, TomTatAnToan("LYLICH", ll));
            }
            else if (bang == "DONXIN")
            {
                var d = await Db.DONXIN.FirstOrDefaultAsync(x => x.SoDon == khoa)
                    ?? throw new LoiNghiepVu($"Không tìm thấy đơn {khoa}.");
                GanTruongString(d, truong, giaTriMoi);
                ChuanBiSua("DONXIN", d, choPhepMoKhoa: true);
                await Db.SaveChangesAsync();
                await NhatKy.GhiAsync(NguoiDung.MaND, "DONXIN", khoa, 'U', null, TomTatAnToan("DONXIN", d));
            }
            else if (bang == "NQKETNAP")
            {
                var nq = await Db.NQKETNAP.FirstOrDefaultAsync(x => x.SoNQ == khoa)
                    ?? throw new LoiNghiepVu($"Không tìm thấy nghị quyết {khoa}.");
                GanTruongString(nq, truong, giaTriMoi);
                ChuanBiSua("NQKETNAP", nq, choPhepMoKhoa: true);
                await Db.SaveChangesAsync();
                await NhatKy.GhiAsync(NguoiDung.MaND, "NQKETNAP", khoa, 'U', null, TomTatAnToan("NQKETNAP", nq));
            }
            else if (bang == "GIAYCNBD")
            {
                var g = await Db.GIAYCNBD.FirstOrDefaultAsync(x => x.SoGiayCN == khoa)
                    ?? throw new LoiNghiepVu($"Không tìm thấy giấy CNBD {khoa}.");
                GanTruongString(g, truong, giaTriMoi);
                ChuanBiSua("GIAYCNBD", g, choPhepMoKhoa: true);
                await Db.SaveChangesAsync();
                await NhatKy.GhiAsync(NguoiDung.MaND, "GIAYCNBD", khoa, 'U', null, TomTatAnToan("GIAYCNBD", g));
            }
            else
            {
                throw new LoiNghiepVu($"Bảng '{bang}' chưa hỗ trợ điều chỉnh tự động.");
            }

            yc.TrangThai = 1;
            yc.KetQuaThuThap = giaTriMoi.Trim();
            yc.MaNDXuLy = NguoiDung.MaND;
            yc.NgayXuLy = DateTime.Now;
            await Db.SaveChangesAsync();
            await NhatKy.GhiAsync(NguoiDung.MaND, "YEUCAUDIEUCHINH", maYC.ToString(), 'U', null, "{\"TrangThai\":1}");
        });
    }

    private static void GanTruongString(object doiTuong, string tenTruong, string giaTri)
    {
        var prop = doiTuong.GetType().GetProperty(tenTruong)
            ?? throw new LoiNghiepVu($"Không tồn tại trường '{tenTruong}' trên bảng.");
        if (prop.PropertyType != typeof(string))
            throw new LoiNghiepVu($"Trường '{tenTruong}' không phải kiểu văn bản để cập nhật qua yêu cầu nhanh.");
        prop.SetValue(doiTuong, giaTri.Trim());
    }
}
