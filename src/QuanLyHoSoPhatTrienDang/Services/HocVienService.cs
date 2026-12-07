using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

public record TrangKetQua<T>(List<T> DanhSach, int TongSo, int Trang, int TongTrang);

public class HocVienService(
    AppDbContext db,
    PhamViService phamVi,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung)
{
    private const int KichThuocTrang = 30;

    public async Task<TrangKetQua<HOCVIEN>> TimKiemAsync(string? tuKhoa, string? donVi, int trang = 1)
    {
        if (trang < 1) trang = 1;
        var q = phamVi.LocHocVien(db.HOCVIEN.AsNoTracking());

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var tk = tuKhoa.Trim();
            q = q.Where(h => h.MaHV.Contains(tk) || h.HoTen.Contains(tk) || h.Lop.Contains(tk));
        }
        if (!string.IsNullOrWhiteSpace(donVi))
        {
            var dv = donVi.Trim();
            q = q.Where(h => h.DonVi == dv);
        }

        var tongSo = await q.CountAsync();
        var tongTrang = Math.Max(1, (int)Math.Ceiling(tongSo / (double)KichThuocTrang));
        if (trang > tongTrang) trang = tongTrang;

        var ds = await q.OrderBy(h => h.MaHV)
            .Skip((trang - 1) * KichThuocTrang)
            .Take(KichThuocTrang)
            .ToListAsync();

        return new TrangKetQua<HOCVIEN>(ds, tongSo, trang, tongTrang);
    }

    public async Task<HOCVIEN> LayTheoMaAsync(string maHV) =>
        await phamVi.KiemTraHocVienAsync(db, maHV);

    public async Task ThemAsync(HOCVIEN hv)
    {
        hv.MaHV = hv.MaHV.Trim();
        hv.HoTen = hv.HoTen.Trim();
        hv.Lop = hv.Lop.Trim();
        hv.DonVi = hv.DonVi.Trim();
        hv.GioiTinh = hv.GioiTinh?.Trim();

        phamVi.KiemTraDonVi(hv.DonVi);
        KiemTraHopLe(hv);

        if (await db.HOCVIEN.AnyAsync(h => h.MaHV == hv.MaHV))
            throw new LoiNghiepVu($"Mã học viên {hv.MaHV} đã tồn tại.");

        db.HOCVIEN.Add(hv);
        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(nguoiDung.MaND, "HOCVIEN", hv.MaHV, 'I', null,
            GiaoDichServiceBase.TomTatAnToan("HOCVIEN", hv));
    }

    public async Task SuaAsync(HOCVIEN moi)
    {
        var ma = moi.MaHV.Trim();
        var cu = await db.HOCVIEN.FirstOrDefaultAsync(h => h.MaHV == ma)
            ?? throw new LoiNghiepVu($"Không tìm thấy học viên {ma}.");

        phamVi.KiemTraDonVi(cu.DonVi);
        phamVi.KiemTraDonVi(moi.DonVi);

        moi.HoTen = moi.HoTen.Trim();
        moi.Lop = moi.Lop.Trim();
        moi.DonVi = moi.DonVi.Trim();
        moi.GioiTinh = moi.GioiTinh?.Trim();
        KiemTraHopLe(moi);

        var giaTriCu = GiaoDichServiceBase.TomTatAnToan("HOCVIEN", cu);
        cu.HoTen = moi.HoTen;
        cu.NgaySinh = moi.NgaySinh;
        cu.GioiTinh = moi.GioiTinh;
        cu.Lop = moi.Lop;
        cu.DonVi = moi.DonVi;
        cu.NgayVaoDoan = moi.NgayVaoDoan;

        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(nguoiDung.MaND, "HOCVIEN", cu.MaHV, 'U', giaTriCu,
            GiaoDichServiceBase.TomTatAnToan("HOCVIEN", cu));
    }

    public async Task XoaAsync(string maHV)
    {
        var ma = maHV.Trim();
        var hv = await db.HOCVIEN.FirstOrDefaultAsync(h => h.MaHV == ma)
            ?? throw new LoiNghiepVu($"Không tìm thấy học viên {ma}.");
        phamVi.KiemTraDonVi(hv.DonVi);

        var coHoSo =
            await db.CT_DSNGUON.AnyAsync(x => x.MaHV == ma) ||
            await db.GIAYCNBD.AnyAsync(x => x.MaHV == ma) ||
            await db.DONXIN.AnyAsync(x => x.MaHV == ma) ||
            await db.LYLICH.AnyAsync(x => x.MaHV == ma) ||
            await db.NQKETNAP.AnyAsync(x => x.MaHV == ma) ||
            await db.DANGVIEN.AnyAsync(x => x.MaHV == ma) ||
            await db.NGUOIDUNG.AnyAsync(x => x.MaHV == ma) ||
            await db.KETQUAHTRL.AnyAsync(x => x.MaHV == ma);

        if (coHoSo)
            throw new LoiNghiepVu($"Không thể xóa học viên {ma} vì đã có hồ sơ, kết quả học tập hoặc tài khoản liên quan.");

        var giaTriCu = GiaoDichServiceBase.TomTatAnToan("HOCVIEN", hv);
        db.HOCVIEN.Remove(hv);
        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(nguoiDung.MaND, "HOCVIEN", ma, 'D', giaTriCu, null);
    }

    public async Task<KetQuaNhapLo> NhapCsvAsync(Stream stream)
    {
        var cacDong = NhapLoCsvService.DocCsv(stream, boQuaTieuDe: true);
        var loi = new List<LoiDongCsv>();
        var maDaCo = (await db.HOCVIEN.AsNoTracking().Select(h => h.MaHV).ToListAsync())
            .Select(m => m.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var danhSachThem = new List<HOCVIEN>();

        for (var i = 0; i < cacDong.Count; i++)
        {
            var soDong = i + 2; // dòng 1 là tiêu đề
            var c = cacDong[i];
            if (c.Length < 6)
            {
                loi.Add(new LoiDongCsv(soDong, "Thiếu cột bắt buộc (cần tối thiểu 6 cột: MaHV,HoTen,NgaySinh,GioiTinh,Lop,DonVi[,NgayVaoDoan])."));
                continue;
            }

            var maHV = c[0].Trim();
            var hoTen = c[1].Trim();
            var ngaySinhStr = c[2].Trim();
            var gioiTinh = c[3].Trim();
            var lop = c[4].Trim();
            var donVi = c[5].Trim();
            var ngayDoanStr = c.Length > 6 ? c[6].Trim() : "";

            if (string.IsNullOrEmpty(maHV) || string.IsNullOrEmpty(hoTen) || string.IsNullOrEmpty(lop) || string.IsNullOrEmpty(donVi))
            {
                loi.Add(new LoiDongCsv(soDong, "MaHV, HoTen, Lop hoặc DonVi bị trống."));
                continue;
            }
            if (maHV.Length > 10)
            {
                loi.Add(new LoiDongCsv(soDong, $"MaHV '{maHV}' vượt quá 10 ký tự."));
                continue;
            }
            if (!maDaCo.Add(maHV))
            {
                loi.Add(new LoiDongCsv(soDong, $"Mã học viên '{maHV}' đã tồn tại hoặc bị trùng trong tệp."));
                continue;
            }
            if (!NhapLoCsvService.ThuPhanTichNgay(ngaySinhStr, out var ngaySinh))
            {
                loi.Add(new LoiDongCsv(soDong, $"Ngày sinh '{ngaySinhStr}' không hợp lệ (dùng yyyy-MM-dd hoặc dd/MM/yyyy)."));
                continue;
            }
            if (gioiTinh is not ("Nam" or "Nữ"))
            {
                loi.Add(new LoiDongCsv(soDong, $"Giới tính '{gioiTinh}' không hợp lệ (chỉ nhận 'Nam' hoặc 'Nữ')."));
                continue;
            }
            DateTime? ngayDoan = null;
            if (!string.IsNullOrEmpty(ngayDoanStr))
            {
                if (!NhapLoCsvService.ThuPhanTichNgay(ngayDoanStr, out var d))
                {
                    loi.Add(new LoiDongCsv(soDong, $"Ngày vào Đoàn '{ngayDoanStr}' không hợp lệ."));
                    continue;
                }
                ngayDoan = d;
            }
            try
            {
                phamVi.KiemTraDonVi(donVi);
            }
            catch (KhongCoQuyen ex)
            {
                loi.Add(new LoiDongCsv(soDong, ex.Message));
                continue;
            }

            danhSachThem.Add(new HOCVIEN
            {
                MaHV = maHV,
                HoTen = hoTen,
                NgaySinh = ngaySinh,
                GioiTinh = gioiTinh,
                Lop = lop,
                DonVi = donVi,
                NgayVaoDoan = ngayDoan
            });
        }

        if (danhSachThem.Count > 0)
        {
            db.HOCVIEN.AddRange(danhSachThem);
            await db.SaveChangesAsync();
            await nhatKy.GhiAsync(nguoiDung.MaND, "HOCVIEN", "NHAP_CSV", 'I', null,
                $"{{\"ThanhCong\":{danhSachThem.Count},\"SoLoi\":{loi.Count}}}");
        }

        return new KetQuaNhapLo(cacDong.Count, danhSachThem.Count, loi);
    }

    private static void KiemTraHopLe(HOCVIEN hv)
    {
        if (hv.GioiTinh is not ("Nam" or "Nữ"))
            throw new LoiNghiepVu("Giới tính chỉ nhận 'Nam' hoặc 'Nữ'.");
        if (hv.NgayVaoDoan.HasValue && hv.NgayVaoDoan.Value < hv.NgaySinh)
            throw new LoiNghiepVu("Ngày vào Đoàn không thể trước ngày sinh.");
    }
}
