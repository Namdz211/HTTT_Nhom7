namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Che dữ liệu nhạy cảm theo quyền R* (Bảng 8, mục 2.3 nhóm 2, bước 7):
/// KetLuanThamTra chỉ hiển thị cho CBT (toàn Học viện) và Chi ủy (CUY) đúng đơn vị của học viên.
/// Học viên và người ngoài chi bộ bị che.
/// </summary>
public class CheDuLieuService(INguoiDungHienTai nguoiDung)
{
    public const string ChuoiDaChe = "[Đã che theo quy định bảo mật R*]";

    public bool DuocXemKetLuanThamTra(string? donViHocVien)
    {
        if (nguoiDung.MaNhom == "CBT") return true;
        if (nguoiDung.MaNhom == "CUY")
        {
            return !string.IsNullOrWhiteSpace(nguoiDung.PhamViDonVi) &&
                   string.Equals(nguoiDung.PhamViDonVi.Trim(), donViHocVien?.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        return false;
    }

    public string? ApDungCheKetLuan(string? ketLuan, string? donViHocVien)
    {
        if (string.IsNullOrEmpty(ketLuan)) return ketLuan;
        return DuocXemKetLuanThamTra(donViHocVien) ? ketLuan : ChuoiDaChe;
    }
}
