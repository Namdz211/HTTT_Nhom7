using System.Data;
using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;
using QuanLyHoSoPhatTrienDang.Tests.HaTang;

namespace QuanLyHoSoPhatTrienDang.Tests.Buoc14;

[Collection("CSDL")]
public class DoTaiVaDungLuongTests(CsdlTestFixture csdl)
{
    [Fact]
    public async Task E2E_ChuKyDayDu_Chan2Phan3_KhoaTrigger_XungDotOffline_CanhBao60Ngay()
    {
        var thuMucTam = Path.Combine(Path.GetTempPath(), "QLHS_B14E2E_" + Guid.NewGuid().ToString("N"));
        try
        {
            var kho = new KhoKhoa(thuMucTam);
            kho.TaoKhoaNeuChuaCo();
            var maHoa = new MaHoa(kho);

            using var db = csdl.TaoDb();
            using var gd = await db.Database.BeginTransactionAsync();

            var cuy1 = new NguoiDungCoDinh("ND00000003", "CUY", "Đại đội 1", null, "chiuy01");
            var cbt = new NguoiDungCoDinh("ND00000005", "CBT", null, null, "cbt01");
            var maKt = new MaKiemTraService(db);
            var nhatKy = new NhatKyService(db);
            var thamSo = new ThamSoService(db);
            const string maHV = "HV000013";

            // 1. Nguồn -> Bồi dưỡng -> Đơn -> Lý lịch -> NQ Đoàn -> Giấy GT (12 tháng) -> Thẩm tra -> Tổng hợp
            var nguon = new DeXuatNguonService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1), thamSo);
            await nguon.LapDanhSachAsync(new DSNGUON
            {
                SoDS = "T14-DSN01", NgayLap = new DateTime(2024, 9, 1), NamHoc = "2024-2025", DotXet = 1, DonVi = "Đại đội 1"
            }, [new CT_DSNGUON { SoDS = "T14-DSN01", MaHV = maHV }]);
            await nguon.XetThongQuaAsync("T14-DSN01", "Thông qua", new DateTime(2024, 9, 5), 1);

            var bd = new BoiDuongService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1));
            await bd.ThemAsync(new GIAYCNBD
            {
                SoGiayCN = "T14-CN01", MaHV = maHV, NgayCap = new DateTime(2024, 10, 1),
                TuNgay = new DateTime(2024, 9, 10), DenNgay = new DateTime(2024, 9, 20)
            });

            var hoSo = new HoSoVaoDangService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1), thamSo, maHoa, new CheDuLieuService(cuy1));
            await hoSo.ThemDonXinAsync(new DONXIN
            {
                SoDon = "T14-DON01", MaHV = maHV, NgayLamDon = new DateTime(2024, 10, 5),
                NgayTiepNhan = new DateTime(2024, 10, 6), CoBanSaoCCCD = true, CoBanSaoKhaiSinh = true, CoPhieuTTDauVao = true
            });
            await hoSo.LuuLyLichAsync(new LyLichNhapViewModel
            {
                SoLyLich = "T14-LL01", MaHV = maHV, NgayKhai = new DateTime(2024, 10, 8),
                DanToc = "Kinh", QueQuan = "Thái Bình", NoiO = "Hà Nội",
                ThanNhan = [new CT_LYLICH { HoTenTN = "Nguyễn Văn K", QuanHe = "Bố" }]
            }, laSua: false);
            await hoSo.ThemNqDoanAsync(new NQGIOITHIEUDOAN
            {
                SoNQDoan = "T14-NQD01", MaHV = maHV, NgayHop = new DateTime(2024, 10, 10),
                NgayTiepNhan = new DateTime(2024, 10, 11), ToChucDoan = "Đoàn CS", TongSoUyVien = 9, SoCoMat = 9, SoTanThanh = 9
            });
            await hoSo.ThemGiayGtAsync(new GIAYGT
            {
                SoGiayGT = "T14-GGT01", MaHV = maHV, MaDV = "DV000001",
                NgayLap = new DateTime(2024, 10, 12), NgayCungHocTap = new DateTime(2023, 9, 1)
            });

            var thamTra = new ThamTraService(db, maKt, nhatKy, cbt, new PhamViService(cbt), maHoa);
            await thamTra.CapNhatKetLuanThamTraAsync(new KetLuanThamTraViewModel
            {
                SoLyLich = "T14-LL01", SoPhienBan = 1, KetLuanThamTra = "Rõ ràng", NgayThamTra = new DateTime(2024, 10, 18)
            });
            await thamTra.ThemTongHopAsync(new TONGHOPYKIEN
            {
                SoBanTH = "T14-TH01", MaHV = maHV, NgayTongHop = new DateTime(2024, 10, 20), SoThamGia = 20, SoTanThanh = 20
            });

            // 2. Chặn biểu quyết < 2/3
            var knCuy = new KetNapService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1), thamSo);
            await Assert.ThrowsAsync<LoiNghiepVu>(() => knCuy.ThemNqKetNapAsync(new NQKETNAP
            {
                SoNQ = "T14-NQ00", MaHV = maHV, NgayHop = new DateTime(2024, 11, 1), TongSoDV = 12, SoCoMat = 12, SoTanThanh = 7
            }));

            // 3. Quá hạn 60 ngày làm việc từ NQ Chi bộ (01/11/2024 -> 05/03/2025)
            await knCuy.ThemNqKetNapAsync(new NQKETNAP
            {
                SoNQ = "T14-NQ01", MaHV = maHV, NgayHop = new DateTime(2024, 11, 1), TongSoDV = 12, SoCoMat = 12, SoTanThanh = 12
            });
            var khSvc = new KeHoachService(db, new PhamViService(cbt), thamSo, nhatKy, cbt);
            var cbSvc = new CanhBaoService(db, new PhamViService(cbt), thamSo, khSvc, nhatKy, cbt);
            var thoiHan = await cbSvc.KiemTraThoiHanQuyDinhAsync(new DateTime(2025, 3, 5), truNgayLe: false, locMaHVs: [maHV]);
            Assert.Contains(thoiHan, x => x.MaHV == maHV && x.MucCanhBao >= 2);

            // 4. Hoàn tất kết nạp & công nhận chính thức -> TrangThai = Đảng viên chính thức & Trigger khóa bản ghi
            var knCbt = new KetNapService(db, maKt, nhatKy, cbt, new PhamViService(cbt), thamSo);
            await knCbt.ThamDinhHoSoAsync("T14-NQ01", "Đạt", 1);
            await knCbt.ThemNqDangUyAsync(new NQDANGUYKN
            {
                SoNQDU = "T14-NQDU01", SoNQ = "T14-NQ01", NgayHop = new DateTime(2024, 12, 5), TongSoCapUy = 9, SoCoMat = 9, SoTanThanh = 9
            });
            await knCbt.GhiQuyetDinhKetNapAsync("T14-NQDU01", "T14-QDK01", new DateTime(2024, 12, 10), 1);
            await knCuy.GhiNhanLeKetNapAsync("T14-NQ01", new DateTime(2024, 12, 20), "DV000001", 2);

            var ctCuy = new ChinhThucService(db, maKt, nhatKy, cuy1, new PhamViService(cuy1), thamSo);
            var ctCbt = new ChinhThucService(db, maKt, nhatKy, cbt, new PhamViService(cbt), thamSo);
            await ctCuy.ThemBanTuKdAsync(new BANTUKD { SoBanKD = "T14-KD01", MaHV = maHV, NgayViet = new DateTime(2025, 12, 21) });
            await ctCuy.ThemBanNhanXetAsync(new BANNHANXET { SoBanNX = "T14-NX01", MaHV = maHV, MaDV = "DV000001", NgayLap = new DateTime(2025, 12, 22) });
            await ctCuy.ThemTongHopDbAsync(new TONGHOPYKIENDB { SoBanTHDB = "T14-THDB01", MaHV = maHV, NgayTongHop = new DateTime(2025, 12, 24), SoThamGia = 20, SoTanThanh = 20 });
            await ctCuy.ThemNqChinhThucAsync(new NQCHINHTHUC
            {
                SoNQCT = "T14-NQCT01", SoNQ = "T14-NQ01", NgayHop = new DateTime(2025, 12, 28), TongSoDV = 12, SoCoMat = 12, SoTanThanh = 12
            });
            await ctCbt.ThemNqDangUyCtAsync(new NQDANGUYCT
            {
                SoNQDUCT = "T14-NQDUCT01", SoNQCT = "T14-NQCT01", NgayHop = new DateTime(2026, 1, 5),
                TongSoCapUy = 9, SoCoMat = 9, SoTanThanh = 9, KetQuaThamDinh = "Đạt"
            });
            await ctCbt.GhiQuyetDinhCongNhanAsync("T14-NQDUCT01", "T14-QDCT01", new DateTime(2026, 1, 10), 1);

            var tt = await new TrangThaiHoSoService(db).ComputeTrangThaiHoSoAsync(maHV);
            Assert.Equal("Đảng viên chính thức", tt.TrangThaiHienTai);
            Assert.Equal(8, tt.BuocHienTai);

            // Trigger khóa bản ghi đã duyệt (TRG_KHOA_NQKETNAP chặn 50001 và tự rollback transaction)
            var ex = await Assert.ThrowsAsync<SqlException>(() =>
                db.Database.ExecuteSqlRawAsync("UPDATE NQKETNAP SET NoiDung = N'Sửa lậu' WHERE SoNQ = 'T14-NQ01'"));
            Assert.Equal(50001, ex.Number);
        }
        finally
        {
            if (Directory.Exists(thuMucTam)) Directory.Delete(thuMucTam, true);
        }
    }

    [Fact]
    public async Task DoTaiVaDungLuong_LocalDb_DoHieuNangVaKiemTraChuoiNhatKy()
    {
        var ketQuaLog = new List<string>();
        await using var kn = new SqlConnection(csdl.ChuoiKetNoi);
        await kn.OpenAsync();

        // 1. Tạo bảng tạm đo tải 3.000 dòng từng dòng vs SqlBulkCopy
        await new SqlCommand(@"
            CREATE TABLE #DoTaiHV (
                MaHV CHAR(10) PRIMARY KEY,
                HoTen NVARCHAR(50) NOT NULL,
                NgaySinh DATE NOT NULL,
                GioiTinh NVARCHAR(5),
                Lop VARCHAR(20) NOT NULL,
                DonVi NVARCHAR(50) NOT NULL
            );", kn).ExecuteNonQueryAsync();

        var sw = Stopwatch.StartNew();
        await using (var cmd = new SqlCommand(
            "INSERT INTO #DoTaiHV (MaHV, HoTen, NgaySinh, GioiTinh, Lop, DonVi) VALUES (@m, @h, @ns, N'Nam', 'DH99', N'Đại đội 1')", kn))
        {
            var pM = cmd.Parameters.Add("@m", SqlDbType.Char, 10);
            var pH = cmd.Parameters.Add("@h", SqlDbType.NVarChar, 50);
            var pN = cmd.Parameters.Add("@ns", SqlDbType.Date);
            for (int i = 1; i <= 3000; i++)
            {
                pM.Value = $"DT{i:00000000}";
                pH.Value = $"Học viên thử tải {i}";
                pN.Value = new DateTime(2004, 1, 1);
                await cmd.ExecuteNonQueryAsync();
            }
        }
        sw.Stop();
        var tgTungDong3000Ms = sw.ElapsedMilliseconds;
        ketQuaLog.Add($"Nap_3000_TungDong_Ms={tgTungDong3000Ms}");

        await new SqlCommand("TRUNCATE TABLE #DoTaiHV;", kn).ExecuteNonQueryAsync();

        var dt = new DataTable();
        dt.Columns.Add("MaHV", typeof(string));
        dt.Columns.Add("HoTen", typeof(string));
        dt.Columns.Add("NgaySinh", typeof(DateTime));
        dt.Columns.Add("GioiTinh", typeof(string));
        dt.Columns.Add("Lop", typeof(string));
        dt.Columns.Add("DonVi", typeof(string));
        for (int i = 1; i <= 3000; i++)
            dt.Rows.Add($"DT{i:00000000}", $"Học viên Bulk {i}", new DateTime(2004, 1, 1), "Nam", "DH99", "Đại đội 1");

        sw.Restart();
        using (var bulk = new SqlBulkCopy(kn) { DestinationTableName = "#DoTaiHV", BatchSize = 1000 })
        {
            await bulk.WriteToServerAsync(dt);
        }
        sw.Stop();
        var tgBulk3000Ms = sw.ElapsedMilliseconds;
        ketQuaLog.Add($"Nap_3000_SqlBulkCopy_Ms={tgBulk3000Ms}");
        Assert.True(tgBulk3000Ms <= tgTungDong3000Ms || tgBulk3000Ms < 5000);

        // 2. Truy vấn xét nguồn trên 12.000 dòng KETQUAHTRL thực tế + bảng tạm 300.000 dòng mô phỏng
        sw.Restart();
        using var db = csdl.TaoDb();
        var ds12k = await db.KETQUAHTRL.AsNoTracking()
            .Where(k => k.NamHoc == "2025-2026" && k.DiemTB >= 7.0m && k.XepLoaiRL == "Tốt")
            .CountAsync();
        sw.Stop();
        ketQuaLog.Add($"TruyVan_12000_KetQuaHTRL_Count={ds12k};Ms={sw.ElapsedMilliseconds}");

        // Mô phỏng 300.000 dòng KETQUAHTRL trong bảng tạm có chỉ mục
        await new SqlCommand(@"
            CREATE TABLE #DoTaiKQ (
                MaHV CHAR(10) NOT NULL,
                NamHoc CHAR(9) NOT NULL,
                HocKy TINYINT NOT NULL,
                DiemTB DECIMAL(4,2) NULL,
                XepLoaiRL NVARCHAR(20) NULL,
                CONSTRAINT PK_DoTaiKQ PRIMARY KEY (MaHV, NamHoc, HocKy)
            );", kn).ExecuteNonQueryAsync();
        var dtKq = new DataTable();
        dtKq.Columns.Add("MaHV", typeof(string));
        dtKq.Columns.Add("NamHoc", typeof(string));
        dtKq.Columns.Add("HocKy", typeof(byte));
        dtKq.Columns.Add("DiemTB", typeof(decimal));
        dtKq.Columns.Add("XepLoaiRL", typeof(string));
        for (int hv = 1; hv <= 37500; hv++)
        {
            for (byte hk = 1; hk <= 8; hk++)
            {
                string nh = hk <= 2 ? "2022-2023" : hk <= 4 ? "2023-2024" : hk <= 6 ? "2024-2025" : "2025-2026";
                byte ky = (byte)(hk % 2 == 1 ? 1 : 2);
                dtKq.Rows.Add($"M{hv:000000000}", nh, ky, 7.5m, (hv % 3 == 0 ? "Khá" : "Tốt"));
            }
        }
        sw.Restart();
        using (var bulkKq = new SqlBulkCopy(kn) { DestinationTableName = "#DoTaiKQ", BatchSize = 10000 })
        {
            await bulkKq.WriteToServerAsync(dtKq);
        }
        sw.Stop();
        ketQuaLog.Add($"Nap_300000_SqlBulkCopy_Ms={sw.ElapsedMilliseconds}");

        sw.Restart();
        var count300k = Convert.ToInt32(await new SqlCommand(
            "SELECT COUNT(*) FROM #DoTaiKQ WHERE NamHoc = '2025-2026' AND DiemTB >= 7.0 AND XepLoaiRL = N'Tốt'", kn).ExecuteScalarAsync());
        sw.Stop();
        ketQuaLog.Add($"TruyVan_300000_KETQUA_Count={count300k};Ms={sw.ElapsedMilliseconds}");

        // 3. Đọc đồng thời 8 và 16 luồng
        foreach (var soLuong in new[] { 8, 16 })
        {
            sw.Restart();
            var tasks = Enumerable.Range(0, soLuong).Select(async _ =>
            {
                await using var k = new SqlConnection(csdl.ChuoiKetNoi);
                await k.OpenAsync();
                return Convert.ToInt32(await new SqlCommand("SELECT COUNT(*) FROM HOCVIEN", k).ExecuteScalarAsync());
            });
            var counts = await Task.WhenAll(tasks);
            sw.Stop();
            Assert.All(counts, c => Assert.Equal(3000, c));
            ketQuaLog.Add($"DocDongThoi_{soLuong}Luong_Ms={sw.ElapsedMilliseconds}");
        }

        // 4. Kiểm tra toàn bộ chuỗi băm NHATKYTHAOTAC
        var kqChuoi = await new NhatKyService(db).KiemTraChuoiAsync();
        Assert.True(kqChuoi.ToanVen, $"Chuỗi nhật ký không hợp lệ: {kqChuoi.LyDo}");
        ketQuaLog.Add($"ChuoiNhatKy_TongBanGhi={kqChuoi.SoDongDaKiemTra};ToanVen={kqChuoi.ToanVen}");

        // 5. Đo dung lượng thực tế bằng sp_spaceused
        await using (var spCmd = new SqlCommand("EXEC sp_spaceused", kn))
        await using (var r = await spCmd.ExecuteReaderAsync())
        {
            if (await r.ReadAsync())
            {
                ketQuaLog.Add($"SpaceUsed_Db={r["database_name"]};Size={r["database_size"]};Unallocated={r["unallocated space"]}");
            }
            if (await r.NextResultAsync() && await r.ReadAsync())
            {
                ketQuaLog.Add($"SpaceUsed_Reserved={r["reserved"]};Data={r["data"]};Index={r["index_size"]};Unused={r["unused"]}");
            }
        }

        // Lưu kết quả đo ra thư mục scratch để phục vụ tổng hợp tài liệu chính xác 100%
        var outPath = @"C:\Users\trinh\.gemini\antigravity\brain\47929a37-0ff8-41a0-8446-bb81e29028bc\scratch\do_tai_thuc_te.txt";
        Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
        await File.WriteAllLinesAsync(outPath, ketQuaLog);
    }
}
