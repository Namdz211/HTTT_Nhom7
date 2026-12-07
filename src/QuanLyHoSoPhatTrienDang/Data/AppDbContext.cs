using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace QuanLyHoSoPhatTrienDang.Data;

/// <summary>
/// DbContext ánh xạ đúng tên bảng/trường của từ điển dữ liệu.
/// Phần DbSet, khóa ghép, trigger nằm ở AppDbContext.Sinh.cs (sinh tự động).
/// </summary>
public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    static partial void CauHinhSinh(ModelBuilder modelBuilder);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        CauHinhSinh(modelBuilder);

        // Cột CHAR(n) bị SQL Server đệm khoảng trắng (vd 'HV000001  '): cắt khi đọc để so sánh trong C# đúng.
        var catKhoangTrang = new ValueConverter<string, string>(v => v, v => v.TrimEnd());
        foreach (var thucThe in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var thuocTinh in thucThe.GetProperties())
            {
                var kieu = thuocTinh.GetColumnType();
                if (thuocTinh.ClrType == typeof(string) && kieu != null && kieu.StartsWith("char("))
                    thuocTinh.SetValueConverter(catKhoangTrang);
            }
        }
    }
}
