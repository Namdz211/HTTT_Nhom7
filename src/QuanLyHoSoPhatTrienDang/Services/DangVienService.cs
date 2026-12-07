using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

public class DangVienService(
    AppDbContext db,
    PhamViService phamVi,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung)
{
    private const int KichThuocTrang = 30;

    public async Task<TrangKetQua<DANGVIEN>> TimKiemAsync(string? tuKhoa, string? chiBo, string? loai, int trang = 1)
    {
        if (trang < 1) trang = 1;
        var q = phamVi.LocDangVien(db.DANGVIEN.AsNoTracking());

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var tk = tuKhoa.Trim();
            q = q.Where(d => d.MaDV.Contains(tk) || d.HoTen.Contains(tk) || (d.ChucVu != null && d.ChucVu.Contains(tk)));
        }
        if (!string.IsNullOrWhiteSpace(chiBo))
            q = q.Where(d => d.ChiBo == chiBo.Trim());
        if (loai == "ChinhThuc")
            q = q.Where(d => d.NgayChinhThuc != null);
        else if (loai == "DuBi")
            q = q.Where(d => d.NgayChinhThuc == null);

        var tongSo = await q.CountAsync();
        var tongTrang = Math.Max(1, (int)Math.Ceiling(tongSo / (double)KichThuocTrang));
        if (trang > tongTrang) trang = tongTrang;

        var ds = await q.OrderBy(d => d.MaDV)
            .Skip((trang - 1) * KichThuocTrang)
            .Take(KichThuocTrang)
            .ToListAsync();

        return new TrangKetQua<DANGVIEN>(ds, tongSo, trang, tongTrang);
    }

    public async Task<DANGVIEN> LayTheoMaAsync(string maDV)
    {
        var dv = await db.DANGVIEN.AsNoTracking().FirstOrDefaultAsync(d => d.MaDV == maDV.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy đảng viên {maDV}.");
        phamVi.KiemTraDonVi(dv.ChiBo);
        return dv;
    }

    public async Task ThemAsync(DANGVIEN dv)
    {
        dv.MaDV = dv.MaDV.Trim();
        dv.HoTen = dv.HoTen.Trim();
        dv.ChiBo = dv.ChiBo.Trim();
        dv.ChucVu = dv.ChucVu?.Trim();
        dv.MaHV = string.IsNullOrWhiteSpace(dv.MaHV) ? null : dv.MaHV.Trim();

        phamVi.KiemTraDonVi(dv.ChiBo);
        await KiemTraHopLeAsync(dv, laThem: true);

        db.DANGVIEN.Add(dv);
        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(nguoiDung.MaND, "DANGVIEN", dv.MaDV, 'I', null,
            GiaoDichServiceBase.TomTatAnToan("DANGVIEN", dv));
    }

    public async Task SuaAsync(DANGVIEN moi)
    {
        var ma = moi.MaDV.Trim();
        var cu = await db.DANGVIEN.FirstOrDefaultAsync(d => d.MaDV == ma)
            ?? throw new LoiNghiepVu($"Không tìm thấy đảng viên {ma}.");

        phamVi.KiemTraDonVi(cu.ChiBo);
        phamVi.KiemTraDonVi(moi.ChiBo);

        moi.HoTen = moi.HoTen.Trim();
        moi.ChiBo = moi.ChiBo.Trim();
        moi.ChucVu = moi.ChucVu?.Trim();
        moi.MaHV = string.IsNullOrWhiteSpace(moi.MaHV) ? null : moi.MaHV.Trim();
        await KiemTraHopLeAsync(moi, laThem: false);

        var giaTriCu = GiaoDichServiceBase.TomTatAnToan("DANGVIEN", cu);
        cu.HoTen = moi.HoTen;
        cu.ChucVu = moi.ChucVu;
        cu.ChiBo = moi.ChiBo;
        cu.NgayVaoDang = moi.NgayVaoDang;
        cu.NgayChinhThuc = moi.NgayChinhThuc;
        cu.MaHV = moi.MaHV;

        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(nguoiDung.MaND, "DANGVIEN", ma, 'U', giaTriCu,
            GiaoDichServiceBase.TomTatAnToan("DANGVIEN", cu));
    }

    public async Task XoaAsync(string maDV)
    {
        var ma = maDV.Trim();
        var dv = await db.DANGVIEN.FirstOrDefaultAsync(d => d.MaDV == ma)
            ?? throw new LoiNghiepVu($"Không tìm thấy đảng viên {ma}.");
        phamVi.KiemTraDonVi(dv.ChiBo);

        var dangDung =
            await db.GIAYGT.AnyAsync(g => g.MaDV == ma) ||
            await db.NQKETNAP.AnyAsync(n => n.MaDVGiupDo == ma) ||
            await db.BANNHANXET.AnyAsync(b => b.MaDV == ma);
        if (dangDung)
            throw new LoiNghiepVu($"Không thể xóa đảng viên {ma} vì đang tham gia giới thiệu, giúp đỡ hoặc nhận xét.");

        var giaTriCu = GiaoDichServiceBase.TomTatAnToan("DANGVIEN", dv);
        db.DANGVIEN.Remove(dv);
        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(nguoiDung.MaND, "DANGVIEN", ma, 'D', giaTriCu, null);
    }

    public async Task<KetQuaNhapLo> NhapCsvAsync(Stream stream)
    {
        var cacDong = NhapLoCsvService.DocCsv(stream, boQuaTieuDe: true);
        var loi = new List<LoiDongCsv>();
        var maDaCo = (await db.DANGVIEN.AsNoTracking().Select(d => d.MaDV).ToListAsync())
            .Select(m => m.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var danhSachThem = new List<DANGVIEN>();

        for (var i = 0; i < cacDong.Count; i++)
        {
            var soDong = i + 2;
            var c = cacDong[i];
            if (c.Length < 5)
            {
                loi.Add(new LoiDongCsv(soDong, "Thiếu cột (cần: MaDV,HoTen,ChucVu,ChiBo,NgayVaoDang[,NgayChinhThuc,MaHV])."));
                continue;
            }

            var maDV = c[0].Trim();
            var hoTen = c[1].Trim();
            var chucVu = c[2].Trim();
            var chiBo = c[3].Trim();
            var ngayVaoStr = c[4].Trim();
            var ngayCtStr = c.Length > 5 ? c[5].Trim() : "";
            var maHV = c.Length > 6 ? c[6].Trim() : "";

            if (string.IsNullOrEmpty(maDV) || string.IsNullOrEmpty(hoTen) || string.IsNullOrEmpty(chiBo))
            {
                loi.Add(new LoiDongCsv(soDong, "MaDV, HoTen hoặc ChiBo bị trống."));
                continue;
            }
            if (!maDaCo.Add(maDV))
            {
                loi.Add(new LoiDongCsv(soDong, $"Mã đảng viên '{maDV}' đã tồn tại hoặc trùng trong tệp."));
                continue;
            }
            DateTime? ngayVao = null;
            if (!string.IsNullOrEmpty(ngayVaoStr))
            {
                if (!NhapLoCsvService.ThuPhanTichNgay(ngayVaoStr, out var d))
                {
                    loi.Add(new LoiDongCsv(soDong, $"Ngày vào Đảng '{ngayVaoStr}' không hợp lệ."));
                    continue;
                }
                ngayVao = d;
            }
            DateTime? ngayCt = null;
            if (!string.IsNullOrEmpty(ngayCtStr))
            {
                if (!NhapLoCsvService.ThuPhanTichNgay(ngayCtStr, out var d))
                {
                    loi.Add(new LoiDongCsv(soDong, $"Ngày chính thức '{ngayCtStr}' không hợp lệ."));
                    continue;
                }
                ngayCt = d;
            }
            if (ngayVao.HasValue && ngayCt.HasValue && ngayCt.Value < ngayVao.Value)
            {
                loi.Add(new LoiDongCsv(soDong, "Ngày chính thức không được trước ngày vào Đảng."));
                continue;
            }

            try
            {
                phamVi.KiemTraDonVi(chiBo);
            }
            catch (KhongCoQuyen ex)
            {
                loi.Add(new LoiDongCsv(soDong, ex.Message));
                continue;
            }

            danhSachThem.Add(new DANGVIEN
            {
                MaDV = maDV,
                HoTen = hoTen,
                ChucVu = string.IsNullOrEmpty(chucVu) ? null : chucVu,
                ChiBo = chiBo,
                NgayVaoDang = ngayVao,
                NgayChinhThuc = ngayCt,
                MaHV = string.IsNullOrEmpty(maHV) ? null : maHV
            });
        }

        if (danhSachThem.Count > 0)
        {
            db.DANGVIEN.AddRange(danhSachThem);
            await db.SaveChangesAsync();
            await nhatKy.GhiAsync(nguoiDung.MaND, "DANGVIEN", "NHAP_CSV", 'I', null,
                $"{{\"ThanhCong\":{danhSachThem.Count},\"SoLoi\":{loi.Count}}}");
        }

        return new KetQuaNhapLo(cacDong.Count, danhSachThem.Count, loi);
    }

    private async Task KiemTraHopLeAsync(DANGVIEN dv, bool laThem)
    {
        if (laThem && await db.DANGVIEN.AnyAsync(d => d.MaDV == dv.MaDV))
            throw new LoiNghiepVu($"Mã đảng viên {dv.MaDV} đã tồn tại.");
        if (dv.NgayVaoDang.HasValue && dv.NgayChinhThuc.HasValue && dv.NgayChinhThuc.Value < dv.NgayVaoDang.Value)
            throw new LoiNghiepVu("Ngày công nhận chính thức không thể trước ngày vào Đảng.");
        if (!string.IsNullOrWhiteSpace(dv.MaHV))
        {
            if (!await db.HOCVIEN.AnyAsync(h => h.MaHV == dv.MaHV))
                throw new LoiNghiepVu($"Không tồn tại học viên {dv.MaHV}.");
            if (await db.DANGVIEN.AnyAsync(d => d.MaHV == dv.MaHV && d.MaDV != dv.MaDV))
                throw new LoiNghiepVu($"Học viên {dv.MaHV} đã được gắn với một mã đảng viên khác.");
        }
    }
}
