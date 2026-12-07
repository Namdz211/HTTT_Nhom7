using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Thực thi lọc phạm vi đơn vị (PhamViDonVi) ở tầng Service theo quy tắc:
/// - CBT và QTR có PhamViDonVi = NULL -> xem toàn Học viện.
/// - HVI chỉ xem bản ghi của chính MaHV của mình (và thuộc đơn vị của mình).
/// - CBQ và Chi ủy chỉ truy cập học viên/đảng viên trong đúng PhamViDonVi (ChiBo = PhamViDonVi).
/// </summary>
public class PhamViService(INguoiDungHienTai nguoiDung)
{
    public bool LaToanHocVien =>
        string.IsNullOrWhiteSpace(nguoiDung.PhamViDonVi) && nguoiDung.MaNhom is "CBT" or "QTR";

    public IQueryable<HOCVIEN> LocHocVien(IQueryable<HOCVIEN> q)
    {
        if (nguoiDung.MaNhom == "HVI")
        {
            if (string.IsNullOrWhiteSpace(nguoiDung.MaHV)) return q.Where(_ => false);
            return q.Where(h => h.MaHV == nguoiDung.MaHV);
        }

        if (LaToanHocVien) return q;

        if (string.IsNullOrWhiteSpace(nguoiDung.PhamViDonVi))
            return q.Where(_ => false);

        var donVi = nguoiDung.PhamViDonVi;
        return q.Where(h => h.DonVi == donVi);
    }

    public IQueryable<DANGVIEN> LocDangVien(IQueryable<DANGVIEN> q)
    {
        if (LaToanHocVien) return q;
        if (string.IsNullOrWhiteSpace(nguoiDung.PhamViDonVi))
            return q.Where(_ => false);

        var chiBo = nguoiDung.PhamViDonVi;
        return q.Where(d => d.ChiBo == chiBo);
    }

    public void KiemTraDonVi(string? donVi)
    {
        if (LaToanHocVien) return;
        if (string.IsNullOrWhiteSpace(nguoiDung.PhamViDonVi) ||
            !string.Equals(nguoiDung.PhamViDonVi.Trim(), donVi?.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new KhongCoQuyen($"Ngoài phạm vi đơn vị được phân công ({nguoiDung.PhamViDonVi ?? "chưa gán"}).");
        }
    }

    public async Task<HOCVIEN> KiemTraHocVienAsync(AppDbContext db, string maHV)
    {
        var hv = await db.HOCVIEN.AsNoTracking().FirstOrDefaultAsync(h => h.MaHV == maHV.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy học viên {maHV}.");

        if (nguoiDung.MaNhom == "HVI")
        {
            if (!string.Equals(nguoiDung.MaHV?.Trim(), hv.MaHV.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new KhongCoQuyen("Học viên chỉ được truy cập hồ sơ của chính mình.");
            return hv;
        }

        KiemTraDonVi(hv.DonVi);
        return hv;
    }

    public async Task<List<string>> DanhSachDonViAsync(AppDbContext db)
    {
        if (!LaToanHocVien)
            return string.IsNullOrWhiteSpace(nguoiDung.PhamViDonVi) ? [] : [nguoiDung.PhamViDonVi];

        return await db.HOCVIEN.AsNoTracking()
            .Where(h => h.DonVi != null)
            .Select(h => h.DonVi!)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync();
    }
}
