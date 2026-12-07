using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;

var builder = WebApplication.CreateBuilder(args);

// Lớp dữ liệu: SQL Server LocalDB, chuỗi kết nối trong appsettings.json
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("QLHoSo")));

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Cho dự án test truy cập (WebApplicationFactory)
public partial class Program { }
