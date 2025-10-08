using System;
using System.Configuration.Install;
using System.Diagnostics;
using System.IO;
using System.ServiceProcess;
using System.Threading;

// --- Service Definition ---

/// <summary>
/// A C# Windows Service that wraps and manages the execution of a PowerShell script.
/// </summary>
public class PowerShellService : ServiceBase
{
    // --- Configuration: UPDATE THESE PATHS to match your system ---
    private const string SERVICE_ID = "PowerShellServiceWrapper";
    private const string PowerShellExePath = @"C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe";
    
    // NEW: Define the script file name
    private const string SCRIPT_FILENAME = "jobhandler.ps1";
    
    // NEW: Dynamically determine the script path relative to the executable's directory.
    // AppDomain.CurrentDomain.BaseDirectory points to the folder where the EXE resides.
    private static readonly string ScriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, SCRIPT_FILENAME);
    // --- End Configuration ---
    
    // Arguments to pass to powershell.exe:
    private readonly string PowerShellArguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{ScriptPath}\"";

    // Used to track the launched PowerShell process
    private Process _powerShellProcess;

    public PowerShellService()
    {
        // 1. Assign the inherited ServiceName property using the local constant ID.
        base.ServiceName = SERVICE_ID;
        this.CanStop = true;
        this.CanHandlePowerEvent = false;
        this.CanShutdown = true;
    }

    /// <summary>
    /// This method is called when the service is started.
    /// It launches the PowerShell script in a separate process.
    /// </summary>
    protected override void OnStart(string[] args)
    {
        try
        {
            // Use the inherited ServiceName property (or base.ServiceName) here
            EventLog.WriteEntry(base.ServiceName, "Service starting. Launching PowerShell script.", EventLogEntryType.Information);
            
            // Check if the script file exists before attempting to run it
            if (!File.Exists(ScriptPath))
            {
                string errorMessage = $"Script file not found at: {ScriptPath}. Service cannot start.";
                EventLog.WriteEntry(base.ServiceName, errorMessage, EventLogEntryType.Error);
                throw new FileNotFoundException(errorMessage);
            }

            // 1. CONFIGURE THE POWERSHELL EXECUTION
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = PowerShellExePath, // The executable to run
                Arguments = PowerShellArguments, // The arguments defining the script and execution policy
                UseShellExecute = false,        // Required for hiding the window
                CreateNoWindow = true,          // Hides the console window for service execution
                RedirectStandardOutput = false, 
                // Set the working directory to the script's directory (which is the EXE's directory)
                WorkingDirectory = Path.GetDirectoryName(ScriptPath)
            };

            // 2. START THE POWERSHELL PROCESS
            _powerShellProcess = Process.Start(startInfo);

            if (_powerShellProcess == null)
            {
                EventLog.WriteEntry(base.ServiceName, $"Failed to start PowerShell process: {_powerShellProcess}", EventLogEntryType.Error);
                this.Stop(); 
            }
            else
            {
                EventLog.WriteEntry(base.ServiceName, $"PowerShell process successfully launched (PID: {_powerShellProcess.Id}).", EventLogEntryType.Information);
            }
        }
        catch (Exception ex)
        {
            EventLog.WriteEntry(base.ServiceName, $"Error during OnStart: {ex.Message} {ex.StackTrace}", EventLogEntryType.Error);
        }
    }

    /// <summary>
    /// This method is called when the service is stopped.
    /// It ensures the launched PowerShell process is terminated gracefully.
    /// </summary>
    protected override void OnStop()
    {
        EventLog.WriteEntry(base.ServiceName, "Service stopping. Terminating PowerShell script.", EventLogEntryType.Information);

        try
        {
            if (_powerShellProcess != null && !_powerShellProcess.HasExited)
            {
                // Forcefully terminating the PowerShell process
                _powerShellProcess.Kill(); 
                _powerShellProcess.WaitForExit(5000); // Wait up to 5 seconds for confirmation
                
                EventLog.WriteEntry(base.ServiceName, $"PowerShell process (PID: {_powerShellProcess.Id}) terminated.", EventLogEntryType.Information);
            }
        }
        catch (Exception ex)
        {
            EventLog.WriteEntry(base.ServiceName, $"Error during OnStop/Process Kill: {ex.Message}", EventLogEntryType.Warning);
        }
    }

    // --- Main Entry Point ---

    static void Main()
    {
        // Run the service
        ServiceBase.Run(new PowerShellService());
    }
}

// --- Installer Class (REQUIRED for Installation) ---

/// <summary>
/// Installer class used by installutil.exe to register the service with Windows.
/// </summary>
[System.ComponentModel.RunInstaller(true)]
public class PowerShellServiceInstaller : Installer
{
    public PowerShellServiceInstaller()
    {
        // 1. Configure the Service Process (account under which the service runs)
        ServiceProcessInstaller serviceProcessInstaller = new ServiceProcessInstaller();
        // Use LocalSystem for high privileges, often necessary for system tasks.
        serviceProcessInstaller.Account = ServiceAccount.LocalSystem; 

        // 2. Configure the Service itself
        ServiceInstaller serviceInstaller = new ServiceInstaller();
        // The ServiceInstaller uses the literal name registered with Windows
        serviceInstaller.ServiceName = "PowerShellServiceWrapper";
        serviceInstaller.DisplayName = "PowerShell Service Wrapper";
        serviceInstaller.StartType = ServiceStartMode.Automatic; 

        Installers.Add(serviceProcessInstaller);
        Installers.Add(serviceInstaller);
    }
}
