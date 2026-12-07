<#
  sinh_models.ps1 – Sinh lại Models/BangDuLieu.cs và Data/AppDbContext.Sinh.cs từ CSDL đang chạy
  (sau khi đổi bosung.sql). Cần Python 3.
  Chạy: powershell -ExecutionPolicy Bypass -File tools\sinh_models.ps1
#>
param([string]$Server = "(localdb)\MSSQLLocalDB", [string]$Database = "QLHoSoPhatTrienDang")
$ErrorActionPreference = "Stop"
$goc = Split-Path $PSScriptRoot -Parent
$tam = Join-Path $env:TEMP "qlhs_sinh"; New-Item -ItemType Directory -Force $tam | Out-Null
sqlcmd -S $Server -d $Database -h -1 -W -s "|" -f 65001 -o "$tam\cot.txt" -Q "SET NOCOUNT ON; SELECT t.name, c.name, ty.name, c.max_length, c.precision, c.scale, c.is_nullable, c.is_identity, c.is_computed, CASE WHEN ic.column_id IS NOT NULL THEN ic.key_ordinal ELSE 0 END FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id JOIN sys.types ty ON ty.user_type_id=c.user_type_id LEFT JOIN sys.indexes i ON i.object_id=t.object_id AND i.is_primary_key=1 LEFT JOIN sys.index_columns ic ON ic.object_id=t.object_id AND ic.index_id=i.index_id AND ic.column_id=c.column_id ORDER BY t.name, c.column_id"
sqlcmd -S $Server -d $Database -h -1 -W -s "|" -o "$tam\trg.txt" -Q "SET NOCOUNT ON; SELECT OBJECT_NAME(parent_id), name FROM sys.triggers WHERE parent_class=1 ORDER BY 1"
$env:PYTHONIOENCODING = "utf-8"
python (Join-Path $PSScriptRoot "sinh_models.py") $tam $goc
