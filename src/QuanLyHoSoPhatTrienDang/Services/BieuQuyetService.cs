namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Kiểm tra quy tắc biểu quyết ≥ 2/3 theo Điều lệ Đảng (mục 2.3 nhóm 2 & 3, mục 9.3).
/// </summary>
public static class BieuQuyetService
{
    public static void KiemTraHopLe(short? tongSo, short? soCoMat, short? soTanThanh, string nhanToChuc)
    {
        if (tongSo is null or <= 0)
            throw new LoiNghiepVu($"Tổng số thành viên {nhanToChuc} phải lớn hơn 0.");
        if (soCoMat is null or < 0 || soCoMat > tongSo)
            throw new LoiNghiepVu($"Số có mặt ({soCoMat}) phải từ 0 đến tổng số ({tongSo}).");
        if (soTanThanh is null or < 0 || soTanThanh > soCoMat)
            throw new LoiNghiepVu($"Số tán thành ({soTanThanh}) phải từ 0 đến số có mặt ({soCoMat}).");

        // Điều lệ Đảng: số phiếu tán thành phải >= 2/3 tổng số thành viên chính thức / cấp ủy viên
        if (soTanThanh.Value * 3 < tongSo.Value * 2)
        {
            var tyLe = Math.Round((decimal)soTanThanh.Value * 100 / tongSo.Value, 1);
            throw new LoiNghiepVu(
                $"Tỷ lệ tán thành {soTanThanh}/{tongSo} ({tyLe}%) chưa đạt mức tối thiểu 2/3 theo quy định của {nhanToChuc}. Không được phép lưu nghị quyết.");
        }
    }
}
