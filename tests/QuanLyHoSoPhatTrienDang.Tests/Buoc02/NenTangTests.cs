using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;
using QuanLyHoSoPhatTrienDang.Tests.HaTang;

namespace QuanLyHoSoPhatTrienDang.Tests.Buoc02;

public class NenTangUnitTests
{
    [Fact]
    public void MatKhau_BamVaKiemTra_DungSai_DoDai97()
    {
        var hash1 = MatKhau.Bam("Nhom8@2026");
        var hash2 = MatKhau.Bam("Nhom8@2026");

        Assert.Equal(97, hash1.Length);
        Assert.Equal(97, hash2.Length);
        Assert.NotEqual(hash1, hash2); // Salt ngẫu nhiên khác nhau
        Assert.Matches("^[0-9a-f]{32}\\$[0-9a-f]{64}$", hash1);

        Assert.True(MatKhau.KiemTra("Nhom8@2026", hash1));
        Assert.False(MatKhau.KiemTra("SaiMatKhau", hash1));
        Assert.False(MatKhau.KiemTra("Nhom8@2026", null));
    }

    [Fact]
    public void MaHoaAesGcm_DungVaSaiAad_HoanDoiBiTuChoi()
    {
        var thuMucTam = Path.Combine(Path.GetTempPath(), "QLHS_TestKeys_" + Guid.NewGuid().ToString("N"));
        try
        {
            var kho = new KhoKhoa(thuMucTam);
            kho.TaoKhoaNeuChuaCo();
            var maHoa = new MaHoa(kho);

            var banRo = "Số 123 Hoàng Quốc Việt, Cầu Giấy, Hà Nội";
            var aadDung = MaHoa.Aad("LYLICH", "LL0101", "NoiO");
            var aadHoSoKhac = MaHoa.Aad("LYLICH", "LL0102", "NoiO");

            var banMa = maHoa.MaHoaChuoi(banRo, aadDung)!;
            Assert.True(MaHoa.LaBanMa(banMa));
            Assert.Equal(banRo, maHoa.GiaiMaChuoi(banMa, aadDung));

            // Hoán đổi bản mã sang hồ sơ khác (sai AAD) phải ném CryptographicException (AuthenticationTagMismatchException)
            Assert.ThrowsAny<CryptographicException>(() => maHoa.GiaiMaChuoi(banMa, aadHoSoKhac));

            // Sửa 1 ký tự trong phần bản mã phải bị từ chối
            var phan = banMa.Split('.');
            var kyTuDau = phan[2][0] == 'A' ? 'B' : 'A';
            var banMaBiSua = $"{phan[0]}.{phan[1]}.{kyTuDau}{phan[2][1..]}";
            Assert.ThrowsAny<CryptographicException>(() => maHoa.GiaiMaChuoi(banMaBiSua, aadDung));
        }
        finally
        {
            if (Directory.Exists(thuMucTam)) Directory.Delete(thuMucTam, true);
        }
    }

    [Fact]
    public void NgayLamViec_BoCuoiTuanVaNgayLe()
    {
        var ngayLe = new[]
        {
            new DateTime(2026, 4, 30),
            new DateTime(2026, 5, 1)
        };
        var nlv = new NgayLamViec(ngayLe);

        // 2026-04-29 (T4) -> 2026-05-04 (T2): 30/4 lễ, 1/5 lễ, 2/5 T7, 3/5 CN -> chỉ có 4/5 là 1 ngày làm việc
        Assert.Equal(1, nlv.Dem(new DateTime(2026, 4, 29), new DateTime(2026, 5, 4)));
        Assert.Equal(new DateTime(2026, 5, 4), nlv.Cong(new DateTime(2026, 4, 29), 1));
    }

    [Fact]
    public void MaKiemTra_TinhOnDinhVaPhatHienThayDoi()
    {
        var nq = new NQKETNAP
        {
            SoNQ = "NQ001",
            MaHV = "HV000001",
            MaDVGiupDo = "DV000001",
            NgayHop = new DateTime(2026, 10, 15),
            TongSoDV = 12,
            SoCoMat = 12,
            SoTanThanh = 11,
            NoiDung = "Đề nghị kết nạp",
            TrangThaiDuyet = TrangThaiDuyet.DaNhap
        };

        var ma1 = MaKiemTraService.Tinh("NQKETNAP", nq);
        var ma2 = MaKiemTraService.Tinh("NQKETNAP", nq);
        Assert.Equal(64, ma1.Length);
        Assert.Equal(ma1, ma2);

        nq.SoTanThanh = 10;
        var ma3 = MaKiemTraService.Tinh("NQKETNAP", nq);
        Assert.NotEqual(ma1, ma3);
    }
}

[Collection("CSDL")]
public class NhatKyChuoiBamTests(CsdlTestFixture csdl)
{
    [Fact]
    public async Task NhatKy_ChuoiBam_PhatHienSuaDong()
    {
        using var db = csdl.TaoDb();
        using var gd = await db.Database.BeginTransactionAsync();

        var nhatKy = new NhatKyService(db);
        await nhatKy.GhiAsync("ND00000001", "HOCVIEN", "HV000001", 'I', null, "{\"HoTen\":\"Test 1\"}");
        await nhatKy.GhiAsync("ND00000001", "HOCVIEN", "HV000002", 'U', "{\"HoTen\":\"Cu\"}", "{\"HoTen\":\"Moi\"}");
        await nhatKy.GhiAsync("ND00000001", "HOCVIEN", "HV000003", 'V', null, "{\"HoTen\":\"Xem\"}");

        var toanVen = await nhatKy.KiemTraChuoiAsync();
        Assert.True(toanVen.ToanVen);
        Assert.True(toanVen.SoDongDaKiemTra >= 3);

        var dongGiua = await db.NHATKYTHAOTAC
            .OrderByDescending(n => n.MaNK)
            .Skip(1)
            .FirstAsync();

        // Tắt tạm trigger chỉ-ghi trong transaction để mô phỏng kẻ xấu sửa trực tiếp DB
        await db.Database.ExecuteSqlRawAsync("DISABLE TRIGGER TRG_CHIGHI_NHATKYTHAOTAC ON NHATKYTHAOTAC;");
        await db.Database.ExecuteSqlRawAsync(
            "UPDATE NHATKYTHAOTAC SET GiaTriMoi = {0} WHERE MaNK = {1}",
            "{\"HoTen\":\"BiSuaTraiPhep\"}",
            dongGiua.MaNK);
        await db.Database.ExecuteSqlRawAsync("ENABLE TRIGGER TRG_CHIGHI_NHATKYTHAOTAC ON NHATKYTHAOTAC;");

        var ketQuaSauSua = await nhatKy.KiemTraChuoiAsync();
        Assert.False(ketQuaSauSua.ToanVen);
        Assert.Equal(dongGiua.MaNK, ketQuaSauSua.MaNKSaiDauTien);

        await gd.RollbackAsync();
    }
}
