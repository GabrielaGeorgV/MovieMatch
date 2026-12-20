$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $oldPath = Join-Path $env:USERPROFILE 'MovieMatch-TestAdmin-V2.xml'
    $newPath = Join-Path $env:USERPROFILE 'MovieMatch-TestAdmin-V2-Updated.xml'
    $old = Import-Clixml -LiteralPath $oldPath
    if ($old.UserName -ne 'admin@example.test') { throw 'Unexpected administrator account.' }
    $db = New-Object System.Data.SqlClient.SqlConnection 'Server=(localdb)\MSSQLLocalDB;Database=MovieMatch_AutomatedTests_V2;Integrated Security=True;TrustServerCertificate=True'
    try {
        $db.Open()
        $cmd = $db.CreateCommand()
        $cmd.CommandText = "SELECT COUNT(*) FROM AspNetUsers u JOIN AspNetUserRoles ur ON u.Id=ur.UserId JOIN AspNetRoles r ON r.Id=ur.RoleId WHERE u.Email='admin@example.test' AND u.MustChangePassword=1 AND r.Name='Admin'"
        if ($cmd.ExecuteScalar() -ne 1) { throw 'Initial admin state not found in V2. No password change attempted.' }
    } finally { $db.Dispose() }
    if (-not (Test-Path -LiteralPath $newPath)) {
        $secret = ConvertTo-SecureString ('Qa9!' + [guid]::NewGuid().ToString('N')) -AsPlainText -Force
        $candidate = [pscredential]::new($old.UserName, $secret)
        $candidate | Export-Clixml -LiteralPath $newPath -NoClobber
    }
    $updated = Import-Clixml -LiteralPath $newPath
    if ($updated.UserName -ne $old.UserName) { throw 'Unexpected account in the new credential file.' }
    $env:MOVIEMATCH_FR06_PASSWORD = $old.GetNetworkCredential().Password
    $env:MOVIEMATCH_FR06_NEW = $updated.GetNetworkCredential().Password
    & .\node_modules\.bin\playwright.cmd test --config=playwright.fr06-change.config.js
} finally {
    Remove-Item Env:MOVIEMATCH_FR06_PASSWORD, Env:MOVIEMATCH_FR06_NEW -ErrorAction SilentlyContinue
    Pop-Location
}
