using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

public record ThoiHanQuyDinhDong(
    string MaHV,
    string HoTen,
    string Khau,
    DateTime NgayBatDau,
    int HanNgayLamViec,
    int DaQuaNgayLamViec,
    string TrangThai,
    byte MucCanhBao);

/// <summary>
/// Kiểm tra thời hạn quy định (60/30/30 ngày làm việc), quét cảnh báo không trùng lặp,
/// và xác nhận xử lý cảnh báo (hệ thống chỉ nhắc/đề xuất, không tự quyết định).
/// </summary>
public class CanhBaoService(
    AppDbContext db,
    PhamViService phamVi,
    ThamSoService thamSo,
    KeHoachService keHoach,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung)
{
    public async Task<List<CANHBAO>> DanhSachCanhBaoAsync(byte? mucDo, string? loaiCB, byte? trangThai)
    {
        var q = db.CANHBAO.AsNoTracking().AsQueryable();
        if (!phamVi.LaToanHocVien)
        {
            var maHvs = phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).Select(h => h.MaHV);
            q = q.Where(c => c.MaHV != null && maHvs.Contains(c.MaHV));
        }
        if (mucDo.HasValue) q = q.Where(c => c.MucDo == mucDo.Value);
        if (!string.IsNullOrWhiteSpace(loaiCB)) q = q.Where(c => c.LoaiCB == loaiCB.Trim());
        if (trangThai.HasValue) q = q.Where(c => (c.TrangThai ?? 0) == trangThai.Value);

        return await q.OrderByDescending(c => c.MucDo)
            .ThenByDescending(c => c.NgayPhatSinh)
            .Take(200)
            .ToListAsync();
    }

    public async Task<List<ThoiHanQuyDinhDong>> KiemTraThoiHanQuyDinhAsync(
        DateTime? ngayTinhOverride = null, bool truNgayLe = true, IEnumerable<string>? locMaHVs = null)
    {
        var ngayTinh = (ngayTinhOverride ?? thamSo.HomNay()).Date;
        var nlv = truNgayLe ? thamSo.NgayLamViec() : new NgayLamViec([]);
        var hanQdKn = thamSo.LayInt("HAN_QD_KET_NAP", 60);
        var hanQdCt = thamSo.LayInt("HAN_QD_CONG_NHAN", 30);
        var hanChiBoCt = thamSo.LayInt("HAN_CHI_BO_XET_CT", 30);
        var nguongMuc2 = thamSo.LayInt("CON_LAI_MUC2", 10);
        var soThangDuBi = thamSo.LayInt("SO_THANG_DU_BI", 12);

        var hvFilter = locMaHVs?.Select(m => m.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var hvDict = (await phamVi.LocHocVien(db.HOCVIEN.AsNoTracking()).ToListAsync())
            .Where(h => hvFilter == null || hvFilter.Contains(h.MaHV.Trim()))
            .ToDictionary(h => h.MaHV.Trim(), h => h);

        var maHvs = hvDict.Keys.ToList();
        var ketQua = new List<ThoiHanQuyDinhDong>();

        // 1. Quyết định kết nạp: NQKETNAP.NgayHop -> NQDANGUYKN.NgayQDKetNap (60 ngày)
        var nqKns = await db.NQKETNAP.AsNoTracking().Where(n => maHvs.Contains(n.MaHV)).ToListAsync();
        var duKns = (await db.NQDANGUYKN.AsNoTracking().ToListAsync())
            .GroupBy(d => d.SoNQ.Trim()).ToDictionary(g => g.Key, g => g.First());

        foreach (var nq in nqKns)
        {
            var ma = nq.MaHV.Trim();
            if (!hvDict.TryGetValue(ma, out var hv)) continue;
            if (nq.NgayLeKetNap.HasValue) continue; // Đã kết nạp xong rồi thì không còn chờ QĐ kết nạp

            duKns.TryGetValue(nq.SoNQ.Trim(), out var du);
            var ngayXong = du?.NgayQDKetNap;
            var daQua = nlv.Dem(nq.NgayHop, ngayXong ?? ngayTinh);
            var (trangThai, muc) = DanhGiaThoiHan(ngayXong, daQua, hanQdKn, nguongMuc2);
            ketQua.Add(new ThoiHanQuyDinhDong(ma, hv.HoTen, "Quyết định kết nạp", nq.NgayHop, hanQdKn, daQua, trangThai, muc));
        }

        // 2. Quyết định công nhận chính thức: NQCHINHTHUC.NgayHop -> NQDANGUYCT.NgayQDChinhThuc (30 ngày)
        var nqCts = await db.NQCHINHTHUC.AsNoTracking().ToListAsync();
        var duCts = (await db.NQDANGUYCT.AsNoTracking().ToListAsync())
            .GroupBy(d => d.SoNQCT.Trim()).ToDictionary(g => g.Key, g => g.First());
        var nqKnBySo = nqKns.ToDictionary(n => n.SoNQ.Trim(), n => n);

        foreach (var ct in nqCts)
        {
            if (!nqKnBySo.TryGetValue(ct.SoNQ.Trim(), out var nqKn)) continue;
            var ma = nqKn.MaHV.Trim();
            if (!hvDict.TryGetValue(ma, out var hv)) continue;

            duCts.TryGetValue(ct.SoNQCT.Trim(), out var duCt);
            var ngayXong = duCt?.NgayQDChinhThuc;
            var daQua = nlv.Dem(ct.NgayHop, ngayXong ?? ngayTinh);
            var (trangThai, muc) = DanhGiaThoiHan(ngayXong, daQua, hanQdCt, nguongMuc2);
            ketQua.Add(new ThoiHanQuyDinhDong(ma, hv.HoTen, "Quyết định công nhận chính thức", ct.NgayHop, hanQdCt, daQua, trangThai, muc));
        }

        // 3. Chi bộ xét công nhận chính thức: hết 12 tháng dự bị -> NQCHINHTHUC.NgayHop (30 ngày)
        var nqCtBySoNq = nqCts.ToDictionary(c => c.SoNQ.Trim(), c => c);
        foreach (var nq in nqKns.Where(n => n.NgayLeKetNap.HasValue))
        {
            var ma = nq.MaHV.Trim();
            if (!hvDict.TryGetValue(ma, out var hv)) continue;
            if (nqCtBySoNq.ContainsKey(nq.SoNQ.Trim())) continue; // Đã xét rồi (chuyển sang kiểm tra ở mục 2)

            var ngayHetDuBi = nq.NgayLeKetNap!.Value.Date.AddMonths(soThangDuBi);
            if (ngayHetDuBi > ngayTinh) continue;
            var daQua = nlv.Dem(ngayHetDuBi, ngayTinh);
            var (trangThai, muc) = DanhGiaThoiHan(null, daQua, hanChiBoCt, nguongMuc2);
            ketQua.Add(new ThoiHanQuyDinhDong(ma, hv.HoTen, "Chi bộ xét công nhận chính thức", ngayHetDuBi, hanChiBoCt, daQua, trangThai, muc));
        }

        return ketQua.OrderByDescending(x => x.MucCanhBao).ThenByDescending(x => x.DaQuaNgayLamViec).ToList();
    }

    /// <summary>
    /// Quét lệch kế hoạch và thời hạn quy định, sinh CANHBAO (không trùng cùng LoaiCB/MaHV/ngày).
    /// </summary>
    public async Task<int> QuetVaSinhCanhBaoAsync(DateTime? ngayTinhOverride = null)
    {
        var ngayTinh = (ngayTinhOverride ?? thamSo.HomNay()).Date;
        var homNayThuc = DateTime.Today;
        var soMoi = 0;

        var daCoHomNay = (await db.CANHBAO.AsNoTracking()
            .Where(c => c.NgayPhatSinh != null && c.NgayPhatSinh >= homNayThuc && c.NgayPhatSinh < homNayThuc.AddDays(1))
            .Select(c => new { c.LoaiCB, c.MaHV })
            .ToListAsync())
            .Select(x => $"{x.LoaiCB}|{x.MaHV?.Trim()}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        void ThemNeuChuaCo(string loai, string maHV, byte muc, string noiDung)
        {
            if (muc == 0) return; // MAU_THUAN G7: mức 0 không sinh dòng CANHBAO
            var key = $"{loai}|{maHV.Trim()}";
            if (!daCoHomNay.Add(key)) return;
            db.CANHBAO.Add(new CANHBAO
            {
                MaHV = maHV.Trim(),
                LoaiCB = loai,
                MucDo = muc,
                NoiDung = noiDung,
                NgayPhatSinh = DateTime.Now,
                TrangThai = 0
            });
            soMoi++;
        }

        // Lệch kế hoạch (chỉ sinh cảnh báo cho khâu CHƯA hoàn thành, mức >= 2)
        var lechs = await keHoach.TheoDoiLechKeHoachAsync(ngayTinhOverride: ngayTinh);
        foreach (var l in lechs.Where(x => x.NgayXetThucTe == null && x.MucCanhBao >= 2))
        {
            ThemNeuChuaCo("LECH_KH", l.MaHV, l.MucCanhBao,
                $"Học viên {l.HoTen} ({l.MaHV}) chậm mốc xét kế hoạch {l.MaKH} {l.DoLechNgay} ngày.");
        }

        // Thời hạn quy định (chỉ sinh mức >= 2)
        var thoiHans = await KiemTraThoiHanQuyDinhAsync(ngayTinhOverride: ngayTinh);
        foreach (var th in thoiHans.Where(x => x.MucCanhBao >= 2))
        {
            ThemNeuChuaCo("TRE_HAN", th.MaHV, th.MucCanhBao,
                $"Khâu '{th.Khau}' của {th.HoTen} ({th.MaHV}): đã qua {th.DaQuaNgayLamViec}/{th.HanNgayLamViec} ngày làm việc ({th.TrangThai}).");
        }

        if (soMoi > 0)
            await db.SaveChangesAsync();

        return soMoi;
    }

    public async Task XacNhanXuLyAsync(long maCB)
    {
        var cb = await db.CANHBAO.FirstOrDefaultAsync(c => c.MaCB == maCB)
            ?? throw new LoiNghiepVu($"Không tìm thấy cảnh báo #{maCB}.");
        if (!string.IsNullOrWhiteSpace(cb.MaHV))
            await phamVi.KiemTraHocVienAsync(db, cb.MaHV);

        cb.TrangThai = 1;
        cb.MaNDXuLy = nguoiDung.MaND;
        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(nguoiDung.MaND, "CANHBAO", maCB.ToString(), 'U', null, "{\"TrangThai\":1}");
    }

    private static (string TrangThai, byte Muc) DanhGiaThoiHan(DateTime? ngayXong, int daQua, int han, int nguongMuc2)
    {
        if (ngayXong.HasValue)
            return ($"Xong {ngayXong.Value:dd/MM/yyyy}", 0);
        if (daQua > han)
            return ("Quá hạn", 3);
        if (han - daQua <= nguongMuc2)
            return ("Đang chờ", 2);
        return ("Đang chờ", 0);
    }
}
