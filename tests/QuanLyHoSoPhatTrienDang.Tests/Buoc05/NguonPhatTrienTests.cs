using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;
using QuanLyHoSoPhatTrienDang.Tests.HaTang;

namespace QuanLyHoSoPhatTrienDang.Tests.Buoc05;

public class BieuThucTieuChiUnitTests
{
    [Fact]
    public void BieuThucTieuChi_HopLeVaChanChenMa()
    {
        var kqDat = new KETQUAHTRL { DiemTB = 8.1m, DiemNLCH = 7.2m, XepLoaiRL = "Tốt" };
        var kqKhongDat = new KETQUAHTRL { DiemTB = 7.4m, DiemNLCH = 7.2m, XepLoaiRL = "Tốt" };

        const string expr = "DiemTB >= 7.5 AND DiemNLCH >= 7.0 AND XepLoaiRL = 'Tốt'";
        Assert.True(BieuThucTieuChi.DanhGia(expr, kqDat));
        Assert.False(BieuThucTieuChi.DanhGia(expr, kqKhongDat));

        Assert.Throws<LoiNghiepVu>(() => BieuThucTieuChi.KiemTraCuPhap("DiemTB >= 7; DROP TABLE HOCVIEN"));
        Assert.Throws<LoiNghiepVu>(() => BieuThucTieuChi.KiemTraCuPhap("System.IO.File.ReadAllText('x') = '1'"));
        Assert.Throws<LoiNghiepVu>(() => BieuThucTieuChi.KiemTraCuPhap("DiemTB >= 7 AND ("));
    }
}

[Collection("CSDL")]
public class NguonPhatTrienTests(CsdlTestFixture csdl)
{
    [Fact]
    public async Task KetQuaHocTap_MaHoaKyLuat_VaChanDiemNgoaiMien()
    {
        var thuMucTam = Path.Combine(Path.GetTempPath(), "QLHS_B5Keys_" + Guid.NewGuid().ToString("N"));
        try
        {
            var kho = new KhoKhoa(thuMucTam);
            kho.TaoKhoaNeuChuaCo();
            var maHoa = new MaHoa(kho);

            using var db = csdl.TaoDb();
            using var gd = await db.Database.BeginTransactionAsync();

            var cbq1 = new NguoiDungCoDinh("ND00000001", "CBQ", "Đại đội 1", null, "cbq01");
            var service = new KetQuaHocTapService(
                db, new PhamViService(cbq1), new XepLoaiService(new ThamSoService(db)), maHoa, new NhatKyService(db), cbq1);

            await Assert.ThrowsAsync<LoiNghiepVu>(() => service.LuuAsync(new KetQuaHtrlViewModel
            {
                MaHV = "HV000001",
                NamHoc = "2026-2027",
                HocKy = 2,
                DiemTB = 10.5m
            }));

            await service.LuuAsync(new KetQuaHtrlViewModel
            {
                MaHV = "HV000001",
                NamHoc = "2026-2027",
                HocKy = 2,
                DiemTB = 8.4m,
                DiemNLCH = 8.1m,
                XepLoaiRL = "Tốt",
                HinhThucKyLuat = "Khiển trách (nhạy cảm)",
                NgayHetKyLuat = new DateTime(2027, 6, 30)
            });

            var banGhiDb = await db.KETQUAHTRL.AsNoTracking()
                .FirstAsync(k => k.MaHV == "HV000001" && k.NamHoc == "2026-2027" && k.HocKy == 2);
            Assert.True(MaHoa.LaBanMa(banGhiDb.HinhThucKyLuat));
            Assert.NotEqual("Khiển trách (nhạy cảm)", banGhiDb.HinhThucKyLuat);

            var chiTiet = await service.LayChiTietAsync("HV000001", "2026-2027", 2);
            Assert.Equal("Khiển trách (nhạy cảm)", chiTiet.HinhThucKyLuat);
            Assert.Equal("Giỏi", chiTiet.XepLoaiHT);
            Assert.Equal("Tốt", chiTiet.XepLoaiNLCH);

            await gd.RollbackAsync();
        }
        finally
        {
            if (Directory.Exists(thuMucTam)) Directory.Delete(thuMucTam, true);
        }
    }

    [Fact]
    public async Task DeXuatNguon_LoaiKyLuat_DuyetKhoa13_VaChanBoiDuongKhiChuaTrongNguon()
    {
        using var db = csdl.TaoDb();
        using var gd = await db.Database.BeginTransactionAsync();

        var cbq1 = new NguoiDungCoDinh("ND00000001", "CBQ", "Đại đội 1", null, "cbq01");
        var cuy1 = new NguoiDungCoDinh("ND00000003", "CUY", "Đại đội 1", null, "chiuy01");
        var maKiemTra = new MaKiemTraService(db);
        var nhatKy = new NhatKyService(db);
        var thamSo = new ThamSoService(db);

        // HV000097 trong seed.sql có NgayHetKyLuat = '2027-06-30' > hôm nay (2026-12-07)
        // Đảm bảo điểm của HV000097 đạt TC2526-01 để kiểm chứng vẫn bị loại vì kỷ luật
        await db.Database.ExecuteSqlRawAsync(
            "UPDATE KETQUAHTRL SET DiemTB = 9.2, DiemNLCH = 9.0, XepLoaiRL = N'Tốt', NgayHetKyLuat = '2027-06-30' WHERE MaHV = 'HV000097' AND NamHoc = '2025-2026' AND HocKy = 2");

        var nguonCbq = new DeXuatNguonService(db, maKiemTra, nhatKy, cbq1, new PhamViService(cbq1), thamSo);
        var ungVien = await nguonCbq.DeXuatUngVienAsync("2025-2026", "Đại đội 1", "TC2526-01");
        Assert.NotEmpty(ungVien);
        Assert.DoesNotContain(ungVien, u => u.MaHV == "HV000097");

        var hvChon = ungVien.First().MaHV;
        var hvKhacKhongTrongNguon = ungVien.Last().MaHV;

        var boiDuong = new BoiDuongService(db, maKiemTra, nhatKy, cbq1, new PhamViService(cbq1));
        // Chưa lập/duyệt danh sách nguồn -> chặn cấp giấy bồi dưỡng
        await Assert.ThrowsAsync<LoiNghiepVu>(() => boiDuong.ThemAsync(new GIAYCNBD
        {
            SoGiayCN = "T5-CN01",
            MaHV = hvChon,
            NgayCap = new DateTime(2026, 12, 10),
            TuNgay = new DateTime(2026, 12, 1),
            DenNgay = new DateTime(2026, 12, 7)
        }));

        // Lập danh sách nguồn (1.2)
        await nguonCbq.LapDanhSachAsync(new DSNGUON
        {
            SoDS = "T5-DSN01",
            NgayLap = new DateTime(2026, 12, 1),
            NamHoc = "2025-2026",
            DotXet = 1,
            DonVi = "Đại đội 1"
        },
        [
            new CT_DSNGUON { SoDS = "T5-DSN01", MaHV = hvChon, DanhGia = "Tốt", DeXuat = "Bồi dưỡng" }
        ]);

        // Chi ủy thông qua 1.3 -> khóa danh sách
        var nguonCuy = new DeXuatNguonService(db, maKiemTra, nhatKy, cuy1, new PhamViService(cuy1), thamSo);
        await nguonCuy.XetThongQuaAsync("T5-DSN01", "Nhất trí thông qua", new DateTime(2026, 12, 5), 1);

        // Sửa sau khi đã thông qua (TrangThaiDuyet = 3) phải bị chặn
        await Assert.ThrowsAsync<BanGhiDaKhoa>(() => nguonCbq.CapNhatYKienChiTietAsync(
            "T5-DSN01", 2, [new CT_DSNGUON { SoDS = "T5-DSN01", MaHV = hvChon, DanhGia = "Sửa sau khóa" }]));

        // Cấp giấy bồi dưỡng với DenNgay < TuNgay phải bị chặn
        await Assert.ThrowsAsync<LoiNghiepVu>(() => boiDuong.ThemAsync(new GIAYCNBD
        {
            SoGiayCN = "T5-CN02",
            MaHV = hvChon,
            NgayCap = new DateTime(2026, 12, 10),
            TuNgay = new DateTime(2026, 12, 10),
            DenNgay = new DateTime(2026, 12, 5)
        }));

        // Học viên không nằm trong danh sách nguồn vẫn bị chặn
        Assert.NotEqual(hvChon, hvKhacKhongTrongNguon);
        await Assert.ThrowsAsync<LoiNghiepVu>(() => boiDuong.ThemAsync(new GIAYCNBD
        {
            SoGiayCN = "T5-CN03",
            MaHV = hvKhacKhongTrongNguon,
            NgayCap = new DateTime(2026, 12, 10),
            TuNgay = new DateTime(2026, 12, 1),
            DenNgay = new DateTime(2026, 12, 7)
        }));

        // Hợp lệ -> lưu thành công
        await boiDuong.ThemAsync(new GIAYCNBD
        {
            SoGiayCN = "T5-CN04",
            MaHV = hvChon,
            NgayCap = new DateTime(2026, 12, 10),
            TuNgay = new DateTime(2026, 12, 1),
            DenNgay = new DateTime(2026, 12, 7),
            XepLoai = "Giỏi",
            CoQuanCap = "Trung tâm BDCT"
        });
        Assert.True(await db.GIAYCNBD.AnyAsync(g => g.SoGiayCN == "T5-CN04"));

        await gd.RollbackAsync();
    }
}
