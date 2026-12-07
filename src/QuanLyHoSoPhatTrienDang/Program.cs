using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Services;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;

var builder = WebApplication.CreateBuilder(args);

var thuMucKhoa = builder.Configuration["BaoMat:ThuMucKhoa"];
var khoKhoa = new KhoKhoa(thuMucKhoa);

if (args.Contains("tao-khoa", StringComparer.OrdinalIgnoreCase))
{
    var daTao = khoKhoa.TaoKhoaNeuChuaCo();
    Console.WriteLine($"Thư mục khóa: {khoKhoa.ThuMuc}");
    Console.WriteLine(daTao.Count == 0
        ? "Các tệp khóa đã tồn tại (không ghi đè)."
        : $"Đã tạo: {string.Join(", ", daTao)}");
    return;
}

// Tự tạo khóa lần đầu nếu chưa có (không ghi đè khóa cũ)
khoKhoa.TaoKhoaNeuChuaCo();

// Lớp dữ liệu: SQL Server LocalDB
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("QLHoSo")));

// Dịch vụ bảo mật & nền tảng (Bước 2)
builder.Services.AddSingleton(khoKhoa);
builder.Services.AddSingleton<MaHoa>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<INguoiDungHienTai, NguoiDungWeb>();
builder.Services.AddScoped<ThamSoService>();
builder.Services.AddScoped<MaKiemTraService>();
builder.Services.AddScoped<NhatKyService>();
builder.Services.AddScoped<GiaoDichServiceBase>();

// Dịch vụ xác thực, phân quyền, phạm vi (Bước 3)
builder.Services.AddScoped<XacThucService>();
builder.Services.AddScoped<PhanQuyenService>();
builder.Services.AddScoped<PhamViService>();

// Dịch vụ danh mục & nguồn phát triển Đảng (Bước 4 & 5)
builder.Services.AddScoped<NhapLoCsvService>();
builder.Services.AddScoped<HocVienService>();
builder.Services.AddScoped<DangVienService>();
builder.Services.AddScoped<XepLoaiService>();
builder.Services.AddScoped<KetQuaHocTapService>();
builder.Services.AddScoped<DeXuatNguonService>();
builder.Services.AddScoped<BoiDuongService>();

// Dịch vụ hồ sơ xin vào Đảng, thẩm tra, xét kết nạp (Bước 6, 7, 8)
builder.Services.AddScoped<TrangThaiHoSoService>();
builder.Services.AddScoped<CheDuLieuService>();
builder.Services.AddSingleton<TepQuetService>();
builder.Services.AddScoped<HoSoVaoDangService>();
builder.Services.AddScoped<ThamTraService>();
builder.Services.AddScoped<KetNapService>();

// Dịch vụ đảng viên dự bị/chính thức, báo cáo, hỗ trợ ra quyết định (Bước 9, 10, 11)
builder.Services.AddScoped<ChinhThucService>();
builder.Services.AddSingleton<GiaDanhService>();
builder.Services.AddScoped<BaoCaoService>();
builder.Services.AddScoped<KeHoachService>();
builder.Services.AddScoped<CanhBaoService>();
builder.Services.AddHostedService<QuetCanhBaoHostedService>();

// Dịch vụ ISR, sao lưu, quyền riêng tư, ngoại tuyến (Bước 12, 13)
builder.Services.AddScoped<GiamSatService>();
builder.Services.AddScoped<PhanTichIsrService>();
builder.Services.AddScoped<SaoLuuService>();
builder.Services.AddScoped<YeuCauDieuChinhService>();
builder.Services.AddScoped<GioiHanLuuTruService>();
builder.Services.AddScoped<DongBoService>();
builder.Services.AddHostedService<SaoLuuHostedService>();
builder.Services.AddHostedService<GioiHanLuuTruHostedService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/TaiKhoan/DangNhap";
        options.AccessDeniedPath = "/TaiKhoan/TuChoiTruyCap";
        options.Cookie.Name = "QLHSPTD.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(20);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Cho dự án test truy cập (WebApplicationFactory)
public partial class Program { }
