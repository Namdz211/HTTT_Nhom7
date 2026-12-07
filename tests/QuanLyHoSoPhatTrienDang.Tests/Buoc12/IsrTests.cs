using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;
using QuanLyHoSoPhatTrienDang.Tests.HaTang;

namespace QuanLyHoSoPhatTrienDang.Tests.Buoc12;

[Collection("CSDL")]
public class IsrTests(CsdlTestFixture csdl)
{
    [Fact]
    public async Task QuetSuKien_XemHon50LyLichTrong10Phut_SinhSuKien80DiemVaCanhBaoMuc3()
    {
        using var db = csdl.TaoDb();
        using var gd = await db.Database.BeginTransactionAsync();

        var moc = new DateTime(2026, 12, 5, 10, 0, 0);
        for (int i = 1; i <= 55; i++)
        {
            db.NHATKYTHAOTAC.Add(new NHATKYTHAOTAC
            {
                ThoiGian = moc.AddMinutes(-5).AddSeconds(i),
                MaND = "ND00000001",
                BangDuLieu = "LYLICH",
                KhoaBanGhi = $"LL{i:000}",
                HanhDong = "V",
                HashTruoc = new string('a', 64),
                HashDong = new string('b', 64)
            });
        }
        await db.SaveChangesAsync();

        var giamSat = new GiamSatService(db, new ThamSoService(db));
        var suKien = await giamSat.QuetSuKienGiamSatAsync(moc);

        Assert.Contains(suKien, s => s.MaND != null && s.MaND.Trim() == "ND00000001" && s.DiemRuiRo == 80 && s.NguonSK == "QuyTac");
        var cb = await db.CANHBAO.AsNoTracking()
            .FirstOrDefaultAsync(c => c.LoaiCB == "BAT_THUONG" && c.MucDo == 3 && c.NoiDung != null && c.NoiDung.Contains("ND00000001"));
        Assert.NotNull(cb);

        await gd.RollbackAsync();
    }

    [Fact]
    public async Task PhanTichVaThuThapBoSung_TuCanhBaoThieuHs_ChongTuXacNhan()
    {
        using var db = csdl.TaoDb();
        using var gd = await db.Database.BeginTransactionAsync();

        var cb = new CANHBAO
        {
            MaHV = "HV000005",
            LoaiCB = "THIEU_HS",
            MucDo = 2,
            NoiDung = "Thiếu bản sao giấy khai sinh công chứng.",
            NgayPhatSinh = DateTime.Now,
            TrangThai = 0
        };
        db.CANHBAO.Add(cb);
        await db.SaveChangesAsync();

        var cbt = new NguoiDungCoDinh("ND00000005", "CBT", null, null, "cbt01");
        var cuy1 = new NguoiDungCoDinh("ND00000003", "CUY", "Đại đội 1", null, "chiuy01");
        var nhatKy = new NhatKyService(db);

        var isrCbt = new PhanTichIsrService(db, new PhamViService(cbt), nhatKy, cbt);
        var kqPhanTich = await isrCbt.PhanTichNguonAsync("2025-2026");
        Assert.NotEmpty(kqPhanTich.TheoDonVi);

        var yc = await isrCbt.TaoYeuCauThuThapAsync(cb.MaCB, "HV000005", "Bổ sung bản sao giấy khai sinh công chứng", new DateTime(2026, 12, 20));
        Assert.Equal("CanhBao", yc.NguonYeuCau);
        Assert.Equal(cb.MaCB, yc.MaCB);

        // Chống tự xác nhận kết quả thu thập
        await Assert.ThrowsAsync<LoiNghiepVu>(() => isrCbt.GhiKetQuaThuThapAsync(yc.MaYC, "Tự xác nhận"));

        // Cán bộ khác xác nhận kết quả
        var isrCuy = new PhanTichIsrService(db, new PhamViService(cuy1), nhatKy, cuy1);
        await isrCuy.GhiKetQuaThuThapAsync(yc.MaYC, "Học viên đã nộp bản sao công chứng ngày 08/12/2026");

        var ycSau = await db.YEUCAUDIEUCHINH.AsNoTracking().FirstAsync(y => y.MaYC == yc.MaYC);
        Assert.Equal((byte)1, ycSau.TrangThai);

        await gd.RollbackAsync();
    }
}
