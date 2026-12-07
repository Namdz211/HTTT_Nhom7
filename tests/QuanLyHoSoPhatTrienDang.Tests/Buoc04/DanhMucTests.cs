using System.Text;
using QuanLyHoSoPhatTrienDang.Services;
using QuanLyHoSoPhatTrienDang.Tests.HaTang;

namespace QuanLyHoSoPhatTrienDang.Tests.Buoc04;

[Collection("CSDL")]
public class DanhMucTests(CsdlTestFixture csdl)
{
    [Fact]
    public async Task NhapLoCsvHocVien_BaoLoiTungDong_DongHopLeLuuDuoc()
    {
        using var db = csdl.TaoDb();
        using var gd = await db.Database.BeginTransactionAsync();

        var cbq1 = new NguoiDungCoDinh("ND00000001", "CBQ", "Đại đội 1", null, "cbq01");
        var service = new HocVienService(db, new PhamViService(cbq1), new NhatKyService(db), cbq1);

        var csv = new StringBuilder();
        csv.AppendLine("MaHV,HoTen,NgaySinh,GioiTinh,Lop,DonVi,NgayVaoDoan");
        csv.AppendLine("HV990001,Nguyễn Văn Hợp Lệ,2004-05-10,Nam,K62-L01,Đại đội 1,2021-03-26"); // dòng 2: hợp lệ
        csv.AppendLine("HV000001,Trùng Mã CSDL,2004-01-01,Nam,K62-L01,Đại đội 1,"); // dòng 3: trùng MaHV
        csv.AppendLine("HV990002,Sai Giới Tính,2004-01-01,Khác,K62-L01,Đại đội 1,"); // dòng 4: sai giới tính
        csv.AppendLine("HV990003,Thiếu Cột"); // dòng 5: thiếu cột
        csv.AppendLine("HV990004,Ngoài Phạm Vi,2004-01-01,Nữ,K62-L01,Đại đội 2,"); // dòng 6: ngoài phạm vi Đại đội 1

        using var ms = new MemoryStream(Encoding.UTF8.GetBytes(csv.ToString()));
        var kq = await service.NhapCsvAsync(ms);

        Assert.Equal(5, kq.TongDong);
        Assert.Equal(1, kq.ThanhCong);
        Assert.Equal(4, kq.SoLoi);
        Assert.Equal([3, 4, 5, 6], kq.LoiDong.Select(l => l.SoDong).ToArray());

        await gd.RollbackAsync();
    }

    [Fact]
    public async Task XoaHocVien_DaCoHoSo_BiChan()
    {
        using var db = csdl.TaoDb();
        var cbq1 = new NguoiDungCoDinh("ND00000001", "CBQ", "Đại đội 1", null, "cbq01");
        var service = new HocVienService(db, new PhamViService(cbq1), new NhatKyService(db), cbq1);

        // HV000001 đã có KETQUAHTRL và tài khoản NGUOIDUNG
        var ex = await Assert.ThrowsAsync<LoiNghiepVu>(() => service.XoaAsync("HV000001"));
        Assert.Contains("Không thể xóa học viên", ex.Message);
    }
}
