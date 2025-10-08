# SimpleForeverLoop.ps1
# This script runs continuously, logging its execution to a file every 10 seconds.
# This structure is ideal for being managed by a Windows Service wrapper.

$LogFile = "C:\ServiceLogs\SimpleForeverLog.txt"

# 1. Ensure the log directory exists before attempting to write to the file.
try {
    $logDirectory = Split-Path $LogFile
    if (-not (Test-Path $logDirectory)) {
        New-Item -Path $logDirectory -ItemType Directory -Force | Out-Null
    }
}
catch {
    Write-Error "Failed to create log directory: $_"
    # Exit if we can't create the log location, as the loop won't be able to log.
    exit 1
}

# Initial log entry
$initMessage = "--- Script started at $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') ---"
$initMessage | Out-File $LogFile -Append

$counter = 0

# 2. The core infinite loop
while ($true) {
    $counter++
    $timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    
    $message = "[$timestamp] Heartbeat # $counter : Task check complete."
    
    # Write the log message to the file
    $message | Out-File $LogFile -Append
    
    # 3. CRITICAL: Pause execution to avoid high CPU usage.
    # We sleep for 10 seconds. Adjust this value based on how often your task needs to run.
    Start-Sleep -Seconds 10
}
