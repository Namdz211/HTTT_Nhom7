using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Services;
using QuanLyHoSoPhatTrienDang.Tests.HaTang;

namespace QuanLyHoSoPhatTrienDang.Tests.Buoc03;

[Collection("CSDL")]
public class XacThucPhanQuyenTests(CsdlTestFixture csdl)
{
    [Fact]
    public async Task DangNhapDung_GhiLichSuVaChuyenTrangChu()
    {
        using var factory = new WebTestFactory(csdl);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var resp = await WebTestFactory.DangNhapClientAsync(client, "cbq01", "Nhom8@2026");
        Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
        Assert.Equal("/", resp.Headers.Location?.OriginalString);

        var homeResp = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, homeResp.StatusCode);

        using var db = csdl.TaoDb();
        var lsMoiNhat = await db.LICHSUDANGNHAP
            .Where(l => l.MaND == "ND00000001")
            .OrderByDescending(l => l.MaLS)
            .FirstAsync();
        Assert.Equal((byte)1, lsMoiNhat.KetQua);
    }

    [Fact]
    public async Task SaiMatKhau5Lan_BiKhoaTam_Lan6DungVanTuChoi()
    {
        using var db = csdl.TaoDb();
        var xacThuc = new XacThucService(db, new NhatKyService(db));
        try
        {
            for (var i = 1; i <= 5; i++)
            {
                var kqSai = await xacThuc.DangNhapAsync("cbq02", "SaiMatKhau", "127.0.0.1");
                Assert.False(kqSai.ThanhCong);
            }

            var nd = await db.NGUOIDUNG.AsNoTracking().FirstAsync(u => u.TenDangNhap == "cbq02");
            Assert.Equal((byte)2, nd.TrangThai);
            Assert.Equal((byte)5, nd.SoLanSai);

            // Lần thứ 6 nhập mật khẩu đúng vẫn bị từ chối vì tài khoản đã tạm khóa
            var kqDungKhiKhoa = await xacThuc.DangNhapAsync("cbq02", "Nhom8@2026", "127.0.0.1");
            Assert.False(kqDungKhiKhoa.ThanhCong);
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync(
                "UPDATE NGUOIDUNG SET TrangThai = 0, SoLanSai = 0 WHERE TenDangNhap = 'cbq02'");
        }
    }

    [Fact]
    public async Task HocVien_GoiActionQuanTri_TraVe403()
    {
        using var factory = new WebTestFactory(csdl);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var loginResp = await WebTestFactory.DangNhapClientAsync(client, "hocvien01", "Nhom8@2026");
        Assert.Equal(HttpStatusCode.Redirect, loginResp.StatusCode);

        var r1 = await client.GetAsync("/QuanTriTaiKhoan");
        Assert.Equal(HttpStatusCode.Forbidden, r1.StatusCode);

        var r2 = await client.GetAsync("/PhanQuyen");
        Assert.Equal(HttpStatusCode.Forbidden, r2.StatusCode);
    }

    [Fact]
    public async Task PhamViDonVi_LocDungTheoDonViVaToanHocVien()
    {
        using var db = csdl.TaoDb();

        var cbq1 = new PhamViService(new NguoiDungCoDinh("ND00000001", "CBQ", "Đại đội 1", null, "cbq01"));
        Assert.Equal(150, await cbq1.LocHocVien(db.HOCVIEN).CountAsync());
        Assert.Equal(20, await cbq1.LocDangVien(db.DANGVIEN).CountAsync());
        // HV000151 thuộc Đại đội 2 -> CBQ Đại đội 1 không được truy cập
        await Assert.ThrowsAsync<KhongCoQuyen>(() => cbq1.KiemTraHocVienAsync(db, "HV000151"));

        var cbt = new PhamViService(new NguoiDungCoDinh("ND00000005", "CBT", null, null, "cbt01"));
        Assert.True(cbt.LaToanHocVien);
        Assert.Equal(3000, await cbt.LocHocVien(db.HOCVIEN).CountAsync());
        Assert.Equal(400, await cbt.LocDangVien(db.DANGVIEN).CountAsync());
    }
}
