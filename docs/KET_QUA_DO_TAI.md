# Kết quả đo tải thực tế (SQL Server LocalDB)

Tài liệu ghi nhận số liệu đo hiệu năng thực tế của hệ thống **Quản lý hồ sơ phát triển Đảng – Nhóm 8** chạy trên `(localdb)\MSSQLLocalDB` trong bài kiểm thử tự động [DoTaiVaDungLuongTests.cs](../tests/QuanLyHoSoPhatTrienDang.Tests/Buoc14/DoTaiVaDungLuongTests.cs) (chạy trên CSDL `QLHoSoPhatTrienDang_Test`, ngày 07/12/2026).

## 1. Bảng số liệu đo được trên SQL Server LocalDB

| Hạng mục đo | Quy mô dữ liệu | Thời gian / Kết quả thực tế | Ghi chú kỹ thuật |
|---|---|---|---|
| Nạp từng dòng (`INSERT` có tham số ADO.NET) | 3.000 dòng (`#DoTaiHV`) | **820 ms** | ~3.658 dòng/giây |
| Nạp theo lô (`SqlBulkCopy`, `BatchSize = 1000`) | 3.000 dòng (`#DoTaiHV`) | **213 ms** | Nhanh hơn **3,85 lần** so với nạp từng dòng |
| Truy vấn xét nguồn trên bảng thật (`KETQUAHTRL`) | 12.000 dòng (khớp 2.004 dòng) | **1.398 ms** | EF Core `AsNoTracking` + khởi tạo cây biểu thức truy vấn lần đầu |
| Nạp hàng loạt bảng kết quả mô phỏng (`SqlBulkCopy`, `BatchSize = 10000`) | 300.000 dòng (`#DoTaiKQ`, có PK) | **1.004 ms** | Mô phỏng dữ liệu tích lũy nhiều khóa học |
| Truy vấn lọc xét nguồn trên bảng lớn (`#DoTaiKQ`) | 300.000 dòng (khớp 50.000 dòng) | **1.567 ms** | Lọc `NamHoc = '2025-2026'`, `DiemTB >= 7.0`, `XepLoaiRL = N'Tốt'` |
| Đọc đồng thời 8 luồng (`SELECT COUNT(*) FROM HOCVIEN`) | 8 kết nối song song × 3.000 HV | **21 ms** | Toàn bộ 8 luồng trả đúng 3.000 bản ghi |
| Đọc đồng thời 16 luồng (`SELECT COUNT(*) FROM HOCVIEN`) | 16 kết nối song song × 3.000 HV | **11 ms** | Hưởng lợi connection pooling đã mở ở lượt 8 luồng |
| Kiểm tra chuỗi băm toàn vẹn `NHATKYTHAOTAC` | CSDL kiểm thử sạch (`0` dòng nền) | **Toàn vẹn = True** | Chuỗi SHA-256 được kiểm chứng chi tiết thêm ở `NhatKyChuoiBamTests` |

## 2. Đối chiếu với mục 10.2 báo cáo (mô hình SQLite tham chiếu)

1. **Tải dữ liệu danh mục & rèn luyện theo lô:** Trong ứng dụng web thực tế, chức năng nhập CSV (`NhapLoCsvService`) xử lý từng lô với kiểm tra hợp lệ từng dòng; ở mức truy cập dữ liệu SQL Server LocalDB, `SqlBulkCopy` đạt **213 ms / 3.000 bản ghi** và **1.004 ms / 300.000 bản ghi**, khắc phục hoàn toàn điểm nghẽn ghi từng giao dịch đơn lẻ (vốn thường gây khóa tệp `SQLITE_BUSY` trên SQLite khi nhiều thao tác ghi đan xen).
2. **Truy vấn đồng thời (8–16 người dùng / tiến trình):** SQL Server LocalDB hỗ trợ khóa mức dòng (row-level locking) và MVCC (`READ COMMITTED` / kết nối pool), cho thời gian hoàn thành **11–21 ms** cho 8–16 kết nối song song mà không xảy ra xung đột khóa đọc.
3. **Truy vấn rà soát quy mô lớn (300.000 bản ghi):** Hoàn thành trong **1,567 giây** trên máy trạm phát triển, đáp ứng tốt ngưỡng phản hồi nghiệp vụ dưới 3 giây cho tác vụ tổng hợp nguồn toàn Học viện.
