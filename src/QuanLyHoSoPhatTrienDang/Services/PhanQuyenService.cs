using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

public enum HanhDongQuyen
{
    Xem,
    Them,
    Sua,
    Xoa,
    Duyet
}

/// <summary>
/// Quản lý và kiểm tra phân quyền theo bảng PHANQUYEN (MaNhom × MaQuyen × Xem/Them/Sua/Xoa/Duyet).
/// </summary>
public class PhanQuyenService(AppDbContext db, NhatKyService nhatKy, INguoiDungHienTai nguoiDung)
{
    public async Task<bool> CoQuyenAsync(string maNhom, string maQuyen, HanhDongQuyen hanhDong)
    {
        if (string.IsNullOrWhiteSpace(maNhom) || string.IsNullOrWhiteSpace(maQuyen))
            return false;

        var pq = await db.PHANQUYEN.AsNoTracking()
            .FirstOrDefaultAsync(p => p.MaNhom == maNhom && p.MaQuyen == maQuyen);
        if (pq == null) return false;

        return hanhDong switch
        {
            HanhDongQuyen.Xem => pq.Xem == true,
            HanhDongQuyen.Them => pq.Them == true,
            HanhDongQuyen.Sua => pq.Sua == true,
            HanhDongQuyen.Xoa => pq.Xoa == true,
            HanhDongQuyen.Duyet => pq.Duyet == true,
            _ => false
        };
    }

    public async Task<Dictionary<string, PHANQUYEN>> LayBangQuyenNhomAsync(string maNhom)
    {
        if (string.IsNullOrWhiteSpace(maNhom)) return new();
        return await db.PHANQUYEN.AsNoTracking()
            .Where(p => p.MaNhom == maNhom)
            .ToDictionaryAsync(p => p.MaQuyen.Trim(), StringComparer.OrdinalIgnoreCase);
    }

    public async Task<HashSet<string>> LayMaQuyenXemAsync(string maNhom)
    {
        if (string.IsNullOrWhiteSpace(maNhom)) return [];
        var list = await db.PHANQUYEN.AsNoTracking()
            .Where(p => p.MaNhom == maNhom && p.Xem == true)
            .Select(p => p.MaQuyen)
            .ToListAsync();
        return list.Select(x => x.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public async Task LuuPhanQuyenAsync(string maNhom, IEnumerable<PHANQUYEN> danhSach)
    {
        var tonTai = await db.NHOMNGUOIDUNG.AnyAsync(n => n.MaNhom == maNhom);
        if (!tonTai) throw new LoiNghiepVu($"Không tìm thấy nhóm {maNhom}.");

        var hienCo = await db.PHANQUYEN.Where(p => p.MaNhom == maNhom).ToListAsync();
        db.PHANQUYEN.RemoveRange(hienCo);

        foreach (var item in danhSach)
        {
            var xem = item.Xem == true;
            var them = item.Them == true;
            var sua = item.Sua == true;
            var xoa = item.Xoa == true;
            var duyet = item.Duyet == true;
            if (!xem && !them && !sua && !xoa && !duyet) continue;

            db.PHANQUYEN.Add(new PHANQUYEN
            {
                MaNhom = maNhom,
                MaQuyen = item.MaQuyen.Trim(),
                Xem = xem,
                Them = them,
                Sua = sua,
                Xoa = xoa,
                Duyet = duyet
            });
        }

        await db.SaveChangesAsync();
        await nhatKy.GhiAsync(nguoiDung.MaND, "PHANQUYEN", maNhom, 'U', null, $"{{\"CapNhatNhom\":\"{maNhom}\"}}");
    }
}
