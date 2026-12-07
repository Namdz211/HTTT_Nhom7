using QuanLyHoSoPhatTrienDang.Data;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Tác vụ nền sao lưu định kỳ thay cho SQL Server Agent (LocalDB không có SQL Agent).
/// </summary>
public class SaoLuuHostedService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<SaoLuuHostedService> logger) : BackgroundService
{
    private DateTime? _ngayDaSaoLuu;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (DateTime.Now.DayOfWeek == DayOfWeek.Sunday && DateTime.Now.Hour >= 2 && _ngayDaSaoLuu != DateTime.Today)
                {
                    using var scope = scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var sl = new SaoLuuService(db, configuration, new NguoiDungHeThong());
                    await sl.SaoLuuDayDuAsync();
                    _ngayDaSaoLuu = DateTime.Today;
                    logger.LogInformation("Sao lưu tự động hằng tuần hoàn tất.");
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Lỗi sao lưu tự động.");
            }

            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }
}
