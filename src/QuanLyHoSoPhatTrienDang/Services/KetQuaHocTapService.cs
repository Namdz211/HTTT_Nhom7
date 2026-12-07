using System.Globalization;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;

namespace QuanLyHoSoPhatTrienDang.Services;

public record KetQuaHtrlDong(
    string MaHV,
    string HoTen,
    string DonVi,
    string NamHoc,
    byte HocKy,
    decimal? DiemTB,
    string? XepLoaiHT,
    string? XepLoaiRL,
    string? KhenThuong,
    string? HinhThucKyLuat,
    DateTime? NgayHetKyLuat,
    decimal? DiemNLCH,
    string? XepLoaiNLCH);

public class KetQuaHocTapService(
    AppDbContext db,
    PhamViService phamVi,
    XepLoaiService xepLoai,
    MaHoa maHoa,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung)
{
    private const int KichThuocTrang = 30;

    private static string TaoAad(string maHV, string namHoc, byte hocKy) =>
        MaHoa.Aad("KETQUAHTRL", $"{maHV.Trim()}|{namHoc.Trim()}|{hocKy}", "HinhThucKyLuat");

    public async Task<TrangKetQua<KetQuaHtrlDong>> TimKiemAsync(string? tuKhoa, string? namHoc, byte? hocKy, string? donVi, int trang = 1)
    {
        if (trang < 1) trang = 1;
        var hvQuery = phamVi.LocHocVien(db.HOCVIEN.AsNoTracking());
        if (!string.IsNullOrWhiteSpace(donVi))
            hvQuery = hvQuery.Where(h => h.DonVi == donVi.Trim());

        var q = from k in db.KETQUAHTRL.AsNoTracking()
                join h in hvQuery on k.MaHV equals h.MaHV
                select new { k, h };

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var tk = tuKhoa.Trim();
            q = q.Where(x => x.k.MaHV.Contains(tk) || x.h.HoTen.Contains(tk));
        }
        if (!string.IsNullOrWhiteSpace(namHoc))
            q = q.Where(x => x.k.NamHoc == namHoc.Trim());
        if (hocKy.HasValue)
            q = q.Where(x => x.k.HocKy == hocKy.Value);

        var tongSo = await q.CountAsync();
        var tongTrang = Math.Max(1, (int)Math.Ceiling(tongSo / (double)KichThuocTrang));
        if (trang > tongTrang) trang = tongTrang;

        var rows = await q.OrderByDescending(x => x.k.NamHoc)
            .ThenByDescending(x => x.k.HocKy)
            .ThenBy(x => x.k.MaHV)
            .Skip((trang - 1) * KichThuocTrang)
            .Take(KichThuocTrang)
            .ToListAsync();

        var ds = rows.Select(x => new KetQuaHtrlDong(
            x.k.MaHV,
            x.h.HoTen,
            x.h.DonVi,
            x.k.NamHoc,
            x.k.HocKy,
            x.k.DiemTB,
            x.k.XepLoaiHT,
            x.k.XepLoaiRL,
            x.k.KhenThuong,
            GiaiMaKyLuatAnToan(x.k),
            x.k.NgayHetKyLuat,
            x.k.DiemNLCH,
            x.k.XepLoaiNLCH)).ToList();

        return new TrangKetQua<KetQuaHtrlDong>(ds, tongSo, trang, tongTrang);
    }

    public async Task<KetQuaHtrlViewModel> LayChiTietAsync(string maHV, string namHoc, byte hocKy)
    {
        var hv = await phamVi.KiemTraHocVienAsync(db, maHV);
        var kq = await db.KETQUAHTRL.AsNoTracking()
            .FirstOrDefaultAsync(k => k.MaHV == hv.MaHV && k.NamHoc == namHoc.Trim() && k.HocKy == hocKy)
            ?? throw new LoiNghiepVu("Không tìm thấy kết quả học tập, rèn luyện.");

        return new KetQuaHtrlViewModel
        {
            MaHV = kq.MaHV,
            HoTen = hv.HoTen,
            DonVi = hv.DonVi,
            NamHoc = kq.NamHoc,
            HocKy = kq.HocKy,
            DiemTB = kq.DiemTB,
            XepLoaiHT = kq.XepLoaiHT,
            XepLoaiRL = kq.XepLoaiRL,
            KhenThuong = kq.KhenThuong,
            HinhThucKyLuat = GiaiMaKyLuatAnToan(kq),
            NgayHetKyLuat = kq.NgayHetKyLuat,
            DiemNLCH = kq.DiemNLCH,
            XepLoaiNLCH = kq.XepLoaiNLCH
        };
    }

    public async Task LuuAsync(KetQuaHtrlViewModel vm, bool choPhepCapNhat = true)
    {
        var hv = await phamVi.KiemTraHocVienAsync(db, vm.MaHV);
        var namHoc = vm.NamHoc.Trim();
        if (vm.HocKy is not (1 or 2)) throw new LoiNghiepVu("Học kỳ chỉ nhận 1 hoặc 2.");
        if (vm.DiemTB is < 0 or > 10) throw new LoiNghiepVu("Điểm trung bình phải nằm trong khoảng 0 đến 10.");
        if (vm.DiemNLCH is < 0 or > 10) throw new LoiNghiepVu("Điểm năng lực chỉ huy phải nằm trong khoảng 0 đến 10.");

        var xlHt = xepLoai.TinhXepLoaiHT(vm.DiemTB);
        var xlNlch = xepLoai.TinhXepLoaiNLCH(vm.DiemNLCH);
        var kyLuatMa = string.IsNullOrWhiteSpace(vm.HinhThucKyLuat)
            ? null
            : maHoa.MaHoaChuoi(vm.HinhThucKyLuat.Trim(), TaoAad(hv.MaHV, namHoc, vm.HocKy));

        var hienCo = await db.KETQUAHTRL
            .FirstOrDefaultAsync(k => k.MaHV == hv.MaHV && k.NamHoc == namHoc && k.HocKy == vm.HocKy);

        if (hienCo == null)
        {
            var moi = new KETQUAHTRL
            {
                MaHV = hv.MaHV,
                NamHoc = namHoc,
                HocKy = vm.HocKy,
                DiemTB = vm.DiemTB,
                XepLoaiHT = xlHt,
                XepLoaiRL = vm.XepLoaiRL?.Trim(),
                KhenThuong = vm.KhenThuong?.Trim(),
                HinhThucKyLuat = kyLuatMa,
                NgayHetKyLuat = vm.NgayHetKyLuat,
                DiemNLCH = vm.DiemNLCH,
                XepLoaiNLCH = xlNlch
            };
            db.KETQUAHTRL.Add(moi);
            await db.SaveChangesAsync();
            await nhatKy.GhiAsync(nguoiDung.MaND, "KETQUAHTRL", $"{hv.MaHV}|{namHoc}|{vm.HocKy}", 'I', null,
                GiaoDichServiceBase.TomTatAnToan("KETQUAHTRL", moi));
        }
        else
        {
            if (!choPhepCapNhat)
                throw new LoiNghiepVu($"Đã tồn tại kết quả của {hv.MaHV} kỳ {vm.HocKy} năm {namHoc}.");

            var cu = GiaoDichServiceBase.TomTatAnToan("KETQUAHTRL", hienCo);
            hienCo.DiemTB = vm.DiemTB;
            hienCo.XepLoaiHT = xlHt;
            hienCo.XepLoaiRL = vm.XepLoaiRL?.Trim();
            hienCo.KhenThuong = vm.KhenThuong?.Trim();
            hienCo.HinhThucKyLuat = kyLuatMa;
            hienCo.NgayHetKyLuat = vm.NgayHetKyLuat;
            hienCo.DiemNLCH = vm.DiemNLCH;
            hienCo.XepLoaiNLCH = xlNlch;
            await db.SaveChangesAsync();
            await nhatKy.GhiAsync(nguoiDung.MaND, "KETQUAHTRL", $"{hv.MaHV}|{namHoc}|{vm.HocKy}", 'U', cu,
                GiaoDichServiceBase.TomTatAnToan("KETQUAHTRL", hienCo));
        }
    }

    public async Task<KetQuaNhapLo> NhapCsvAsync(Stream stream)
    {
        var cacDong = NhapLoCsvService.DocCsv(stream, boQuaTieuDe: true);
        var loi = new List<LoiDongCsv>();
        var thanhCong = 0;

        for (var i = 0; i < cacDong.Count; i++)
        {
            var soDong = i + 2;
            var c = cacDong[i];
            if (c.Length < 5)
            {
                loi.Add(new LoiDongCsv(soDong, "Thiếu cột (cần: MaHV,NamHoc,HocKy,DiemTB,XepLoaiRL[,KhenThuong,HinhThucKyLuat,NgayHetKyLuat,DiemNLCH])."));
                continue;
            }

            try
            {
                var maHV = c[0].Trim();
                var namHoc = c[1].Trim();
                if (!byte.TryParse(c[2].Trim(), out var hocKy) || hocKy is not (1 or 2))
                    throw new LoiNghiepVu($"Học kỳ '{c[2]}' không hợp lệ (1 hoặc 2).");
                if (!decimal.TryParse(c[3].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var diemTB))
                    throw new LoiNghiepVu($"Điểm TB '{c[3]}' không hợp lệ.");

                var xlRl = c[4].Trim();
                var khen = c.Length > 5 && !string.IsNullOrWhiteSpace(c[5]) ? c[5].Trim() : null;
                var kyLuat = c.Length > 6 && !string.IsNullOrWhiteSpace(c[6]) ? c[6].Trim() : null;
                DateTime? ngayHetKl = null;
                if (c.Length > 7 && !string.IsNullOrWhiteSpace(c[7]))
                {
                    if (!NhapLoCsvService.ThuPhanTichNgay(c[7], out var d))
                        throw new LoiNghiepVu($"Ngày hết kỷ luật '{c[7]}' không hợp lệ.");
                    ngayHetKl = d;
                }
                decimal? diemNlch = null;
                if (c.Length > 8 && !string.IsNullOrWhiteSpace(c[8]))
                {
                    if (!decimal.TryParse(c[8].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var dNlch))
                        throw new LoiNghiepVu($"Điểm NLCH '{c[8]}' không hợp lệ.");
                    diemNlch = dNlch;
                }

                await LuuAsync(new KetQuaHtrlViewModel
                {
                    MaHV = maHV,
                    NamHoc = namHoc,
                    HocKy = hocKy,
                    DiemTB = diemTB,
                    XepLoaiRL = xlRl,
                    KhenThuong = khen,
                    HinhThucKyLuat = kyLuat,
                    NgayHetKyLuat = ngayHetKl,
                    DiemNLCH = diemNlch
                });
                thanhCong++;
            }
            catch (Exception ex) when (ex is LoiNghiepVu or KhongCoQuyen)
            {
                loi.Add(new LoiDongCsv(soDong, ex.Message));
            }
        }

        return new KetQuaNhapLo(cacDong.Count, thanhCong, loi);
    }

    private string? GiaiMaKyLuatAnToan(KETQUAHTRL kq)
    {
        if (string.IsNullOrWhiteSpace(kq.HinhThucKyLuat)) return null;
        if (!MaHoa.LaBanMa(kq.HinhThucKyLuat)) return kq.HinhThucKyLuat;
        return maHoa.GiaiMaChuoi(kq.HinhThucKyLuat, TaoAad(kq.MaHV, kq.NamHoc, kq.HocKy));
    }
}
