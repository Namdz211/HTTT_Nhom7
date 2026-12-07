using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// ISR Phần S – Giám sát an ninh dữ liệu (mục 6.3):
/// - Xem > 50 lý lịch trong 10 phút -> 80 điểm rủi ro.
/// - Đăng nhập sai >= 3 lần trong 15 phút -> 70 điểm.
/// - Sửa/xóa dữ liệu ngoài giờ làm việc (tham số THAMSO) -> 75 điểm.
/// Điểm >= NGUONG_RUI_RO (70) -> sinh cảnh báo BAT_THUONG mức 3.
/// </summary>
public class GiamSatService(AppDbContext db, ThamSoService thamSo)
{
    public async Task<List<SUKIENGIAMSAT>> DanhSachSuKienAsync(string? nguon = null, byte? tuDiem = null)
    {
        var q = db.SUKIENGIAMSAT.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(nguon)) q = q.Where(s => s.NguonSK == nguon.Trim());
        if (tuDiem.HasValue) q = q.Where(s => s.DiemRuiRo >= tuDiem.Value);
        return await q.OrderByDescending(s => s.ThoiGian).ThenByDescending(s => s.MaSK).Take(200).ToListAsync();
    }

    public async Task<List<SUKIENGIAMSAT>> QuetSuKienGiamSatAsync(DateTime? mocThoiGian = null)
    {
        var moc = mocThoiGian ?? DateTime.Now;
        var nguongRuiRo = (byte)thamSo.LayInt("NGUONG_RUI_RO", 70);
        var gioTu = TimeSpan.TryParse(thamSo.Lay("GIO_LAM_VIEC_TU", "07:00"), out var t1) ? t1 : new TimeSpan(7, 0, 0);
        var gioDen = TimeSpan.TryParse(thamSo.Lay("GIO_LAM_VIEC_DEN", "17:00"), out var t2) ? t2 : new TimeSpan(17, 0, 0);

        var suKienMoi = new List<SUKIENGIAMSAT>();

        // 1. Quy tắc 1: xem > 50 lý lịch trong 10 phút gần nhất -> 80 điểm
        var moc10Phut = moc.AddMinutes(-10);
        var xemLyLich = await db.NHATKYTHAOTAC.AsNoTracking()
            .Where(n => n.BangDuLieu == "LYLICH" && n.HanhDong == "V" && n.ThoiGian >= moc10Phut && n.ThoiGian <= moc)
            .GroupBy(n => n.MaND)
            .Select(g => new { MaND = g.Key, SoLan = g.Count() })
            .Where(x => x.SoLan > 50)
            .ToListAsync();

        foreach (var x in xemLyLich)
        {
            await ThemSuKienNeuChuaCoAsync(suKienMoi, nguongRuiRo, "QuyTac", x.MaND, 80,
                $"Truy cập bất thường: xem {x.SoLan} hồ sơ lý lịch trong 10 phút (> 50).", moc);
        }

        // 2. Quy tắc 2: đăng nhập sai >= 3 lần trong 15 phút -> 70 điểm
        var moc15Phut = moc.AddMinutes(-15);
        var saiNhieu = await db.LICHSUDANGNHAP.AsNoTracking()
            .Where(l => l.KetQua == 0 && l.ThoiGian >= moc15Phut && l.ThoiGian <= moc)
            .GroupBy(l => l.MaND)
            .Select(g => new { MaND = g.Key, SoLan = g.Count() })
            .Where(x => x.SoLan >= 3)
            .ToListAsync();

        foreach (var x in saiNhieu)
        {
            await ThemSuKienNeuChuaCoAsync(suKienMoi, nguongRuiRo, "QuyTac", x.MaND, 70,
                $"Đăng nhập sai liên tiếp {x.SoLan} lần trong 15 phút.", moc);
        }

        // 3. Quy tắc 3: sửa/xóa dữ liệu ngoài giờ làm việc trong 60 phút gần nhất -> 75 điểm
        var moc60Phut = moc.AddMinutes(-60);
        var suaGhi = await db.NHATKYTHAOTAC.AsNoTracking()
            .Where(n => (n.HanhDong == "U" || n.HanhDong == "D") && n.ThoiGian >= moc60Phut && n.ThoiGian <= moc)
            .ToListAsync();

        foreach (var g in suaGhi.Where(n => n.ThoiGian.TimeOfDay < gioTu || n.ThoiGian.TimeOfDay > gioDen)
                     .GroupBy(n => n.MaND.Trim()))
        {
            await ThemSuKienNeuChuaCoAsync(suKienMoi, nguongRuiRo, "QuyTac", g.Key, 75,
                $"Sửa/xóa {g.Count()} bản ghi ngoài giờ làm việc ({gioTu:hh\\:mm}–{gioDen:hh\\:mm}).", moc);
        }

        if (suKienMoi.Count > 0)
            await db.SaveChangesAsync();

        return suKienMoi;
    }

    private async Task ThemSuKienNeuChuaCoAsync(
        List<SUKIENGIAMSAT> ds,
        byte nguongRuiRo,
        string nguon,
        string maND,
        byte diem,
        string moTa,
        DateTime moc)
    {
        var tuNgay = moc.Date;
        var daCo = await db.SUKIENGIAMSAT.AsNoTracking()
            .AnyAsync(s => s.NguonSK == nguon && s.MaND == maND.Trim() && s.DiemRuiRo == diem && s.ThoiGian >= tuNgay);
        if (daCo) return;

        var sk = new SUKIENGIAMSAT
        {
            NguonSK = nguon,
            MaND = maND.Trim(),
            MoTa = moTa,
            DiemRuiRo = diem,
            ThoiGian = moc
        };
        db.SUKIENGIAMSAT.Add(sk);
        ds.Add(sk);

        if (diem >= nguongRuiRo)
        {
            db.CANHBAO.Add(new CANHBAO
            {
                LoaiCB = "BAT_THUONG",
                MucDo = 3,
                NoiDung = $"[Giám sát rủi ro {diem}đ - {maND.Trim()}] {moTa}",
                NgayPhatSinh = moc,
                TrangThai = 0
            });
        }
    }
}
