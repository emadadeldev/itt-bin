$ittPath = "C:\ProgramData\itt"
$installerPath = "$env:TEMP\ITT.Package.Manager.msi"

# Create directory if not exist
if (-not (Test-Path $ittPath)) { New-Item -ItemType Directory -Path $ittPath -Force | Out-Null }

# Download ITT Packge manager 
Invoke-WebRequest "https://github.com/emadadeldev/itt-bin/releases/latest/download/ITT.Package.Manager.msi" -OutFile $installerPath

# Start install ITT Packge manager 
$process = Start-Process msiexec.exe -ArgumentList "/i `"$installerPath`" /q" -NoNewWindow -Wait -PassThru

# Remove msi file after installation
if ($process.ExitCode -eq 0) {Remove-Item $installerPath -Force}

# Get the current machine-level Path
$envPath = [Environment]::GetEnvironmentVariable("Path", [EnvironmentVariableTarget]::Machine)

# Check if the path already exists
if (-not $envPath.Split(';').Contains($ittPath)) {
    # Add to machine-level Path
    $newPath = "$envPath;$ittPath"
    [Environment]::SetEnvironmentVariable("Path", $newPath, [EnvironmentVariableTarget]::Machine)
    #Write-Output "Path added to machine-level Path."

    # Also add to current session's Path so it's immediately available
    if (-not $env:Path.Split(';').Contains($ittPath)) {
        $env:Path += ";$ittPath"
        #Write-Output "Path added to current session Path."
    }
} else {
    #Write-Output "Path already exists in machine-level Path."
}
