using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyHoSoPhatTrienDang.Services;

namespace QuanLyHoSoPhatTrienDang.Controllers;

[Authorize]
public class DongBoController(DongBoService service) : Controller
{
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> DongBoHangDoi([FromBody] List<ThaoTacNgoaiTuyen> hangDoi)
    {
        if (hangDoi == null || hangDoi.Count == 0)
            return Ok(Array.Empty<KetQuaDongBoDong>());

        var kq = await service.DongBoHangDoiAsync(hangDoi);
        return Ok(kq);
    }
}
