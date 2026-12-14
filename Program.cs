using System;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;

namespace EacTempSpoofer
{
    class Program
    {
        static void Main(string[] args)
        {
            // Admin-Check
            if (!IsAdministrator())
            {
                Console.WriteLine("[!] Admin-Rechte erforderlich!");
                var psi = new ProcessStartInfo
                {
                    FileName = Process.GetCurrentProcess().MainModule.FileName,
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
                return;
            }

            Console.WriteLine("=== TEMPORÄRER EAC-SPOOFER ===");
            Console.WriteLine("1. Spoofen (Auto-Restore nach Neustart)");
            Console.WriteLine("2. Jetzt zurücksetzen");
            Console.WriteLine("3. Status prüfen");
            Console.Write("> ");

            var choice = Console.ReadLine();
            var spoofer = new EacTempSpoofer();

            switch (choice)
            {
                case "1":
                    spoofer.SpoofTemporary();
                    Console.WriteLine("\n[!] JETZT NEUSTARTEN!");
                    Console.WriteLine("[!] Nach dem Neustart wird alles automatisch zurückgesetzt!");
                    Console.WriteLine("[!] Du hast EINE Session zum Spielen!");
                    break;
                case "2":
                    RestoreNow();
                    break;
                case "3":
                    CheckStatus();
                    break;
            }
        }

        private static void RestoreNow()
        {
            var scriptPath = Path.Combine(Path.GetTempPath(), "eac_restore.bat");
            if (File.Exists(scriptPath))
            {
                var psi = new ProcessStartInfo
                {
                    FileName = scriptPath,
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
            }
            else
            {
                Console.WriteLine("[!] Kein Restore-Skript gefunden.");
            }
        }

        private static void CheckStatus()
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            var guid = key?.GetValue("MachineGuid")?.ToString();

            Console.WriteLine($"MachineGuid: {guid}");
            Console.WriteLine("Prüfe auf Restore-Task...");

            var psi = new ProcessStartInfo
            {
                FileName = "schtasks.exe",
                Arguments = "/query /tn \"EacTempRestore\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            };
            var process = Process.Start(psi);
            var output = process?.StandardOutput.ReadToEnd();

            Console.WriteLine(output?.Contains("EacTempRestore") == true ?
                "[+] Restore-Task aktiv" : "[-] Kein Restore-Task");
        }

        private static bool IsAdministrator()
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
    }
}
