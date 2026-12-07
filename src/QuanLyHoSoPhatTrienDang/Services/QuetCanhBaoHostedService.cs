using QuanLyHoSoPhatTrienDang.Data;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Tác vụ nền quét cảnh báo thời hạn và độ lệch kế hoạch hằng ngày (mục 7.2, mặc định 06:00).
/// </summary>
public class QuetCanhBaoHostedService(IServiceScopeFactory scopeFactory, ILogger<QuetCanhBaoHostedService> logger)
    : BackgroundService
{
    private DateTime? _ngayDaChay;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var thamSo = scope.ServiceProvider.GetRequiredService<ThamSoService>();
                var gioStr = thamSo.Lay("GIO_QUET_CANH_BAO", "06:00");
                if (TimeSpan.TryParse(gioStr, out var gio) && DateTime.Now.TimeOfDay >= gio && _ngayDaChay != DateTime.Today)
                {
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var heThong = new NguoiDungHeThong();
                    var phamVi = new PhamViService(heThong);
                    var nhatKy = new NhatKyService(db);
                    var khSvc = new KeHoachService(db, phamVi, thamSo, nhatKy, heThong);
                    var cbSvc = new CanhBaoService(db, phamVi, thamSo, khSvc, nhatKy, heThong);
                    var soMoi = await cbSvc.QuetVaSinhCanhBaoAsync();
                    _ngayDaChay = DateTime.Today;
                    logger.LogInformation("Quét cảnh báo hằng ngày hoàn tất: sinh {SoMoi} cảnh báo.", soMoi);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Lỗi khi chạy tác vụ quét cảnh báo hằng ngày.");
            }

            await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
        }
    }
}
