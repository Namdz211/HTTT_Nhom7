using Microsoft.EntityFrameworkCore;
using QuanLyHoSoPhatTrienDang.Data;
using QuanLyHoSoPhatTrienDang.Models;
using QuanLyHoSoPhatTrienDang.Services.BaoMat;

namespace QuanLyHoSoPhatTrienDang.Services;

/// <summary>
/// Mô đun 5 (Bước 6): Hồ sơ xin vào Đảng (1.5 Đơn xin, 1.6 Lý lịch mã hóa AES-GCM,
/// 1.7 Nghị quyết giới thiệu Đoàn, 1.8 Giấy giới thiệu).
/// </summary>
public class HoSoVaoDangService(
    AppDbContext db,
    MaKiemTraService maKiemTra,
    NhatKyService nhatKy,
    INguoiDungHienTai nguoiDung,
    PhamViService phamVi,
    ThamSoService thamSo,
    MaHoa maHoa,
    CheDuLieuService cheDuLieu)
    : GiaoDichServiceBase(db, maKiemTra, nhatKy, nguoiDung)
{
    // ---------- 1.5 ĐƠN XIN VÀO ĐẢNG ----------
    public async Task<List<(DONXIN Don, HOCVIEN Hv)>> DanhSachDonXinAsync(string? tuKhoa)
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        var q = from d in Db.DONXIN.AsNoTracking()
                join h in hvQuery on d.MaHV equals h.MaHV
                select new { d, h };
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var tk = tuKhoa.Trim();
            q = q.Where(x => x.d.SoDon.Contains(tk) || x.d.MaHV.Contains(tk) || x.h.HoTen.Contains(tk));
        }
        return (await q.OrderByDescending(x => x.d.NgayLamDon).ToListAsync())
            .Select(x => (x.d, x.h)).ToList();
    }

    public async Task<DONXIN> LayDonXinAsync(string soDon)
    {
        var d = await Db.DONXIN.AsNoTracking().FirstOrDefaultAsync(x => x.SoDon == soDon.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy đơn {soDon}.");
        await phamVi.KiemTraHocVienAsync(Db, d.MaHV);
        return d;
    }

    public async Task<string?> ThemDonXinAsync(DONXIN don)
    {
        don.SoDon = don.SoDon.Trim();
        don.MaHV = don.MaHV.Trim();
        var hv = await phamVi.KiemTraHocVienAsync(Db, don.MaHV);

        if (await Db.DONXIN.AnyAsync(d => d.SoDon == don.SoDon))
            throw new LoiNghiepVu($"Số đơn {don.SoDon} đã tồn tại.");

        var trongNguonDuyet = await (from ct in Db.CT_DSNGUON.AsNoTracking()
                                     join ds in Db.DSNGUON.AsNoTracking() on ct.SoDS equals ds.SoDS
                                     where ct.MaHV == don.MaHV && ds.TrangThaiDuyet == TrangThaiDuyet.DaDuyet
                                     select ds.SoDS).AnyAsync();
        if (!trongNguonDuyet)
            throw new LoiNghiepVu($"Học viên {don.MaHV} chưa có trong danh sách nguồn đã thông qua.");

        if (!await Db.GIAYCNBD.AsNoTracking().AnyAsync(g => g.MaHV == don.MaHV))
            throw new LoiNghiepVu($"Học viên {don.MaHV} chưa có Giấy chứng nhận bồi dưỡng nhận thức về Đảng (GIAYCNBD).");

        if (don.NgayTiepNhan.HasValue && don.NgayTiepNhan.Value < don.NgayLamDon)
            throw new LoiNghiepVu("Ngày tiếp nhận không được trước ngày làm đơn.");

        don.CoBanSaoCCCD ??= false;
        don.CoBanSaoKhaiSinh ??= false;
        don.CoPhieuTTDauVao ??= false;
        don.TrangThaiDuyet = TrangThaiDuyet.DaNhap;
        ChuanBiThem("DONXIN", don);

        Db.DONXIN.Add(don);

        string? canhBaoThieu = null;
        var thieu = new List<string>();
        if (don.CoBanSaoCCCD != true) thieu.Add("Bản sao CCCD");
        if (don.CoBanSaoKhaiSinh != true) thieu.Add("Bản sao khai sinh");
        if (don.CoPhieuTTDauVao != true) thieu.Add("Phiếu thẩm tra đầu vào");

        if (thieu.Count > 0)
        {
            canhBaoThieu = $"Yêu cầu bổ sung hồ sơ cho {hv.HoTen} ({don.MaHV}): thiếu {string.Join(", ", thieu)}.";
            Db.CANHBAO.Add(new CANHBAO
            {
                MaHV = don.MaHV,
                LoaiCB = "THIEU_HS",
                MucDo = 1,
                NoiDung = canhBaoThieu,
                NgayPhatSinh = DateTime.Now,
                TrangThai = 0
            });
        }

        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "DONXIN", don.SoDon, 'I', null, TomTatAnToan("DONXIN", don));
        return canhBaoThieu;
    }

    public async Task SuaDonXinAsync(DONXIN moi)
    {
        var cu = await Db.DONXIN.FirstOrDefaultAsync(x => x.SoDon == moi.SoDon.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy đơn {moi.SoDon}.");
        await phamVi.KiemTraHocVienAsync(Db, cu.MaHV);
        KiemTraCoTheSua(cu, moi.SoPhienBan);

        if (moi.NgayTiepNhan.HasValue && moi.NgayTiepNhan.Value < moi.NgayLamDon)
            throw new LoiNghiepVu("Ngày tiếp nhận không được trước ngày làm đơn.");

        var tomTatCu = TomTatAnToan("DONXIN", cu);
        cu.NgayLamDon = moi.NgayLamDon;
        cu.NhanThuc = moi.NhanThuc?.Trim();
        cu.NgayTiepNhan = moi.NgayTiepNhan;
        cu.CoBanSaoCCCD = moi.CoBanSaoCCCD ?? false;
        cu.CoBanSaoKhaiSinh = moi.CoBanSaoKhaiSinh ?? false;
        cu.CoPhieuTTDauVao = moi.CoPhieuTTDauVao ?? false;

        ChuanBiSua("DONXIN", cu, moi.SoPhienBan);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "DONXIN", cu.SoDon, 'U', tomTatCu, TomTatAnToan("DONXIN", cu));
    }

    public async Task DuyetDonXinAsync(string soDon, int soPhienBan)
    {
        var d = await Db.DONXIN.FirstOrDefaultAsync(x => x.SoDon == soDon.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy đơn {soDon}.");
        await phamVi.KiemTraHocVienAsync(Db, d.MaHV);
        KiemTraCoTheSua(d, soPhienBan);

        var cu = TomTatAnToan("DONXIN", d);
        ChuanBiDuyet("DONXIN", d, soPhienBan);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "DONXIN", d.SoDon, 'U', cu, TomTatAnToan("DONXIN", d));
    }

    // ---------- 1.6 LÝ LỊCH & THÂN NHÂN (MÃ HÓA AES-256-GCM) ----------
    public async Task<List<(LYLICH LyLich, HOCVIEN Hv)>> DanhSachLyLichAsync(string? tuKhoa)
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        var q = from l in Db.LYLICH.AsNoTracking()
                join h in hvQuery on l.MaHV equals h.MaHV
                select new { l, h };
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var tk = tuKhoa.Trim();
            q = q.Where(x => x.l.SoLyLich.Contains(tk) || x.l.MaHV.Contains(tk) || x.h.HoTen.Contains(tk));
        }
        return (await q.OrderByDescending(x => x.l.NgayKhai).ToListAsync())
            .Select(x => (x.l, x.h)).ToList();
    }

    public async Task LuuLyLichAsync(LyLichNhapViewModel vm, bool laSua)
    {
        var soLl = vm.SoLyLich.Trim();
        var maHv = vm.MaHV.Trim();
        await phamVi.KiemTraHocVienAsync(Db, maHv);

        if (string.IsNullOrWhiteSpace(vm.DanToc) || string.IsNullOrWhiteSpace(vm.QueQuan) || string.IsNullOrWhiteSpace(vm.NoiO))
            throw new LoiNghiepVu("Phải nhập đầy đủ Dân tộc, Quê quán và Nơi ở hiện nay.");

        var dsThanNhan = vm.ThanNhan
            .Where(t => !string.IsNullOrWhiteSpace(t.HoTenTN) && !string.IsNullOrWhiteSpace(t.QuanHe))
            .ToList();

        var cacDongCon = new List<CT_LYLICH>();
        byte stt = 1;
        foreach (var tn in dsThanNhan)
        {
            var maBanGhiCon = $"{soLl}#{stt}";
            cacDongCon.Add(new CT_LYLICH
            {
                SoLyLich = soLl,
                STT = stt,
                HoTenTN = tn.HoTenTN.Trim(),
                QuanHe = tn.QuanHe.Trim(),
                NamSinh = tn.NamSinh,
                QueQuanTN = tn.QueQuanTN?.Trim(),
                NoiO = MaHoaNeuCo(tn.NoiO, "CT_LYLICH", maBanGhiCon, "NoiO"),
                NgheNghiep = tn.NgheNghiep?.Trim(),
                DanTocTN = tn.DanTocTN?.Trim(),
                TonGiaoTN = MaHoaNeuCo(tn.TonGiaoTN, "CT_LYLICH", maBanGhiCon, "TonGiaoTN"),
                HoanCanhKT = tn.HoanCanhKT?.Trim(),
                LichSuChinhTri = MaHoaNeuCo(tn.LichSuChinhTri, "CT_LYLICH", maBanGhiCon, "LichSuChinhTri")
            });
            stt++;
        }

        var tuMoGd = Db.Database.CurrentTransaction == null;
        var gd = tuMoGd ? await Db.Database.BeginTransactionAsync() : null;
        try
        {
            if (!laSua)
            {
                if (await Db.LYLICH.AnyAsync(l => l.SoLyLich == soLl))
                    throw new LoiNghiepVu($"Số lý lịch {soLl} đã tồn tại.");

                var ll = new LYLICH
                {
                    SoLyLich = soLl,
                    MaHV = maHv,
                    NgayKhai = vm.NgayKhai,
                    DanToc = vm.DanToc?.Trim(),
                    TonGiao = MaHoaNeuCo(vm.TonGiao, "LYLICH", soLl, "TonGiao"),
                    QueQuan = vm.QueQuan?.Trim(),
                    NoiO = MaHoaNeuCo(vm.NoiO, "LYLICH", soLl, "NoiO"),
                    TrinhDoHocVan = vm.TrinhDoHocVan?.Trim(),
                    LichSuBanThan = MaHoaNeuCo(vm.LichSuBanThan, "LYLICH", soLl, "LichSuBanThan"),
                    TrangThaiDuyet = TrangThaiDuyet.DaNhap
                };
                ChuanBiThem("LYLICH", ll, cacDongCon);

                Db.LYLICH.Add(ll);
                await Db.SaveChangesAsync();
                if (cacDongCon.Count > 0)
                {
                    Db.CT_LYLICH.AddRange(cacDongCon);
                    await Db.SaveChangesAsync();
                }
                await NhatKy.GhiAsync(NguoiDung.MaND, "LYLICH", soLl, 'I', null, TomTatAnToan("LYLICH", ll));
            }
            else
            {
                var ll = await Db.LYLICH.FirstOrDefaultAsync(l => l.SoLyLich == soLl)
                    ?? throw new LoiNghiepVu($"Không tìm thấy lý lịch {soLl}.");
                KiemTraCoTheSua(ll, vm.SoPhienBan);

                var cu = TomTatAnToan("LYLICH", ll);
                ll.NgayKhai = vm.NgayKhai;
                ll.DanToc = vm.DanToc?.Trim();
                ll.TonGiao = MaHoaNeuCo(vm.TonGiao, "LYLICH", soLl, "TonGiao");
                ll.QueQuan = vm.QueQuan?.Trim();
                ll.NoiO = MaHoaNeuCo(vm.NoiO, "LYLICH", soLl, "NoiO");
                ll.TrinhDoHocVan = vm.TrinhDoHocVan?.Trim();
                ll.LichSuBanThan = MaHoaNeuCo(vm.LichSuBanThan, "LYLICH", soLl, "LichSuBanThan");

                var conCu = await Db.CT_LYLICH.Where(c => c.SoLyLich == soLl).ToListAsync();
                Db.CT_LYLICH.RemoveRange(conCu);
                await Db.SaveChangesAsync();

                if (cacDongCon.Count > 0)
                {
                    Db.CT_LYLICH.AddRange(cacDongCon);
                    await Db.SaveChangesAsync();
                }

                ChuanBiSua("LYLICH", ll, vm.SoPhienBan, cacDongCon);
                await Db.SaveChangesAsync();
                await NhatKy.GhiAsync(NguoiDung.MaND, "LYLICH", soLl, 'U', cu, TomTatAnToan("LYLICH", ll));
            }

            if (gd != null) await gd.CommitAsync();
        }
        finally
        {
            if (gd != null) await gd.DisposeAsync();
        }
    }

    public async Task<LyLichNhapViewModel> LayLyLichGiaiMaAsync(string soLyLich, bool ghiNhatKyXem = true)
    {
        var so = soLyLich.Trim();
        var ll = await Db.LYLICH.AsNoTracking().FirstOrDefaultAsync(l => l.SoLyLich == so)
            ?? throw new LoiNghiepVu($"Không tìm thấy lý lịch {soLyLich}.");
        var hv = await phamVi.KiemTraHocVienAsync(Db, ll.MaHV);

        var con = await Db.CT_LYLICH.AsNoTracking()
            .Where(c => c.SoLyLich == so)
            .OrderBy(c => c.STT)
            .ToListAsync();

        if (ghiNhatKyXem)
            await NhatKy.GhiAsync(NguoiDung.MaND, "LYLICH", so, 'V', null, "{\"XemLyLich\":true}");

        var thanNhan = con.Select(c => new CT_LYLICH
        {
            SoLyLich = c.SoLyLich,
            STT = c.STT,
            HoTenTN = c.HoTenTN,
            QuanHe = c.QuanHe,
            NamSinh = c.NamSinh,
            QueQuanTN = c.QueQuanTN,
            NoiO = GiaiMaNeuLaBanMa(c.NoiO, "CT_LYLICH", $"{so}#{c.STT}", "NoiO"),
            NgheNghiep = c.NgheNghiep,
            DanTocTN = c.DanTocTN,
            TonGiaoTN = GiaiMaNeuLaBanMa(c.TonGiaoTN, "CT_LYLICH", $"{so}#{c.STT}", "TonGiaoTN"),
            HoanCanhKT = c.HoanCanhKT,
            LichSuChinhTri = GiaiMaNeuLaBanMa(c.LichSuChinhTri, "CT_LYLICH", $"{so}#{c.STT}", "LichSuChinhTri")
        }).ToList();

        return new LyLichNhapViewModel
        {
            SoLyLich = ll.SoLyLich,
            MaHV = ll.MaHV,
            HoTenHV = hv.HoTen,
            DonViHV = hv.DonVi,
            NgayKhai = ll.NgayKhai,
            DanToc = ll.DanToc,
            TonGiao = GiaiMaNeuLaBanMa(ll.TonGiao, "LYLICH", so, "TonGiao"),
            QueQuan = ll.QueQuan,
            NoiO = GiaiMaNeuLaBanMa(ll.NoiO, "LYLICH", so, "NoiO"),
            TrinhDoHocVan = ll.TrinhDoHocVan,
            LichSuBanThan = GiaiMaNeuLaBanMa(ll.LichSuBanThan, "LYLICH", so, "LichSuBanThan"),
            KetLuanThamTra = cheDuLieu.ApDungCheKetLuan(ll.KetLuanThamTra, hv.DonVi),
            NgayThamTra = ll.NgayThamTra,
            SoPhienBan = ll.SoPhienBan,
            TrangThaiDuyet = ll.TrangThaiDuyet,
            ThanNhan = thanNhan
        };
    }

    public async Task DuyetLyLichAsync(string soLyLich, int soPhienBan)
    {
        var so = soLyLich.Trim();
        var ll = await Db.LYLICH.FirstOrDefaultAsync(l => l.SoLyLich == so)
            ?? throw new LoiNghiepVu($"Không tìm thấy lý lịch {soLyLich}.");
        await phamVi.KiemTraHocVienAsync(Db, ll.MaHV);
        KiemTraCoTheSua(ll, soPhienBan);

        var con = await Db.CT_LYLICH.AsNoTracking().Where(c => c.SoLyLich == so).ToListAsync();
        var cu = TomTatAnToan("LYLICH", ll);
        ChuanBiDuyet("LYLICH", ll, soPhienBan, con);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "LYLICH", so, 'U', cu, TomTatAnToan("LYLICH", ll));
    }

    // ---------- 1.7 NGHỊ QUYẾT GIỚI THIỆU ĐOÀN VIÊN ƯU TÚ ----------
    public async Task<List<(NQGIOITHIEUDOAN Nq, HOCVIEN Hv)>> DanhSachNqDoanAsync()
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        return (await (from n in Db.NQGIOITHIEUDOAN.AsNoTracking()
                       join h in hvQuery on n.MaHV equals h.MaHV
                       orderby n.NgayHop descending
                       select new { n, h }).ToListAsync())
            .Select(x => (x.n, x.h)).ToList();
    }

    public async Task ThemNqDoanAsync(NQGIOITHIEUDOAN nq)
    {
        nq.SoNQDoan = nq.SoNQDoan.Trim();
        nq.MaHV = nq.MaHV.Trim();
        await phamVi.KiemTraHocVienAsync(Db, nq.MaHV);

        if (await Db.NQGIOITHIEUDOAN.AnyAsync(x => x.SoNQDoan == nq.SoNQDoan))
            throw new LoiNghiepVu($"Số nghị quyết Đoàn {nq.SoNQDoan} đã tồn tại.");
        KiemTraBieuQuyetDoan(nq);

        nq.TrangThaiDuyet = TrangThaiDuyet.DaNhap;
        ChuanBiThem("NQGIOITHIEUDOAN", nq);
        Db.NQGIOITHIEUDOAN.Add(nq);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "NQGIOITHIEUDOAN", nq.SoNQDoan, 'I', null, TomTatAnToan("NQGIOITHIEUDOAN", nq));
    }

    public async Task DuyetNqDoanAsync(string soNQDoan, int soPhienBan)
    {
        var nq = await Db.NQGIOITHIEUDOAN.FirstOrDefaultAsync(x => x.SoNQDoan == soNQDoan.Trim())
            ?? throw new LoiNghiepVu($"Không tìm thấy nghị quyết {soNQDoan}.");
        await phamVi.KiemTraHocVienAsync(Db, nq.MaHV);
        KiemTraCoTheSua(nq, soPhienBan);

        var cu = TomTatAnToan("NQGIOITHIEUDOAN", nq);
        ChuanBiDuyet("NQGIOITHIEUDOAN", nq, soPhienBan);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "NQGIOITHIEUDOAN", nq.SoNQDoan, 'U', cu, TomTatAnToan("NQGIOITHIEUDOAN", nq));
    }

    // ---------- 1.8 GIẤY GIỚI THIỆU NGƯỜI VÀO ĐẢNG ----------
    public async Task<List<(GIAYGT Giay, HOCVIEN Hv, DANGVIEN Dv)>> DanhSachGiayGtAsync()
    {
        var hvQuery = phamVi.LocHocVien(Db.HOCVIEN.AsNoTracking());
        return (await (from g in Db.GIAYGT.AsNoTracking()
                       join h in hvQuery on g.MaHV equals h.MaHV
                       join d in Db.DANGVIEN.AsNoTracking() on g.MaDV equals d.MaDV
                       orderby g.NgayLap descending
                       select new { g, h, d }).ToListAsync())
            .Select(x => (x.g, x.h, x.d)).ToList();
    }

    public async Task ThemGiayGtAsync(GIAYGT gt)
    {
        gt.SoGiayGT = gt.SoGiayGT.Trim();
        gt.MaHV = gt.MaHV.Trim();
        gt.MaDV = gt.MaDV.Trim();
        await phamVi.KiemTraHocVienAsync(Db, gt.MaHV);

        if (await Db.GIAYGT.AnyAsync(x => x.SoGiayGT == gt.SoGiayGT))
            throw new LoiNghiepVu($"Số giấy giới thiệu {gt.SoGiayGT} đã tồn tại.");

        var dv = await Db.DANGVIEN.AsNoTracking().FirstOrDefaultAsync(d => d.MaDV == gt.MaDV)
            ?? throw new LoiNghiepVu($"Không tìm thấy đảng viên {gt.MaDV}.");
        phamVi.KiemTraDonVi(dv.ChiBo);

        if (dv.NgayChinhThuc == null)
            throw new LoiNghiepVu($"Đảng viên {dv.HoTen} ({dv.MaDV}) đang là đảng viên dự bị, không đủ tư cách giới thiệu người vào Đảng.");

        var soThang = thamSo.LayInt("SO_THANG_CUNG_HOC", 12);
        if (!gt.NgayCungHocTap.HasValue || gt.NgayCungHocTap.Value.Date > gt.NgayLap.Date.AddMonths(-soThang))
            throw new LoiNghiepVu($"Đảng viên giới thiệu phải cùng học tập, công tác ít nhất {soThang} tháng trước ngày lập giấy giới thiệu.");

        Db.GIAYGT.Add(gt);
        await Db.SaveChangesAsync();
        await NhatKy.GhiAsync(NguoiDung.MaND, "GIAYGT", gt.SoGiayGT, 'I', null, TomTatAnToan("GIAYGT", gt));
    }

    private static void KiemTraBieuQuyetDoan(NQGIOITHIEUDOAN nq)
    {
        if (nq.TongSoUyVien is null or <= 0)
            throw new LoiNghiepVu("Tổng số ủy viên BCH Đoàn phải lớn hơn 0.");
        if (nq.SoCoMat is null or < 0 || nq.SoCoMat > nq.TongSoUyVien)
            throw new LoiNghiepVu("Số ủy viên có mặt không hợp lệ.");
        if (nq.SoTanThanh is null or < 0 || nq.SoTanThanh > nq.SoCoMat)
            throw new LoiNghiepVu("Số ủy viên tán thành không hợp lệ.");
        if (nq.NgayTiepNhan.HasValue && nq.NgayTiepNhan.Value < nq.NgayHop)
            throw new LoiNghiepVu("Ngày tiếp nhận không được trước ngày họp BCH Đoàn.");
    }

    private string? MaHoaNeuCo(string? banRo, string bang, string khoa, string truong)
    {
        if (string.IsNullOrWhiteSpace(banRo)) return null;
        return maHoa.MaHoaChuoi(banRo.Trim(), MaHoa.Aad(bang, khoa, truong));
    }

    private string? GiaiMaNeuLaBanMa(string? giaTri, string bang, string khoa, string truong)
    {
        if (string.IsNullOrEmpty(giaTri)) return giaTri;
        return MaHoa.LaBanMa(giaTri) ? maHoa.GiaiMaChuoi(giaTri, MaHoa.Aad(bang, khoa, truong)) : giaTri;
    }
}
