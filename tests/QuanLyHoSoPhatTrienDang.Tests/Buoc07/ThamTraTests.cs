using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;
using QuanLyHoSoPhatTrienDang.Tests.HaTang;

namespace QuanLyHoSoPhatTrienDang.Tests.Buoc07;

[Collection("CSDL")]
public class ThamTraTests(CsdlTestFixture csdl)
{
    [Fact]
    public async Task PhieuXacMinh_MaHoaNoiDung_VaCheKetLuanTheoNhomRStar()
    {
        var thuMucTam = Path.Combine(Path.GetTempPath(), "QLHS_B7Keys_" + Guid.NewGuid().ToString("N"));
        try
        {
            var kho = new KhoKhoa(thuMucTam);
            kho.TaoKhoaNeuChuaCo();
            var maHoa = new MaHoa(kho);

            using var db = csdl.TaoDb();
            using var gd = await db.Database.BeginTransactionAsync();

            var cbt = new NguoiDungCoDinh("ND00000005", "CBT", null, null, "cbt01");
            var maKt = new MaKiemTraService(db);
            var nhatKy = new NhatKyService(db);
            var thamSo = new ThamSoService(db);

            var hoSoCbt = new HoSoVaoDangService(db, maKt, nhatKy, cbt, new PhamViService(cbt), thamSo, maHoa, new CheDuLieuService(cbt));
            await hoSoCbt.LuuLyLichAsync(new LyLichNhapViewModel
            {
                SoLyLich = "T7-LL01",
                MaHV = "HV000006",
                NgayKhai = new DateTime(2026, 9, 10),
                DanToc = "Kinh",
                QueQuan = "Hà Nội",
                NoiO = "Cầu Giấy",
                ThanNhan = [new CT_LYLICH { HoTenTN = "Phạm Văn Cha", QuanHe = "Bố" }]
            }, laSua: false);

            var thamTra = new ThamTraService(db, maKt, nhatKy, cbt, new PhamViService(cbt), maHoa);
            await thamTra.ThemPhieuXacMinhAsync(new PhieuXacMinhNhapViewModel
            {
                SoPhieuXM = "T7-PXM01",
                SoLyLich = "T7-LL01",
                NgayXacMinh = new DateTime(2026, 9, 15),
                NguoiXacMinh = "Thiếu tá Trần Văn X",
                ChiTiet =
                [
                    new CT_PHIEUXACMINH { HoTenTN = "Phạm Văn Cha", QuanHe = "Bố", NoiDungXM = "Nội dung xác minh nhạy cảm tại địa phương", KetQuaXM = "Rõ ràng" }
                ]
            });

            var ctXmRaw = await db.CT_PHIEUXACMINH.AsNoTracking().FirstAsync(c => c.SoPhieuXM == "T7-PXM01");
            Assert.True(MaHoa.LaBanMa(ctXmRaw.NoiDungXM));

            var giaiMaPhieu = await thamTra.LayPhieuXacMinhGiaiMaAsync("T7-PXM01");
            Assert.Equal("Nội dung xác minh nhạy cảm tại địa phương", giaiMaPhieu.ChiTiet[0].NoiDungXM);

            // 2.2 Kết luận thẩm tra
            await thamTra.CapNhatKetLuanThamTraAsync(new KetLuanThamTraViewModel
            {
                SoLyLich = "T7-LL01",
                SoPhienBan = 1,
                KetLuanThamTra = "Lý lịch rõ ràng, đủ tiêu chuẩn chính trị",
                NgayThamTra = new DateTime(2026, 9, 20)
            });

            // Kiểm tra che R*
            var ketLuanGoc = "Lý lịch rõ ràng, đủ tiêu chuẩn chính trị";
            var cheCbt = new CheDuLieuService(cbt);
            var cheCuy1 = new CheDuLieuService(new NguoiDungCoDinh("ND00000003", "CUY", "Đại đội 1", null, "chiuy01"));
            var cheCuy2 = new CheDuLieuService(new NguoiDungCoDinh("ND00000004", "CUY", "Đại đội 2", null, "chiuy02"));
            var cheHvi = new CheDuLieuService(new NguoiDungCoDinh("ND00000006", "HVI", "Đại đội 1", "HV000006", "hocvien01"));

            Assert.Equal(ketLuanGoc, cheCbt.ApDungCheKetLuan(ketLuanGoc, "Đại đội 1"));
            Assert.Equal(ketLuanGoc, cheCuy1.ApDungCheKetLuan(ketLuanGoc, "Đại đội 1"));
            Assert.Equal(CheDuLieuService.ChuoiDaChe, cheCuy2.ApDungCheKetLuan(ketLuanGoc, "Đại đội 1"));
            Assert.Equal(CheDuLieuService.ChuoiDaChe, cheHvi.ApDungCheKetLuan(ketLuanGoc, "Đại đội 1"));

            await gd.RollbackAsync();
        }
        finally
        {
            if (Directory.Exists(thuMucTam)) Directory.Delete(thuMucTam, true);
        }
    }
}
