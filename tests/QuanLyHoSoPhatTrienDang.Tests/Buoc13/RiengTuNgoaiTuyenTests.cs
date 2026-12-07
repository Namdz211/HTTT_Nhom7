using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Filters;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;
using QuanLyHoSoPhatTrienDang.Tests.HaTang;

namespace QuanLyHoSoPhatTrienDang.Tests.Buoc13;

[Collection("CSDL")]
public class RiengTuNgoaiTuyenTests(CsdlTestFixture csdl)
{
    [Fact]
    public async Task QuyenDieuChinh_ChongTuDuyet_BatBuocLyDo_VaMoKhoaTamCapNhatBanGhiKhoa()
    {
        var thuMucTam = Path.Combine(Path.GetTempPath(), "QLHS_B13Keys_" + Guid.NewGuid().ToString("N"));
        try
        {
            var kho = new KhoKhoa(thuMucTam);
            kho.TaoKhoaNeuChuaCo();
            var maHoa = new MaHoa(kho);

            using var db = csdl.TaoDb();
            using var gd = await db.Database.BeginTransactionAsync();

            var cuy1 = new NguoiDungCoDinh("ND00000003", "CUY", "Đại đội 1", null, "chiuy01");
            var cbt = new NguoiDungCoDinh("ND00000005", "CBT", null, null, "cbt01");
            var hvi = new NguoiDungCoDinh("ND00000006", "HVI", "Đại đội 1", "HV000006", "hocvien_t13");
            var maKt = new MaKiemTraService(db);
            var nhatKy = new NhatKyService(db);
            var thamSo = new ThamSoService(db);

            // Tạo đủ bước để LYLICH của HV000006 đạt TrangThaiDuyet = 3 (đã khóa)
            var nguon = new DeXuatNguonService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1), thamSo);
            await nguon.LapDanhSachAsync(new DSNGUON
            {
                SoDS = "T13-DSN01", NgayLap = new DateTime(2026, 2, 1), NamHoc = "2025-2026", DotXet = 1, DonVi = "Đại đội 1"
            }, [new CT_DSNGUON { SoDS = "T13-DSN01", MaHV = "HV000006" }]);
            await nguon.XetThongQuaAsync("T13-DSN01", "Thông qua", new DateTime(2026, 2, 5), 1);

            var bd = new BoiDuongService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1));
            await bd.ThemAsync(new GIAYCNBD
            {
                SoGiayCN = "T13-CN01", MaHV = "HV000006", NgayCap = new DateTime(2026, 3, 1),
                TuNgay = new DateTime(2026, 2, 10), DenNgay = new DateTime(2026, 2, 20)
            });

            var hoSo = new HoSoVaoDangService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1), thamSo, maHoa, new CheDuLieuService(cuy1));
            await hoSo.ThemDonXinAsync(new DONXIN
            {
                SoDon = "T13-DON01", MaHV = "HV000006", NgayLamDon = new DateTime(2026, 3, 5),
                NgayTiepNhan = new DateTime(2026, 3, 6), CoBanSaoCCCD = true, CoBanSaoKhaiSinh = true, CoPhieuTTDauVao = true
            });
            await hoSo.LuuLyLichAsync(new LyLichNhapViewModel
            {
                SoLyLich = "T13-LL01", MaHV = "HV000006", NgayKhai = new DateTime(2026, 3, 8),
                DanToc = "Kinh", QueQuan = "Nam Định (cũ)", NoiO = "Hà Nội",
                ThanNhan = [new CT_LYLICH { HoTenTN = "Nguyễn Văn T", QuanHe = "Bố" }]
            }, laSua: false);

            var thamTra = new ThamTraService(db, maKt, nhatKy, cbt, new PhamViService(cbt), maHoa);
            await thamTra.CapNhatKetLuanThamTraAsync(new KetLuanThamTraViewModel
            {
                SoLyLich = "T13-LL01", SoPhienBan = 1, KetLuanThamTra = "Đảm bảo tiêu chuẩn", NgayThamTra = new DateTime(2026, 3, 20)
            });
            await new HoSoVaoDangService(db, maKt, nhatKy, cbt, new PhamViService(cbt), thamSo, maHoa, new CheDuLieuService(cbt))
                .DuyetLyLichAsync("T13-LL01", 2);

            var llKhoa = await db.LYLICH.AsNoTracking().FirstAsync(l => l.SoLyLich == "T13-LL01");
            Assert.Equal((byte)3, llKhoa.TrangThaiDuyet);

            // Học viên gửi yêu cầu đính chính QueQuan trên bản ghi đã khóa
            var ycHvi = new YeuCauDieuChinhService(db, maKt, nhatKy, hvi, new PhamViService(hvi), maHoa);
            var yc = await ycHvi.GuiYeuCauAsync("HV000006", "LYLICH", "T13-LL01", "QueQuan", "Đính chính theo CCCD mới", "HocVien");

            // Chống tự duyệt
            await Assert.ThrowsAsync<LoiNghiepVu>(() => ycHvi.DongYVaCapNhatAsync(yc.MaYC, "Ninh Bình"));

            // Từ chối không có lý do -> chặn
            var ycCbt = new YeuCauDieuChinhService(db, maKt, nhatKy, cbt, new PhamViService(cbt), maHoa);
            await Assert.ThrowsAsync<LoiNghiepVu>(() => ycCbt.TuChoiAsync(yc.MaYC, ""));

            // Đồng ý -> tạm mở khóa, sửa QueQuan, tính lại MaKiemTra, giữ nguyên TrangThaiDuyet = 3
            await ycCbt.DongYVaCapNhatAsync(yc.MaYC, "Ninh Bình");

            var llSau = await db.LYLICH.AsNoTracking().FirstAsync(l => l.SoLyLich == "T13-LL01");
            Assert.Equal("Ninh Bình", llSau.QueQuan);
            Assert.Equal((byte)3, llSau.TrangThaiDuyet);
            Assert.Empty(await maKt.KiemTraBangAsync("LYLICH"));

            // Sửa trực tiếp bằng SQL khi chưa mở khóa tạm -> trigger TRG_KHOA_LYLICH vẫn chặn (và tự rollback gd)
            var ex = await Assert.ThrowsAsync<SqlException>(() =>
                db.Database.ExecuteSqlRawAsync("UPDATE LYLICH SET QueQuan = N'Bị sửa lậu' WHERE SoLyLich = 'T13-LL01'"));
            Assert.Equal(50001, ex.Number);
        }
        finally
        {
            if (Directory.Exists(thuMucTam)) Directory.Delete(thuMucTam, true);
        }
    }

    [Fact]
    public async Task GioiHanLuuTru_XoaTruongNhayCamHoSoKhongKetNapSau24Thang()
    {
        var thuMucTam = Path.Combine(Path.GetTempPath(), "QLHS_B13Ret_" + Guid.NewGuid().ToString("N"));
        try
        {
            var kho = new KhoKhoa(thuMucTam);
            kho.TaoKhoaNeuChuaCo();
            var maHoa = new MaHoa(kho);

            using var db = csdl.TaoDb();
            using var gd = await db.Database.BeginTransactionAsync();

            var cuy1 = new NguoiDungCoDinh("ND00000003", "CUY", "Đại đội 1", null, "chiuy01");
            var maKt = new MaKiemTraService(db);
            var nhatKy = new NhatKyService(db);
            var thamSo = new ThamSoService(db);

            // HV000008 chưa vào Đảng, khai lý lịch từ 01/01/2024
            var nguon = new DeXuatNguonService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1), thamSo);
            await nguon.LapDanhSachAsync(new DSNGUON
            {
                SoDS = "T13-DSN02", NgayLap = new DateTime(2023, 12, 1), NamHoc = "2023-2024", DotXet = 1, DonVi = "Đại đội 1"
            }, [new CT_DSNGUON { SoDS = "T13-DSN02", MaHV = "HV000008" }]);
            await nguon.XetThongQuaAsync("T13-DSN02", "Thông qua", new DateTime(2023, 12, 5), 1);

            var bd = new BoiDuongService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1));
            await bd.ThemAsync(new GIAYCNBD
            {
                SoGiayCN = "T13-CN02", MaHV = "HV000008", NgayCap = new DateTime(2023, 12, 20),
                TuNgay = new DateTime(2023, 12, 10), DenNgay = new DateTime(2023, 12, 15)
            });

            var hoSo = new HoSoVaoDangService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1), thamSo, maHoa, new CheDuLieuService(cuy1));
            await hoSo.ThemDonXinAsync(new DONXIN
            {
                SoDon = "T13-DON02", MaHV = "HV000008", NgayLamDon = new DateTime(2023, 12, 25),
                NgayTiepNhan = new DateTime(2023, 12, 26), CoBanSaoCCCD = true, CoBanSaoKhaiSinh = true, CoPhieuTTDauVao = true
            });
            await hoSo.LuuLyLichAsync(new LyLichNhapViewModel
            {
                SoLyLich = "T13-LL02", MaHV = "HV000008", NgayKhai = new DateTime(2024, 1, 1),
                DanToc = "Kinh", TonGiao = "Không", QueQuan = "Hà Nam", NoiO = "Số 1 Hoàng Quốc Việt",
                LichSuBanThan = "Học sinh THPT",
                ThanNhan = [new CT_LYLICH { HoTenTN = "Nguyễn Văn X", QuanHe = "Bố", TonGiaoTN = "Không", NoiO = "Hà Nam", LichSuChinhTri = "Tốt" }]
            }, laSua: false);

            var gioiHan = new GioiHanLuuTruService(db, maKt, nhatKy, thamSo);
            var soDaXoa = await gioiHan.XoaTruongNhayCamQuaHanAsync(new DateTime(2026, 6, 1));
            Assert.True(soDaXoa >= 1);

            var llSau = await db.LYLICH.AsNoTracking().FirstAsync(l => l.SoLyLich == "T13-LL02");
            Assert.Null(llSau.TonGiao);
            Assert.Null(llSau.NoiO);
            Assert.Null(llSau.LichSuBanThan);

            var tnSau = await db.CT_LYLICH.AsNoTracking().FirstAsync(c => c.SoLyLich == "T13-LL02");
            Assert.Null(tnSau.TonGiaoTN);
            Assert.Null(tnSau.LichSuChinhTri);
            Assert.Empty(await maKt.KiemTraBangAsync("LYLICH"));

            await gd.RollbackAsync();
        }
        finally
        {
            if (Directory.Exists(thuMucTam)) Directory.Delete(thuMucTam, true);
        }
    }

    [Fact]
    public async Task DongBoNgoaiTuyen_Muc103_MayAVaMayB_XungDotKhongGhiDe_VaChanBanGhiKhoa()
    {
        using var db = csdl.TaoDb();
        using var gd = await db.Database.BeginTransactionAsync();

        var cbt = new NguoiDungCoDinh("ND00000005", "CBT", null, null, "cbt01");
        var maKt = new MaKiemTraService(db);
        var nhatKy = new NhatKyService(db);
        var dongBo = new DongBoService(db, maKt, nhatKy, cbt, new PhamViService(cbt));

        // Chuẩn bị T13-NQ01 đạt SoPhienBan = 3 (1 thêm + 2 sửa) và T13-NQ03 đã khóa (TrangThaiDuyet = 3)
        var nq1 = new NQKETNAP
        {
            SoNQ = "T13-NQ01", MaHV = "HV000010", NgayHop = new DateTime(2026, 11, 1),
            TongSoDV = 12, SoCoMat = 12, SoTanThanh = 12, TrangThaiDuyet = 1, SoPhienBan = 3
        };
        nq1.MaKiemTra = MaKiemTraService.Tinh("NQKETNAP", nq1);
        db.NQKETNAP.Add(nq1);

        var nqKhoa = new NQKETNAP
        {
            SoNQ = "T13-NQ03", MaHV = "HV000011", NgayHop = new DateTime(2026, 11, 1),
            TongSoDV = 12, SoCoMat = 12, SoTanThanh = 12, TrangThaiDuyet = 3, SoPhienBan = 2
        };
        nqKhoa.MaKiemTra = MaKiemTraService.Tinh("NQKETNAP", nqKhoa);
        db.NQKETNAP.Add(nqKhoa);
        await db.SaveChangesAsync();

        var hangDoi = new List<ThaoTacNgoaiTuyen>
        {
            new("TT1", "May_A", "NQKETNAP", "T13-NQ01", 3, "Sua", new() { ["SoTanThanh"] = "11", ["NoiDung"] = "Máy A cập nhật" }),
            new("TT2", "May_B", "NQKETNAP", "T13-NQ01", 3, "Sua", new() { ["SoTanThanh"] = "10", ["NoiDung"] = "Máy B ghi đè" }),
            new("TT3", "May_B", "NQKETNAP", "T13-NQ02", 0, "Them", new() { ["MaHV"] = "HV000012", ["TongSoDV"] = "12", ["SoCoMat"] = "12", ["SoTanThanh"] = "12", ["NgayHop"] = "2026-11-15" }),
            new("TT4", "May_A", "NQKETNAP", "T13-NQ03", 2, "Sua", new() { ["NoiDung"] = "Sửa bản ghi đã khóa" })
        };

        var ketQua = await dongBo.DongBoHangDoiAsync(hangDoi);

        Assert.Equal("ApDung", ketQua[0].TrangThai);
        Assert.Equal(4, ketQua[0].SoPhienBanMoi);

        Assert.Equal("XungDot", ketQua[1].TrangThai);
        Assert.Equal("ApDung", ketQua[2].TrangThai);
        Assert.Equal("TuChoiDaKhoa", ketQua[3].TrangThai);

        // Xác nhận Máy B không ghi đè dữ liệu của Máy A
        var nq1Db = await db.NQKETNAP.AsNoTracking().FirstAsync(n => n.SoNQ == "T13-NQ01");
        Assert.Equal((short)11, nq1Db.SoTanThanh);
        Assert.Equal("Máy A cập nhật", nq1Db.NoiDung);

        // Có bản ghi giám sát xung đột và cảnh báo
        Assert.True(await db.SUKIENGIAMSAT.AnyAsync(s => s.NguonSK == "XungDot" && s.MoTa != null && s.MoTa.Contains("T13-NQ01")));
        Assert.True(await db.CANHBAO.AnyAsync(c => c.LoaiCB == "BAT_THUONG" && c.NoiDung != null && c.NoiDung.Contains("T13-NQ01")));

        await gd.RollbackAsync();
    }

    [Fact]
    public void MoiControllerVaActionDeuCoBaoVeAuthorizeHoacQuyen()
    {
        var assembly = typeof(QuanLyHoSoPhatTrienDang.Controllers.HomeController).Assembly;
        var controllers = assembly.GetTypes()
            .Where(t => typeof(Controller).IsAssignableFrom(t) && !t.IsAbstract)
            .ToList();

        Assert.NotEmpty(controllers);

        foreach (var ctrl in controllers)
        {
            bool classProtected = ctrl.GetCustomAttributes<AuthorizeAttribute>(true).Any()
                                  || ctrl.GetCustomAttributes<QuyenAttribute>(true).Any();

            var actions = ctrl.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => !m.IsSpecialName && !m.GetCustomAttributes<NonActionAttribute>(true).Any());

            foreach (var action in actions)
            {
                bool allowAnon = action.GetCustomAttributes<AllowAnonymousAttribute>(true).Any();
                bool actionProtected = action.GetCustomAttributes<AuthorizeAttribute>(true).Any()
                                       || action.GetCustomAttributes<QuyenAttribute>(true).Any();
                Assert.True(classProtected || actionProtected || allowAnon,
                    $"Action {ctrl.Name}.{action.Name} thiếu [Authorize], [Quyen] hoặc [AllowAnonymous].");
            }
        }
    }
}
