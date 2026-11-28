$ErrorActionPreference = 'Stop'

# Chỉ còn cần mật khẩu MySQL: web đăng nhập bằng cookie phiên nên không còn JWT key.
$mysqlPassword = Read-Host 'MySQL root password' -AsSecureString

$mysqlPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($mysqlPassword)
try {
    $env:ConnectionStrings__Default = "Server=127.0.0.1;Port=3306;Database=game_asm1;User=root;Password=$([Runtime.InteropServices.Marshal]::PtrToStringBSTR($mysqlPointer));"

    dotnet run --project $PSScriptRoot\GameApi.csproj
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
finally {
    Remove-Item Env:ConnectionStrings__Default -ErrorAction SilentlyContinue
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($mysqlPointer)
    $mysqlPassword.Dispose()
}
