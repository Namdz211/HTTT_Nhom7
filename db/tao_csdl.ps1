<#
  tao_csdl.ps1 – Tạo lại CSDL QLHoSoPhatTrienDang từ đầu (chạy lại được nhiều lần).
  Thứ tự: DROP -> CREATE -> schema.sql -> bosung.sql -> trigger.sql -> seed.sql [-> seed_ra_quyet_dinh.sql]
  Cách chạy (PowerShell, tại thư mục gốc dự án):
      powershell -ExecutionPolicy Bypass -File db\tao_csdl.ps1
      powershell -ExecutionPolicy Bypass -File db\tao_csdl.ps1 -Database QLHoSoPhatTrienDang_Test
  Sau đó tạo dữ liệu mẫu có mã hóa:  dotnet run --project src\QuanLyHoSoPhatTrienDang -- du-lieu-mau
#>
param(
  [string]$Server = "(localdb)\MSSQLLocalDB",
  [string]$Database = "QLHoSoPhatTrienDang",
  [switch]$KhongSeed
)
$ErrorActionPreference = "Stop"
$thuMuc = $PSScriptRoot

function Invoke-Sql([string]$db, [string]$tep, [string]$cauLenh) {
  # -I: bật QUOTED_IDENTIFIER (cần cho cột tính PERSISTED); -f 65001: đọc tệp UTF-8; -b: dừng khi lỗi
  if ($tep) {
    Write-Host "  -> $tep"
    & sqlcmd -S $Server -d $db -I -b -f 65001 -i (Join-Path $thuMuc $tep)
  } else {
    & sqlcmd -S $Server -d $db -I -b -Q $cauLenh
  }
  if ($LASTEXITCODE -ne 0) { throw "Lỗi khi chạy: $tep $cauLenh" }
}

& sqllocaldb start MSSQLLocalDB | Out-Null
Write-Host "Xóa và tạo lại CSDL $Database trên $Server"
Invoke-Sql "master" $null "IF DB_ID('$Database') IS NOT NULL BEGIN ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$Database]; END"
# Collation tiếng Việt để sắp xếp họ tên đúng
Invoke-Sql "master" $null "CREATE DATABASE [$Database] COLLATE Vietnamese_100_CI_AS"

$tep = @("schema.sql", "bosung.sql", "trigger.sql")
if (-not $KhongSeed) {
  $tep += "seed.sql"
  if (Test-Path (Join-Path $thuMuc "seed_ra_quyet_dinh.sql")) { $tep += "seed_ra_quyet_dinh.sql" }
}
foreach ($t in $tep) { Invoke-Sql $Database $t $null }

Write-Host "Kiểm tra số bảng:"
& sqlcmd -S $Server -d $Database -h -1 -Q "SET NOCOUNT ON; SELECT COUNT(*) AS SoBang FROM sys.tables"
Write-Host "Xong."
