using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;
using QuanLyHoSoPhatTrienDang.Tests.HaTang;

namespace QuanLyHoSoPhatTrienDang.Tests.Buoc06;

[Collection("CSDL")]
public class HoSoVaoDangTests(CsdlTestFixture csdl)
{
    [Fact]
    public async Task DonXin_ChanKhiChuaCoGiayCnbd_LyLichMaHoaAesGcm_GiayGtKiemTra12Thang()
    {
        var thuMucTam = Path.Combine(Path.GetTempPath(), "QLHS_B6Keys_" + Guid.NewGuid().ToString("N"));
        try
        {
            var kho = new KhoKhoa(thuMucTam);
            kho.TaoKhoaNeuChuaCo();
            var maHoa = new MaHoa(kho);

            using var db = csdl.TaoDb();
            using var gd = await db.Database.BeginTransactionAsync();

            var cuy1 = new NguoiDungCoDinh("ND00000003", "CUY", "Đại đội 1", null, "chiuy01");
            var maKt = new MaKiemTraService(db);
            var nhatKy = new NhatKyService(db);
            var phamVi = new PhamViService(cuy1);
            var thamSo = new ThamSoService(db);
            var che = new CheDuLieuService(cuy1);

            var hoSo = new HoSoVaoDangService(db, maKt, nhatKy, cuy1, phamVi, thamSo, maHoa, che);

            // Chưa vào nguồn duyệt & chưa có GIAYCNBD -> chặn đơn xin
            await Assert.ThrowsAsync<LoiNghiepVu>(() => hoSo.ThemDonXinAsync(new DONXIN
            {
                SoDon = "T6-DON01",
                MaHV = "HV000005",
                NgayLamDon = new DateTime(2026, 9, 1),
                NgayTiepNhan = new DateTime(2026, 9, 2),
                CoBanSaoCCCD = true,
                CoBanSaoKhaiSinh = true,
                CoPhieuTTDauVao = true
            }));

            // Chuẩn bị nguồn duyệt + giấy CNBD cho HV000005
            var nguonSvc = new DeXuatNguonService(db, maKt, nhatKy, cuy1, phamVi, thamSo);
            await nguonSvc.LapDanhSachAsync(new DSNGUON
            {
                SoDS = "T6-DSN01",
                NgayLap = new DateTime(2026, 6, 1),
                NamHoc = "2025-2026",
                DotXet = 1,
                DonVi = "Đại đội 1"
            }, [new CT_DSNGUON { SoDS = "T6-DSN01", MaHV = "HV000005" }]);
            await nguonSvc.XetThongQuaAsync("T6-DSN01", "Thông qua", new DateTime(2026, 6, 5), 1);

            var bdSvc = new BoiDuongService(db, maKt, nhatKy, cuy1, phamVi);
            await bdSvc.ThemAsync(new GIAYCNBD
            {
                SoGiayCN = "T6-CN01",
                MaHV = "HV000005",
                NgayCap = new DateTime(2026, 7, 1),
                TuNgay = new DateTime(2026, 6, 10),
                DenNgay = new DateTime(2026, 6, 20)
            });

            // Tiếp nhận đơn hợp lệ
            await hoSo.ThemDonXinAsync(new DONXIN
            {
                SoDon = "T6-DON01",
                MaHV = "HV000005",
                NgayLamDon = new DateTime(2026, 9, 1),
                NgayTiepNhan = new DateTime(2026, 9, 2),
                CoBanSaoCCCD = true,
                CoBanSaoKhaiSinh = true,
                CoPhieuTTDauVao = true
            });

            // 1.6 Lý lịch + thân nhân mã hóa AES-GCM
            await hoSo.LuuLyLichAsync(new LyLichNhapViewModel
            {
                SoLyLich = "T6-LL01",
                MaHV = "HV000005",
                NgayKhai = new DateTime(2026, 9, 5),
                DanToc = "Kinh",
                TonGiao = "Phật giáo",
                QueQuan = "Nam Định",
                NoiO = "Số 18 Hoàng Quốc Việt",
                TrinhDoHocVan = "Đại học",
                LichSuBanThan = "Học tập tại HV KTQS",
                ThanNhan =
                [
                    new CT_LYLICH
                    {
                        HoTenTN = "Nguyễn Văn Bố",
                        QuanHe = "Bố",
                        NamSinh = 1975,
                        NoiO = "Nam Định (nhạy cảm)",
                        TonGiaoTN = "Không",
                        LichSuChinhTri = "Công dân chấp hành tốt"
                    }
                ]
            }, laSua: false);

            var llRaw = await db.LYLICH.AsNoTracking().FirstAsync(l => l.SoLyLich == "T6-LL01");
            Assert.True(MaHoa.LaBanMa(llRaw.TonGiao));
            Assert.True(MaHoa.LaBanMa(llRaw.NoiO));
            Assert.True(MaHoa.LaBanMa(llRaw.LichSuBanThan));

            var ctRaw = await db.CT_LYLICH.AsNoTracking().FirstAsync(c => c.SoLyLich == "T6-LL01");
            Assert.True(MaHoa.LaBanMa(ctRaw.NoiO));
            Assert.True(MaHoa.LaBanMa(ctRaw.TonGiaoTN));
            Assert.True(MaHoa.LaBanMa(ctRaw.LichSuChinhTri));

            var giaiMa = await hoSo.LayLyLichGiaiMaAsync("T6-LL01", ghiNhatKyXem: false);
            Assert.Equal("Số 18 Hoàng Quốc Việt", giaiMa.NoiO);
            Assert.Equal("Nam Định (nhạy cảm)", giaiMa.ThanNhan[0].NoiO);

            // 1.8 Giấy giới thiệu: DV000019 là đảng viên dự bị trong seed.sql -> bị chặn
            await Assert.ThrowsAsync<LoiNghiepVu>(() => hoSo.ThemGiayGtAsync(new GIAYGT
            {
                SoGiayGT = "T6-GGT01",
                MaHV = "HV000005",
                MaDV = "DV000019",
                NgayLap = new DateTime(2026, 10, 1),
                NgayCungHocTap = new DateTime(2024, 1, 1)
            }));

            // DV000001 là đảng viên chính thức, nhưng mới cùng học tập 6 tháng (< 12 tháng) -> bị chặn
            await Assert.ThrowsAsync<LoiNghiepVu>(() => hoSo.ThemGiayGtAsync(new GIAYGT
            {
                SoGiayGT = "T6-GGT02",
                MaHV = "HV000005",
                MaDV = "DV000001",
                NgayLap = new DateTime(2026, 10, 1),
                NgayCungHocTap = new DateTime(2026, 4, 1)
            }));

            // Đủ 12 tháng + ĐV chính thức -> thành công
            await hoSo.ThemGiayGtAsync(new GIAYGT
            {
                SoGiayGT = "T6-GGT03",
                MaHV = "HV000005",
                MaDV = "DV000001",
                NgayLap = new DateTime(2026, 10, 1),
                NgayCungHocTap = new DateTime(2025, 9, 1)
            });
            Assert.True(await db.GIAYGT.AnyAsync(g => g.SoGiayGT == "T6-GGT03"));

            await gd.RollbackAsync();
        }
        finally
        {
            if (Directory.Exists(thuMucTam)) Directory.Delete(thuMucTam, true);
        }
    }
}
