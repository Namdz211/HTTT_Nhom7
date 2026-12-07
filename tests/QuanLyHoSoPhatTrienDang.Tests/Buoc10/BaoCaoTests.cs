using System.Text;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;
using QuanLyHoSoPhatTrienDang.Tests.HaTang;

namespace QuanLyHoSoPhatTrienDang.Tests.Buoc10;

[Collection("CSDL")]
public class BaoCaoTests(CsdlTestFixture csdl)
{
    [Fact]
    public async Task XuatCsvGiaDanh_DungBiDanhHmac_KhongChuaMaHvHoacHoTen()
    {
        var thuMucTam = Path.Combine(Path.GetTempPath(), "QLHS_B10Keys_" + Guid.NewGuid().ToString("N"));
        try
        {
            var kho = new KhoKhoa(thuMucTam);
            kho.TaoKhoaNeuChuaCo();

            using var db = csdl.TaoDb();
            using var gd = await db.Database.BeginTransactionAsync();

            var cbt = new NguoiDungCoDinh("ND00000005", "CBT", null, null, "cbt01");
            var maKt = new MaKiemTraService(db);
            var nhatKy = new NhatKyService(db);
            var thamSo = new ThamSoService(db);
            var phamVi = new PhamViService(cbt);

            var nguon = new DeXuatNguonService(db, maKt, nhatKy, cbt, phamVi, thamSo);
            await nguon.LapDanhSachAsync(new DSNGUON
            {
                SoDS = "T10-DSN01",
                NgayLap = new DateTime(2025, 11, 1),
                NamHoc = "2025-2026",
                DotXet = 1,
                DonVi = "Đại đội 1"
            }, [new CT_DSNGUON { SoDS = "T10-DSN01", MaHV = "HV000001" }]);
            await nguon.XetThongQuaAsync("T10-DSN01", "OK", new DateTime(2025, 11, 5), 1);

            var giaDanh = new GiaDanhService(kho);
            var baoCao = new BaoCaoService(db, phamVi, giaDanh, new TrangThaiHoSoService(db));

            var tongHop = await baoCao.TongHopTheoDonViAsync("2025-2026");
            Assert.Contains(tongHop, d => d.DonVi == "Đại đội 1" && d.SoTrongNguon >= 1);

            var csvBytes = await baoCao.XuatCsvGiaDanhAsync("2025-2026");
            var csvText = Encoding.UTF8.GetString(csvBytes);

            Assert.Contains(giaDanh.TaoBiDanh("HV000001"), csvText);
            Assert.DoesNotContain("HV000001", csvText);
            var hoTenHv1 = db.HOCVIEN.Where(h => h.MaHV == "HV000001").Select(h => h.HoTen).Single();
            Assert.DoesNotContain(hoTenHv1, csvText);

            await gd.RollbackAsync();
        }
        finally
        {
            if (Directory.Exists(thuMucTam)) Directory.Delete(thuMucTam, true);
        }
    }
}
