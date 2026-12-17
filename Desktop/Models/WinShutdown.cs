using System;
using System.Diagnostics;
using System.Management;

namespace Desktop.Models;

public sealed class WinShutdown
{
    private const string ServiceProcessName = "SoapService";
    private const string PythonScriptName = "SocketServer.py";
    
    public void Exit()
    {
        KillProcessesByName(ServiceProcessName);
        KillPythonScript(PythonScriptName);
    }
    
    private static void KillProcessesByName(string processName)
    {
        try
        {
            foreach (var proc in Process.GetProcessesByName(processName))
            {
                using (proc)
                {
                    if (!proc.HasExited)
                    {
                        proc.Kill(entireProcessTree: true);
                        proc.WaitForExit(1500);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error al cerrar '{processName}': {ex.Message}");
        }
    }
    
    private static void KillPythonScript(string scriptName)
    {
        try
        {
            const string query =
                "SELECT ProcessId, Name, CommandLine FROM Win32_Process " +
                "WHERE Name = 'python.exe' OR Name = 'python3.exe'";
            
            using var searcher = new ManagementObjectSearcher(query);
            using var results = searcher.Get();
            
            foreach (ManagementObject obj in results)
            {
                using (obj)
                {
                    var commandLine = obj["CommandLine"]?.ToString();
                    if (string.IsNullOrWhiteSpace(commandLine))
                        continue;
                    
                    if (!commandLine.Contains(scriptName, StringComparison.OrdinalIgnoreCase))
                        continue;
                    
                    if (obj["ProcessId"] is not uint pid)
                        continue;
                    
                    try
                    {
                        using var proc = Process.GetProcessById((int)pid);
                        if (!proc.HasExited)
                        {
                            proc.Kill(entireProcessTree: true);
                            proc.WaitForExit(1500);
                        }
                    }
                    catch (ArgumentException) {}
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Error al cerrar PID {pid} ({scriptName}): {ex.Message}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error al consultar procesos de Python para '{scriptName}': {ex.Message}");
        }
    }
}