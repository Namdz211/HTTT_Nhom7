using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;

namespace QuanLyHoSoPhatTrienDang.Tests.HaTang;

/// <summary>
/// Tạo CSDL kiểm thử riêng (QLHoSoPhatTrienDang_Test) MỘT lần cho cả lượt chạy test,
/// bằng đúng các script trong thư mục db/ (giống db/tao_csdl.ps1).
/// </summary>
public sealed class CsdlTestFixture : IDisposable
{
    public const string TenCsdl = "QLHoSoPhatTrienDang_Test";
    public const string MayChu = @"(localdb)\MSSQLLocalDB";
    public string ChuoiKetNoi { get; } =
        $"Server={MayChu};Database={TenCsdl};Trusted_Connection=True;TrustServerCertificate=True";

    public CsdlTestFixture()
    {
        var master = $"Server={MayChu};Database=master;Trusted_Connection=True;TrustServerCertificate=True";
        ChayLenh(master, $"IF DB_ID('{TenCsdl}') IS NOT NULL BEGIN ALTER DATABASE [{TenCsdl}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{TenCsdl}]; END");
        ChayLenh(master, $"CREATE DATABASE [{TenCsdl}] COLLATE Vietnamese_100_CI_AS");
        SqlConnection.ClearAllPools();
        foreach (var tep in new[] { "schema.sql", "bosung.sql", "trigger.sql", "seed.sql" })
            ChayScript(ChuoiKetNoi, Path.Combine(ThuMucDb(), tep));
    }

    public AppDbContext TaoDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ChuoiKetNoi).Options);

    public static string ThuMucDb()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "db"))) d = d.Parent;
        return Path.Combine(d?.FullName ?? throw new DirectoryNotFoundException("Không thấy thư mục db/"), "db");
    }

    /// <summary>Chạy tệp .sql: tách theo dòng GO, bật QUOTED_IDENTIFIER như sqlcmd -I.</summary>
    public static void ChayScript(string chuoiKetNoi, string tep)
    {
        var noiDung = File.ReadAllText(tep);
        var cacLo = Regex.Split(noiDung, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        using var kn = new SqlConnection(chuoiKetNoi);
        kn.Open();
        new SqlCommand("SET QUOTED_IDENTIFIER ON; SET ANSI_NULLS ON;", kn).ExecuteNonQuery();
        foreach (var lo in cacLo.Where(l => !string.IsNullOrWhiteSpace(l)))
        {
            using var lenh = new SqlCommand(lo, kn) { CommandTimeout = 300 };
            lenh.ExecuteNonQuery();
        }
    }

    public static void ChayLenh(string chuoiKetNoi, string sql)
    {
        using var kn = new SqlConnection(chuoiKetNoi);
        kn.Open();
        using var lenh = new SqlCommand(sql, kn) { CommandTimeout = 300 };
        lenh.ExecuteNonQuery();
    }

    public object? Scalar(string sql)
    {
        using var kn = new SqlConnection(ChuoiKetNoi);
        kn.Open();
        return new SqlCommand(sql, kn).ExecuteScalar();
    }

    public void Dispose() => SqlConnection.ClearAllPools();
}

[CollectionDefinition("CSDL")]
public class CsdlCollection : ICollectionFixture<CsdlTestFixture> { }
