using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Services;
using QuanLyHoSoPhatTrienDang.Tests.HaTang;

namespace QuanLyHoSoPhatTrienDang.Tests.Buoc11;

[Collection("CSDL")]
public class RaQuyetDinhTests(CsdlTestFixture csdl)
{
    [Fact]
    public async Task TaiHienMuc73_HaiBangThuNghiem_VaChongSinhCanhBaoTrung()
    {
        using var db = csdl.TaoDb();
        using var gd = await db.Database.BeginTransactionAsync();

        // Nạp seed_ra_quyet_dinh.sql trong transaction
        var sqlPath = Path.Combine(CsdlTestFixture.ThuMucDb(), "seed_ra_quyet_dinh.sql");
        var sqlText = File.ReadAllText(sqlPath);
        foreach (var lo in Regex.Split(sqlText, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
                     .Where(l => !string.IsNullOrWhiteSpace(l)))
        {
            await db.Database.ExecuteSqlRawAsync(lo);
        }

        var cbt = new NguoiDungCoDinh("ND00000005", "CBT", null, null, "cbt01");
        var phamVi = new PhamViService(cbt);
        var thamSo = new ThamSoService(db);
        var nhatKy = new NhatKyService(db);
        var khSvc = new KeHoachService(db, phamVi, thamSo, nhatKy, cbt);
        var cbSvc = new CanhBaoService(db, phamVi, thamSo, khSvc, nhatKy, cbt);

        var ngayTinh = new DateTime(2026, 12, 4);

        // 1. Kiểm tra Bảng 1 mục 7.3 (12 học viên KH2026-D1)
        var bang1 = await khSvc.TheoDoiLechKeHoachAsync("KH2026-D1", ngayTinhOverride: ngayTinh);
        Assert.Equal(12, bang1.Count);

        var kyVongBang1 = new Dictionary<string, (int DoLech, byte Muc, string TrangThai)>
        {
            ["HV000001"] = (-2, 0, "Đã xét"),
            ["HV000002"] = (4, 1, "Đã xét"),
            ["HV000003"] = (4, 1, "Đã xét"),
            ["HV000004"] = (34, 3, "Chưa xét"),
            ["HV000005"] = (-5, 0, "Đã xét"),
            ["HV000006"] = (4, 1, "Chưa xét"),
            ["HV000007"] = (0, 0, "Chưa xét"),
            ["HV000008"] = (0, 0, "Chưa xét"),
            ["HV000009"] = (0, 0, "Chưa xét"),
            ["HV000010"] = (0, 0, "Chưa xét"),
            ["HV000011"] = (0, 0, "Chưa xét"),
            ["HV000012"] = (0, 0, "Chưa xét"),
        };

        foreach (var d in bang1)
        {
            var kv = kyVongBang1[d.MaHV];
            Assert.Equal(kv.DoLech, d.DoLechNgay);
            Assert.Equal(kv.Muc, d.MucCanhBao);
            Assert.Equal(kv.TrangThai, d.TrangThai);
        }

        // 2. Kiểm tra Bảng 2 mục 7.3 (HV000106..HV000110, không trừ ngày lễ đúng như ghi chú báo cáo)
        string[] maBang2 = ["HV000106", "HV000107", "HV000108", "HV000109", "HV000110"];
        var bang2 = await cbSvc.KiemTraThoiHanQuyDinhAsync(ngayTinhOverride: ngayTinh, truNgayLe: false, locMaHVs: maBang2);
        var byMa = bang2.ToDictionary(x => x.MaHV);

        Assert.Equal((76, (byte)3), (byMa["HV000106"].DaQuaNgayLamViec, byMa["HV000106"].MucCanhBao));
        Assert.Equal((45, (byte)0), (byMa["HV000107"].DaQuaNgayLamViec, byMa["HV000107"].MucCanhBao));
        Assert.Equal((51, (byte)0), (byMa["HV000108"].DaQuaNgayLamViec, byMa["HV000108"].MucCanhBao));
        Assert.StartsWith("Xong", byMa["HV000108"].TrangThai);
        Assert.Equal((24, (byte)2), (byMa["HV000109"].DaQuaNgayLamViec, byMa["HV000109"].MucCanhBao));
        Assert.Equal((36, (byte)3), (byMa["HV000110"].DaQuaNgayLamViec, byMa["HV000110"].MucCanhBao));

        // 3. Quét cảnh báo 2 lần liên tiếp cùng ngày -> lần 2 không sinh trùng
        var lan1 = await cbSvc.QuetVaSinhCanhBaoAsync(ngayTinh);
        var lan2 = await cbSvc.QuetVaSinhCanhBaoAsync(ngayTinh);
        Assert.True(lan1 > 0);
        Assert.Equal(0, lan2);

        await gd.RollbackAsync();
    }
}
