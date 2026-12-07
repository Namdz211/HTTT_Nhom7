using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;
using QuanLyHoSoPhatTrienDang.Tests.HaTang;

namespace QuanLyHoSoPhatTrienDang.Tests.Buoc08;

[Collection("CSDL")]
public class KetNapTests(CsdlTestFixture csdl)
{
    [Fact]
    public async Task BieuQuyet2Phan3_QuaHan60Ngay_KhoaTrigger93_VaTaoDangVienDuBi()
    {
        var thuMucTam = Path.Combine(Path.GetTempPath(), "QLHS_B8Keys_" + Guid.NewGuid().ToString("N"));
        try
        {
            var kho = new KhoKhoa(thuMucTam);
            kho.TaoKhoaNeuChuaCo();
            var maHoa = new MaHoa(kho);

            using var db = csdl.TaoDb();
            using var gd = await db.Database.BeginTransactionAsync();

            var cuy1 = new NguoiDungCoDinh("ND00000003", "CUY", "Đại đội 1", null, "chiuy01");
            var cbt = new NguoiDungCoDinh("ND00000005", "CBT", null, null, "cbt01");
            var maKt = new MaKiemTraService(db);
            var nhatKy = new NhatKyService(db);
            var thamSo = new ThamSoService(db);

            // Chuẩn bị đủ hồ sơ cho HV000007
            var nguon = new DeXuatNguonService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1), thamSo);
            await nguon.LapDanhSachAsync(new DSNGUON
            {
                SoDS = "T8-DSN01",
                NgayLap = new DateTime(2026, 2, 1),
                NamHoc = "2025-2026",
                DotXet = 1,
                DonVi = "Đại đội 1"
            }, [new CT_DSNGUON { SoDS = "T8-DSN01", MaHV = "HV000007" }]);
            await nguon.XetThongQuaAsync("T8-DSN01", "Thông qua", new DateTime(2026, 2, 5), 1);

            var bd = new BoiDuongService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1));
            await bd.ThemAsync(new GIAYCNBD
            {
                SoGiayCN = "T8-CN01",
                MaHV = "HV000007",
                NgayCap = new DateTime(2026, 3, 1),
                TuNgay = new DateTime(2026, 2, 10),
                DenNgay = new DateTime(2026, 2, 20)
            });

            var hoSo = new HoSoVaoDangService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1), thamSo, maHoa, new CheDuLieuService(cuy1));
            await hoSo.ThemDonXinAsync(new DONXIN
            {
                SoDon = "T8-DON01",
                MaHV = "HV000007",
                NgayLamDon = new DateTime(2026, 3, 5),
                NgayTiepNhan = new DateTime(2026, 3, 6),
                CoBanSaoCCCD = true,
                CoBanSaoKhaiSinh = true,
                CoPhieuTTDauVao = true
            });
            await hoSo.LuuLyLichAsync(new LyLichNhapViewModel
            {
                SoLyLich = "T8-LL01",
                MaHV = "HV000007",
                NgayKhai = new DateTime(2026, 3, 7),
                DanToc = "Kinh",
                QueQuan = "Thái Bình",
                NoiO = "Hà Nội",
                ThanNhan = [new CT_LYLICH { HoTenTN = "Lê Văn Bố", QuanHe = "Bố" }]
            }, laSua: false);
            await hoSo.ThemNqDoanAsync(new NQGIOITHIEUDOAN
            {
                SoNQDoan = "T8-NQD01",
                MaHV = "HV000007",
                NgayHop = new DateTime(2026, 3, 10),
                NgayTiepNhan = new DateTime(2026, 3, 11),
                ToChucDoan = "Đoàn cơ sở",
                TongSoUyVien = 9,
                SoCoMat = 9,
                SoTanThanh = 9
            });
            await hoSo.ThemGiayGtAsync(new GIAYGT
            {
                SoGiayGT = "T8-GGT01",
                MaHV = "HV000007",
                MaDV = "DV000001",
                NgayLap = new DateTime(2026, 3, 12),
                NgayCungHocTap = new DateTime(2025, 1, 1)
            });

            var thamTra = new ThamTraService(db, maKt, nhatKy, cbt, new PhamViService(cbt), maHoa);
            await thamTra.ThemTongHopAsync(new TONGHOPYKIEN
            {
                SoBanTH = "T8-TH01",
                MaHV = "HV000007",
                NgayTongHop = new DateTime(2026, 3, 15),
                SoThamGia = 20,
                SoTanThanh = 20
            });

            var knCuy = new KetNapService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1), thamSo);
            var knCbt = new KetNapService(db, maKt, nhatKy, cbt, new PhamViService(cbt), thamSo);

            // 7/12 (< 2/3) bị chặn
            await Assert.ThrowsAsync<LoiNghiepVu>(() => knCuy.ThemNqKetNapAsync(new NQKETNAP
            {
                SoNQ = "T8-NQ01",
                MaHV = "HV000007",
                NgayHop = new DateTime(2026, 4, 1),
                TongSoDV = 12,
                SoCoMat = 12,
                SoTanThanh = 7
            }));

            // 11/12 (>= 2/3) lưu thành công
            await knCuy.ThemNqKetNapAsync(new NQKETNAP
            {
                SoNQ = "T8-NQ01",
                MaHV = "HV000007",
                NgayHop = new DateTime(2026, 4, 1),
                TongSoDV = 12,
                SoCoMat = 12,
                SoTanThanh = 11
            });

            // 2.5 Thẩm định Đạt
            await knCbt.ThamDinhHoSoAsync("T8-NQ01", "Đạt", 1);

            // 2.6 NQ Đảng ủy (9/9)
            await knCbt.ThemNqDangUyAsync(new NQDANGUYKN
            {
                SoNQDU = "T8-NQDU01",
                SoNQ = "T8-NQ01",
                NgayHop = new DateTime(2026, 5, 10),
                TongSoCapUy = 9,
                SoCoMat = 9,
                SoTanThanh = 9
            });

            // 2.7 Quyết định kết nạp sau > 60 ngày làm việc (01/4 -> 15/7 > 60 ngày làm việc) -> sinh CANHBAO mức 3
            var canhBao = await knCbt.GhiQuyetDinhKetNapAsync("T8-NQDU01", "T8-QDK-01", new DateTime(2026, 7, 15), 1);
            Assert.NotNull(canhBao);
            Assert.True(await db.CANHBAO.AnyAsync(c => c.MaHV == "HV000007" && c.LoaiCB == "TRE_HAN" && c.MucDo == 3));

            // 2.8 Lễ kết nạp -> khóa NQKETNAP (TrangThaiDuyet = 3) và tạo DANGVIEN dự bị
            var dvDuBi = await knCuy.GhiNhanLeKetNapAsync("T8-NQ01", new DateTime(2026, 7, 20), "DV000001", 2);
            Assert.Equal("HV000007", dvDuBi.MaHV);
            Assert.Null(dvDuBi.NgayChinhThuc);
            Assert.Equal(new DateTime(2026, 7, 20), dvDuBi.NgayVaoDang);

            // Kịch bản 9.3: UPDATE trực tiếp NQKETNAP đã khóa bị trigger 50001 chặn
            var ex = await Assert.ThrowsAsync<SqlException>(() =>
                db.Database.ExecuteSqlRawAsync("UPDATE NQKETNAP SET SoTanThanh = 12 WHERE SoNQ = 'T8-NQ01'"));
            Assert.Equal(50001, ex.Number);
            Assert.Contains("Bản ghi đã khóa", ex.Message);

            await gd.RollbackAsync();
        }
        finally
        {
            if (Directory.Exists(thuMucTam)) Directory.Delete(thuMucTam, true);
        }
    }
}
