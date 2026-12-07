using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;
using QuanLyHoSoPhatTrienDang.Tests.HaTang;

namespace QuanLyHoSoPhatTrienDang.Tests.Buoc09;

[Collection("CSDL")]
public class ChinhThucTests(CsdlTestFixture csdl)
{
    [Fact]
    public async Task LuongDu13TrangThai_TuChuaVaoNguon_DenDangVienChinhThuc_VaChanDuBiChuaDu12Thang()
    {
        var thuMucTam = Path.Combine(Path.GetTempPath(), "QLHS_B9Keys_" + Guid.NewGuid().ToString("N"));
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
            var tienTrinh = new TrangThaiHoSoService(db);

            const string maHV = "HV000009";
            // Trạng thái 0: Chưa vào nguồn
            var tt0 = await tienTrinh.ComputeTrangThaiHoSoAsync(maHV);
            Assert.Equal("Chưa vào nguồn", tt0.TrangThaiHienTai);
            Assert.Equal(0, tt0.BuocHienTai);

            // Bước 1: Nguồn phát triển Đảng
            var nguon = new DeXuatNguonService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1), thamSo);
            await nguon.LapDanhSachAsync(new DSNGUON
            {
                SoDS = "T9-DSN01",
                NgayLap = new DateTime(2024, 10, 1),
                NamHoc = "2024-2025",
                DotXet = 1,
                DonVi = "Đại đội 1"
            }, [new CT_DSNGUON { SoDS = "T9-DSN01", MaHV = maHV }]);
            await nguon.XetThongQuaAsync("T9-DSN01", "Thông qua", new DateTime(2024, 10, 5), 1);

            // Bước 2: Bồi dưỡng
            var bd = new BoiDuongService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1));
            await bd.ThemAsync(new GIAYCNBD
            {
                SoGiayCN = "T9-CN01",
                MaHV = maHV,
                NgayCap = new DateTime(2024, 11, 1),
                TuNgay = new DateTime(2024, 10, 10),
                DenNgay = new DateTime(2024, 10, 20)
            });

            // Bước 3 & 4: Đơn, Lý lịch, NQ Đoàn, Giấy GT
            var hoSo = new HoSoVaoDangService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1), thamSo, maHoa, new CheDuLieuService(cuy1));
            await hoSo.ThemDonXinAsync(new DONXIN
            {
                SoDon = "T9-DON01", MaHV = maHV, NgayLamDon = new DateTime(2024, 11, 5),
                NgayTiepNhan = new DateTime(2024, 11, 6), CoBanSaoCCCD = true, CoBanSaoKhaiSinh = true, CoPhieuTTDauVao = true
            });
            await hoSo.LuuLyLichAsync(new LyLichNhapViewModel
            {
                SoLyLich = "T9-LL01", MaHV = maHV, NgayKhai = new DateTime(2024, 11, 8),
                DanToc = "Kinh", QueQuan = "Hải Phòng", NoiO = "Hà Nội",
                ThanNhan = [new CT_LYLICH { HoTenTN = "Nguyễn Văn B", QuanHe = "Bố" }]
            }, laSua: false);
            await hoSo.ThemNqDoanAsync(new NQGIOITHIEUDOAN
            {
                SoNQDoan = "T9-NQD01", MaHV = maHV, NgayHop = new DateTime(2024, 11, 10),
                NgayTiepNhan = new DateTime(2024, 11, 11), ToChucDoan = "Đoàn CS", TongSoUyVien = 9, SoCoMat = 9, SoTanThanh = 9
            });
            await hoSo.ThemGiayGtAsync(new GIAYGT
            {
                SoGiayGT = "T9-GGT01", MaHV = maHV, MaDV = "DV000001",
                NgayLap = new DateTime(2024, 11, 12), NgayCungHocTap = new DateTime(2023, 9, 1)
            });

            // Bước 5: Thẩm tra & tổng hợp ý kiến
            var thamTra = new ThamTraService(db, maKt, nhatKy, cbt, new PhamViService(cbt), maHoa);
            await thamTra.CapNhatKetLuanThamTraAsync(new KetLuanThamTraViewModel
            {
                SoLyLich = "T9-LL01", SoPhienBan = 1, KetLuanThamTra = "Rõ ràng", NgayThamTra = new DateTime(2024, 11, 20)
            });
            await thamTra.ThemTongHopAsync(new TONGHOPYKIEN
            {
                SoBanTH = "T9-TH01", MaHV = maHV, NgayTongHop = new DateTime(2024, 11, 22), SoThamGia = 20, SoTanThanh = 20
            });

            // Bước 6 & 7: Kết nạp -> Đảng viên dự bị (ngày 2025-02-01)
            var knCuy = new KetNapService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1), thamSo);
            var knCbt = new KetNapService(db, maKt, nhatKy, cbt, new PhamViService(cbt), thamSo);
            await knCuy.ThemNqKetNapAsync(new NQKETNAP
            {
                SoNQ = "T9-NQ01", MaHV = maHV, NgayHop = new DateTime(2024, 12, 1), TongSoDV = 12, SoCoMat = 12, SoTanThanh = 12
            });
            await knCbt.ThamDinhHoSoAsync("T9-NQ01", "Đạt", 1);
            await knCbt.ThemNqDangUyAsync(new NQDANGUYKN
            {
                SoNQDU = "T9-NQDU01", SoNQ = "T9-NQ01", NgayHop = new DateTime(2025, 1, 10), TongSoCapUy = 9, SoCoMat = 9, SoTanThanh = 9
            });
            await knCbt.GhiQuyetDinhKetNapAsync("T9-NQDU01", "T9-QDK01", new DateTime(2025, 1, 20), 1);
            await knCuy.GhiNhanLeKetNapAsync("T9-NQ01", new DateTime(2025, 2, 1), "DV000001", 2);

            var ttDuBi = await tienTrinh.ComputeTrangThaiHoSoAsync(maHV);
            Assert.Equal("Đảng viên dự bị", ttDuBi.TrangThaiHienTai);
            Assert.Equal(7, ttDuBi.BuocHienTai);

            // Bước 8 (3.1–3.6): Chưa đủ 12 tháng dự bị (mới 10 tháng) -> chặn bản tự kiểm điểm
            var ctCuy = new ChinhThucService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1), thamSo);
            var ctCbt = new ChinhThucService(db, maKt, nhatKy, cbt, new PhamViService(cbt), thamSo);
            await Assert.ThrowsAsync<LoiNghiepVu>(() => ctCuy.ThemBanTuKdAsync(new BANTUKD
            {
                SoBanKD = "T9-KD00", MaHV = maHV, NgayViet = new DateTime(2025, 12, 1)
            }));

            // Đủ 12 tháng (2026-02-02) -> hoàn tất 3.1..3.6
            await ctCuy.ThemBanTuKdAsync(new BANTUKD { SoBanKD = "T9-KD01", MaHV = maHV, NgayViet = new DateTime(2026, 2, 2) });
            await ctCuy.ThemBanNhanXetAsync(new BANNHANXET { SoBanNX = "T9-NX01", MaHV = maHV, MaDV = "DV000001", NgayLap = new DateTime(2026, 2, 5) });
            await ctCuy.ThemTongHopDbAsync(new TONGHOPYKIENDB { SoBanTHDB = "T9-THDB01", MaHV = maHV, NgayTongHop = new DateTime(2026, 2, 7), SoThamGia = 20, SoTanThanh = 20 });
            await ctCuy.ThemNqChinhThucAsync(new NQCHINHTHUC
            {
                SoNQCT = "T9-NQCT01", SoNQ = "T9-NQ01", NgayHop = new DateTime(2026, 2, 15), TongSoDV = 12, SoCoMat = 12, SoTanThanh = 12
            });
            await ctCbt.ThemNqDangUyCtAsync(new NQDANGUYCT
            {
                SoNQDUCT = "T9-NQDUCT01", SoNQCT = "T9-NQCT01", NgayHop = new DateTime(2026, 2, 25),
                TongSoCapUy = 9, SoCoMat = 9, SoTanThanh = 9, KetQuaThamDinh = "Đạt"
            });
            await ctCbt.GhiQuyetDinhCongNhanAsync("T9-NQDUCT01", "T9-QDCT01", new DateTime(2026, 3, 1), 1);

            var ttCuoi = await tienTrinh.ComputeTrangThaiHoSoAsync(maHV);
            Assert.Equal("Đảng viên chính thức", ttCuoi.TrangThaiHienTai);
            Assert.Equal(8, ttCuoi.BuocHienTai);
            Assert.All(ttCuoi.CacMoc, m => Assert.True(m.DaHoanThanh));

            var dv = await db.DANGVIEN.AsNoTracking().FirstAsync(d => d.MaHV == maHV);
            Assert.Equal(new DateTime(2026, 3, 1), dv.NgayChinhThuc);

            await gd.RollbackAsync();
        }
        finally
        {
            if (Directory.Exists(thuMucTam)) Directory.Delete(thuMucTam, true);
        }
    }
}
