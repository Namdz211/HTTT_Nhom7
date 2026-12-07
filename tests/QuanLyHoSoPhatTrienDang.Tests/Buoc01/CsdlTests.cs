using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Tests.HaTang;

namespace QuanLyHoSoPhatTrienDang.Tests.Buoc01;

[Collection("CSDL")]
public class CsdlTests(CsdlTestFixture csdl)
{
    [Fact]
    public void CoDu33BangCuaBaoCaoVa2BangBoSung()
    {
        Assert.Equal(35, (int)csdl.Scalar("SELECT COUNT(*) FROM sys.tables")!);
        Assert.Equal(1, (int)csdl.Scalar("SELECT COUNT(*) FROM sys.tables WHERE name='DANHMUCNGAYLE'")!);
        Assert.Equal(1, (int)csdl.Scalar("SELECT COUNT(*) FROM sys.tables WHERE name='THAMSO'")!);
    }

    [Fact]
    public void DuLieuMau_Du3000HocVien_400DangVien_5Nhom()
    {
        using var db = csdl.TaoDb();
        Assert.Equal(3000, db.HOCVIEN.Count());
        Assert.Equal(400, db.DANGVIEN.Count());
        Assert.Equal(5, db.NHOMNGUOIDUNG.Count());
        Assert.InRange(db.QUYEN.Count(), 40, 50);
        // MaHV CHAR(10) được cắt khoảng trắng cuối khi đọc
        Assert.Equal("HV000001", db.HOCVIEN.OrderBy(h => h.MaHV).First().MaHV);
    }

    [Fact]
    public void GioiTinhNu_LuuDuoc_SauKhiSuaRangBuoc()
    {
        Assert.True((int)csdl.Scalar("SELECT COUNT(*) FROM HOCVIEN WHERE GioiTinh = N'Nữ'")! > 0);
    }

    [Fact]
    public void NghiQuyet11Tren12_LuuDuoc_TyLeTinhDung()
    {
        using var db = csdl.TaoDb();
        using var gd = db.Database.BeginTransaction();
        db.NQKETNAP.Add(new NQKETNAP { SoNQ = "T1-NQ1112", MaHV = "HV000010", NgayHop = new DateTime(2026, 10, 1), TongSoDV = 12, SoCoMat = 12, SoTanThanh = 11 });
        db.SaveChanges();
        var tyLe = db.NQKETNAP.Where(n => n.SoNQ == "T1-NQ1112").Select(n => n.TyLeTanThanh).Single();
        Assert.Equal(0.9167m, Math.Round(tyLe!.Value, 4));
        gd.Rollback();
    }

    [Fact]
    public void SuaBanGhiDaKhoa_BiTriggerChan_50001()
    {
        using var db = csdl.TaoDb();
        using var gd = db.Database.BeginTransaction();
        db.NQKETNAP.Add(new NQKETNAP { SoNQ = "T1-NQ900", MaHV = "HV000011", NgayHop = new DateTime(2026, 10, 1), TongSoDV = 12, SoCoMat = 12, SoTanThanh = 11, TrangThaiDuyet = 3 });
        db.SaveChanges();
        var ex = Assert.Throws<SqlException>(() =>
            db.Database.ExecuteSqlRaw("UPDATE NQKETNAP SET SoTanThanh = 12 WHERE SoNQ = 'T1-NQ900'"));
        Assert.Equal(50001, ex.Number);
        Assert.Contains("Bản ghi đã khóa", ex.Message);
    }

    [Fact]
    public void TaiKhoanUngDung_KhongDuocXoaNhatKy()
    {
        var ex = Assert.Throws<SqlException>(() => CsdlTestFixture.ChayLenh(csdl.ChuoiKetNoi,
            "EXECUTE AS USER = 'ungdung'; DELETE FROM NHATKYTHAOTAC; REVERT;"));
        Assert.Contains("DELETE permission was denied", ex.Message);
    }
}
