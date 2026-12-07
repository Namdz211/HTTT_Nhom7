using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

public record ThaoTacNgoaiTuyen(
    string MaThaoTac,
    string TenMay,
    string BangDuLieu,
    string KhoaBanGhi,
    int SoPhienBanGoc,
    string LoaiThaoTac, // "Them" hoặc "Sua"
    Dictionary<string, string?> DuLieu);

public record KetQuaDongBoDong(
    string MaThaoTac,
    string TenMay,
    string KhoaBanGhi,
    string TrangThai, // "ApDung", "XungDot", "TuChoiDaKhoa", "Loi"
    int? SoPhienBanMoi,
    string GhiChu);

/// <summary>
/// Xử lý đồng bộ hàng đợi ngoại tuyến (mục 10.3):
/// - Áp dụng theo thứ tự nếu SoPhienBan gốc trùng;
/// - Nếu SoPhienBan đã thay đổi -> đánh dấu xung đột (SUKIENGIAMSAT + CANHBAO), KHÔNG tự ghi đè;
/// - Bản ghi TrangThaiDuyet = 3 không được sửa ngoại tuyến.
/// </summary>
public class DongBoService(
    AppDbContext db,
    MaKiemTraService maKiemTra,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung,
    PhamViService phamVi)
    : GiaoDichServiceBase(db, maKiemTra, nhatKy, nguoiDung)
{
    public async Task<List<KetQuaDongBoDong>> DongBoHangDoiAsync(List<ThaoTacNgoaiTuyen> hangDoi)
    {
        var ketQua = new List<KetQuaDongBoDong>();

        foreach (var tt in hangDoi)
        {
            if (tt.BangDuLieu.Equals("NQKETNAP", StringComparison.OrdinalIgnoreCase))
            {
                ketQua.Add(await XuLyNqKetNapAsync(tt));
            }
            else
            {
                ketQua.Add(new KetQuaDongBoDong(tt.MaThaoTac, tt.TenMay, tt.KhoaBanGhi, "Loi", null,
                    $"Bảng {tt.BangDuLieu} chưa hỗ trợ đồng bộ ngoại tuyến."));
            }
        }

        return ketQua;
    }

    private async Task<KetQuaDongBoDong> XuLyNqKetNapAsync(ThaoTacNgoaiTuyen tt)
    {
        var soNQ = tt.KhoaBanGhi.Trim();
        var hienCo = await Db.NQKETNAP.FirstOrDefaultAsync(n => n.SoNQ == soNQ);

        if (tt.LoaiThaoTac.Equals("Them", StringComparison.OrdinalIgnoreCase))
        {
            if (hienCo != null)
            {
                await GhiXungDotAsync(tt, $"Bản ghi {soNQ} đã tồn tại trên máy chủ (SoPhienBan={hienCo.SoPhienBan}).");
                return new KetQuaDongBoDong(tt.MaThaoTac, tt.TenMay, soNQ, "XungDot", hienCo.SoPhienBan, "Khóa chính đã tồn tại.");
            }

            var maHV = tt.DuLieu.GetValueOrDefault("MaHV") ?? throw new LoiNghiepVu("Thiếu MaHV");
            await phamVi.KiemTraHocVienAsync(Db, maHV);

            var tong = short.Parse(tt.DuLieu.GetValueOrDefault("TongSoDV") ?? "12");
            var coMat = short.Parse(tt.DuLieu.GetValueOrDefault("SoCoMat") ?? tong.ToString());
            var tanThanh = short.Parse(tt.DuLieu.GetValueOrDefault("SoTanThanh") ?? tong.ToString());
            BieuQuyetService.KiemTraHopLe(tong, coMat, tanThanh, "Chi bộ");

            var moi = new NQKETNAP
            {
                SoNQ = soNQ,
                MaHV = maHV.Trim(),
                NgayHop = DateTime.TryParse(tt.DuLieu.GetValueOrDefault("NgayHop"), out var nh) ? nh : DateTime.Today,
                TongSoDV = tong,
                SoCoMat = coMat,
                SoTanThanh = tanThanh,
                NoiDung = tt.DuLieu.GetValueOrDefault("NoiDung"),
                TrangThaiDuyet = TrangThaiDuyet.DaNhap
            };
            ChuanBiThem("NQKETNAP", moi);
            Db.NQKETNAP.Add(moi);
            await Db.SaveChangesAsync();
            await NhatKy.GhiAsync(NguoiDung.MaND, "NQKETNAP", soNQ, 'I', null, TomTatAnToan("NQKETNAP", moi));

            return new KetQuaDongBoDong(tt.MaThaoTac, tt.TenMay, soNQ, "ApDung", moi.SoPhienBan,
                $"{tt.TenMay}: Thêm mới 0 → {moi.SoPhienBan}");
        }

        // Cập nhật
        if (hienCo == null)
            return new KetQuaDongBoDong(tt.MaThaoTac, tt.TenMay, soNQ, "Loi", null, $"Không tìm thấy {soNQ}.");

        await phamVi.KiemTraHocVienAsync(Db, hienCo.MaHV);

        if (hienCo.TrangThaiDuyet == TrangThaiDuyet.DaDuyet)
            return new KetQuaDongBoDong(tt.MaThaoTac, tt.TenMay, soNQ, "TuChoiDaKhoa", hienCo.SoPhienBan,
                "Bản ghi đã khóa (TrangThaiDuyet=3), không thể sửa ngoại tuyến.");

        if (hienCo.SoPhienBan != tt.SoPhienBanGoc)
        {
            await GhiXungDotAsync(tt,
                $"{tt.TenMay} gửi SoPhienBan={tt.SoPhienBanGoc} nhưng máy chủ đang ở SoPhienBan={hienCo.SoPhienBan}.");
            return new KetQuaDongBoDong(tt.MaThaoTac, tt.TenMay, soNQ, "XungDot", hienCo.SoPhienBan,
                $"Xung đột phiên bản (gửi {tt.SoPhienBanGoc}, máy chủ {hienCo.SoPhienBan}).");
        }

        var cu = TomTatAnToan("NQKETNAP", hienCo);
        if (tt.DuLieu.TryGetValue("SoTanThanh", out var stt) && short.TryParse(stt, out var sttVal))
            hienCo.SoTanThanh = sttVal;
        if (tt.DuLieu.TryGetValue("NoiDung", out var nd))
            hienCo.NoiDung = nd;

        BieuQuyetService.KiemTraHopLe(hienCo.TongSoDV, hienCo.SoCoMat, hienCo.SoTanThanh, "Chi bộ");
        ChuanBiSua("NQKETNAP", hienCo, tt.SoPhienBanGoc);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "NQKETNAP", soNQ, 'U', cu, TomTatAnToan("NQKETNAP", hienCo));

        return new KetQuaDongBoDong(tt.MaThaoTac, tt.TenMay, soNQ, "ApDung", hienCo.SoPhienBan,
            $"{tt.TenMay}: Áp dụng {tt.SoPhienBanGoc} → {hienCo.SoPhienBan}");
    }

    private async Task GhiXungDotAsync(ThaoTacNgoaiTuyen tt, string chiTiet)
    {
        Db.SUKIENGIAMSAT.Add(new SUKIENGIAMSAT
        {
            NguonSK = "XungDot",
            MaND = NguoiDung.MaND,
            MoTa = $"Xung đột đồng bộ ngoại tuyến ({tt.BangDuLieu}/{tt.KhoaBanGhi}): {chiTiet}",
            DiemRuiRo = 50,
            ThoiGian = DateTime.Now
        });
        Db.CANHBAO.Add(new CANHBAO
        {
            LoaiCB = "BAT_THUONG",
            MucDo = 2,
            NoiDung = $"Xung đột đồng bộ ngoại tuyến trên {tt.BangDuLieu}/{tt.KhoaBanGhi}: {chiTiet}",
            NgayPhatSinh = DateTime.Now,
            TrangThai = 0
        });
        await Db.SaveChangesAsync();
    }
}
