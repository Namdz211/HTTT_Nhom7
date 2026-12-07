using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace QuanLyHoSoPhatTrienDang.Tests.HaTang;

public class WebTestFactory(CsdlTestFixture csdl) : WebApplicationFactory<Program>
{
    private readonly string _thuMucKhoa = Path.Combine(Path.GetTempPath(), "QLHS_WebTestKeys_" + Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, cfg) =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:QLHoSo"] = csdl.ChuoiKetNoi,
                ["BaoMat:ThuMucKhoa"] = _thuMucKhoa
            });
        });
    }

    public static async Task<HttpResponseMessage> DangNhapClientAsync(HttpClient client, string tenDangNhap, string matKhau)
    {
        var getResp = await client.GetAsync("/TaiKhoan/DangNhap");
        getResp.EnsureSuccessStatusCode();
        var html = await getResp.Content.ReadAsStringAsync();
        var token = TrichXuatAntiforgeryToken(html);

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["TenDangNhap"] = tenDangNhap,
            ["MatKhau"] = matKhau
        });
        return await client.PostAsync("/TaiKhoan/DangNhap", form);
    }

    public static string TrichXuatAntiforgeryToken(string html)
    {
        var m = Regex.Match(html, @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""");
        return m.Success ? WebUtility.HtmlDecode(m.Groups[1].Value) : throw new InvalidOperationException("Không thấy __RequestVerificationToken");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (Directory.Exists(_thuMucKhoa))
        {
            try { Directory.Delete(_thuMucKhoa, true); } catch { }
        }
    }
}
