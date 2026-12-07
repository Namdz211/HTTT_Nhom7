# Đo dung lượng lưu trữ thực tế (SQL Server LocalDB)

Số liệu dưới đây được đo trực tiếp bằng thủ tục hệ thống `EXEC sp_spaceused` trên CSDL kiểm thử `QLHoSoPhatTrienDang_Test` (cùng cấu trúc và dữ liệu nền với `QLHoSoPhatTrienDang`: 3.000 học viên, 400 đảng viên, 12.000 dòng `KETQUAHTRL`, 5 nhóm người dùng và 44 quyền) ngày 07/12/2026.

## 1. Kết quả `EXEC sp_spaceused` thực tế

| Chỉ số | Giá trị đo được | Quy đổi gần đúng |
|---|---|---|
| `database_name` | `QLHoSoPhatTrienDang_Test` | CSDL đầy đủ 35 bảng (`schema.sql` + `bosung.sql` + `seed.sql`) |
| `database_size` | **144.00 MB** | Đã cấp phát tệp `.mdf` + `.ldf` |
| `unallocated space` | **64.15 MB** | Không gian trống còn lại trong tệp dữ liệu |
| `reserved` | **8.040 KB** | ~**7,85 MB** (tổng không gian đã dành cho đối tượng bảng/chỉ mục) |
| `data` | **2.800 KB** | ~**2,73 MB** dữ liệu thuần của các bảng |
| `index_size` | **2.320 KB** | ~**2,27 MB** cho các khóa chính, khóa ngoại và chỉ mục |
| `unused` | **2.920 KB** | ~**2,85 MB** trang cấp phát sẵn chưa dùng hết |

## 2. Đối chiếu với ước tính mục 3.4 báo cáo

1. **Dữ liệu có cấu trúc:** Với quy mô mẫu chuẩn 3.000 học viên và 12.000 bản ghi kết quả học tập – rèn luyện, phần dữ liệu thuần chỉ chiếm **2.800 KB (~2,73 MB)** (cộng chỉ mục ~**5,00 MB**). Như vậy dung lượng lưu trữ cơ bản hoàn toàn nhẹ, ngay cả khi mở rộng gấp 10 lần qua nhiều khóa học (~50 MB dữ liệu + chỉ mục), nằm rất xa giới hạn 10 GB của SQL Server Express/LocalDB.
2. **Tệp đính kèm quét (hồ sơ PDF/ảnh):** Hệ thống lưu tệp quét bên ngoài `wwwroot` (`BaoMat:ThuMucTepQuet`) và chỉ lưu đường dẫn tham chiếu trong CSDL, tránh làm phình tệp `.mdf` và giữ bản sao lưu `.bak` gọn nhẹ.
3. **Lưu ý vận hành sao lưu:** Trên SQL Server Express / LocalDB, lệnh `BACKUP DATABASE` chuẩn không hỗ trợ tùy chọn `WITH ENCRYPTION` (yêu cầu bản Enterprise/Standard hoặc TDE); do đó bản sao lưu cần kết hợp đặt trên phân vùng lưu trữ có mã hóa mức hệ điều hành (BitLocker/EFS) hoặc triển khai trên SQL Server Standard/Enterprise khi đưa vào vận hành chính thức.
