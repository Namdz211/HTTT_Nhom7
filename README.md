# Hệ thống Quản lý hồ sơ phát triển Đảng – Nhóm 8

(README đầy đủ hoàn thiện ở bước 14.)

## Tạo CSDL

```powershell
powershell -ExecutionPolicy Bypass -File db	ao_csdl.ps1
```

## Tài khoản mẫu (dữ liệu giả lập)

Mật khẩu chung của các tài khoản mẫu: `Nhom8@2026` (chỉ dùng để demo, đổi ngay khi triển khai).

| Tên đăng nhập | Nhóm | Phạm vi |
|---|---|---|
| cbq01 / cbq02 | Cán bộ quản lý học viên | Đại đội 1 / Đại đội 2 |
| chiuy01 / chiuy02 | Chi ủy | Đại đội 1 / Đại đội 2 |
| cbt01 | Cán bộ tổ chức | Toàn Học viện |
| hocvien01 / hocvien02 | Học viên (HV000001 / HV000151) | Đại đội 1 / Đại đội 2 |
| quantri | Quản trị hệ thống | Toàn Học viện |
