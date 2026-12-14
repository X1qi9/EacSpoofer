using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;

namespace EacTempSpoofer
{
    public class EacTempSpoofer
    {
        private readonly Dictionary<string, object> _originalValues = new();
        private readonly string _snapshotPath = Path.Combine(
            Path.GetTempPath(), "eac_temp_snapshot.json");

        private static readonly string[] RegistryPaths =
        {
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion",
            @"HARDWARE\DESCRIPTION\System\BIOS",
            @"HARDWARE\DESCRIPTION\System\CentralProcessor\0",
            @"SYSTEM\HardwareConfig\Current",
            @"SYSTEM\CurrentControlSet\Control\SystemInformation",
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Setup"
        };

        public void SpoofTemporary()
        {
            Console.WriteLine("[*] Temporärer EAC-Spoofer gestartet");

            Console.WriteLine("[*] Sichere Originalwerte...");
            SnapshotAllValues();

            Console.WriteLine("[*] Spoofe Registry-Werte...");
            SpoofRegistryValues();

            Console.WriteLine("[*] Spoofe MAC-Adressen...");
            SpoofMacAddresses();

            Console.WriteLine("[*] Richte Auto-Restore ein...");
            SetupRestoreTask();

            Console.WriteLine("[+] SPOOF AKTIV - Neustart erforderlich!");
            Console.WriteLine("[+] Nach dem nächsten Neustart wird ALLES automatisch zurückgesetzt!");
        }

        private void SnapshotAllValues()
        {
            foreach (var path in RegistryPaths)
            {
                using var key = Registry.LocalMachine.OpenSubKey(path);
                if (key == null) continue;

                foreach (var valueName in key.GetValueNames())
                {
                    var fullPath = $"{path}\\{valueName}";
                    _originalValues[fullPath] = key.GetValue(valueName);
                }
            }

            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                _originalValues[$"MAC_{nic.Id}"] = nic.GetPhysicalAddress().ToString();
            }

            File.WriteAllText(_snapshotPath,
                System.Text.Json.JsonSerializer.Serialize(_originalValues));

            Console.WriteLine($"    [>] {_originalValues.Count} Werte gesichert");
        }

        private void SpoofRegistryValues()
        {
            var rng = new Random();

            SetValue(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion",
                "MachineGuid", Guid.NewGuid().ToString());

            SetValue(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion",
                "ProductId", $"{rng.Next(10000, 99999)}-{rng.Next(100, 999)}-{rng.Next(100000, 999999)}-{rng.Next(10000, 99999)}");

            SetValue(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion",
                "InstallDate", DateTimeOffset.UtcNow.ToUnixTimeSeconds() - rng.Next(86400, 864000));

            SetValue(@"HARDWARE\DESCRIPTION\System\BIOS",
                "SystemSerialNumber", GenerateSerial("SYS", rng));
            SetValue(@"HARDWARE\DESCRIPTION\System\BIOS",
                "BaseBoardSerialNumber", GenerateSerial("MB", rng));
            SetValue(@"HARDWARE\DESCRIPTION\System\BIOS",
                "BIOSVendor", RandomVendor(rng));

            SetValue(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0",
                "ProcessorNameString", $"Intel(R) Core(TM) i7-{rng.Next(7000, 13000)}K CPU @ {rng.Next(2, 5)}.{rng.Next(0, 9)}GHz");

            SetValue(@"SYSTEM\HardwareConfig\Current",
                "GUID", Guid.NewGuid().ToString("B").ToUpper());

            SetValue(@"SYSTEM\CurrentControlSet\Control\SystemInformation",
                "SystemManufacturer", RandomVendor(rng));
            SetValue(@"SYSTEM\CurrentControlSet\Control\SystemInformation",
                "SystemProductName", $"System Model {rng.Next(1000, 9999)}");

            SetValue(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Setup",
                "ProductId", $"{rng.Next(10000, 99999)}-{rng.Next(100, 999)}-{rng.Next(100000, 999999)}-{rng.Next(10000, 99999)}");
        }

        private void SpoofMacAddresses()
        {
            var rng = new Random();
            var adapterPath = @"SYSTEM\CurrentControlSet\Control\Class\{4D36E972-E325-11CE-BFC1-08002BE10318}";

            using var baseKey = Registry.LocalMachine.OpenSubKey(adapterPath, true);
            if (baseKey == null) return;

            for (int i = 0; i < 50; i++)
            {
                using var subKey = baseKey.OpenSubKey($"00{i:D2}", true);
                if (subKey == null) continue;

                var netCfgInstanceId = subKey.GetValue("NetCfgInstanceId") as string;
                if (string.IsNullOrEmpty(netCfgInstanceId)) continue;

                var mac = GenerateRandomMac(rng);
                subKey.SetValue("NetworkAddress", mac);
                Console.WriteLine($"    [>] MAC geändert: {mac}");
            }
        }

        private void SetupRestoreTask()
        {
            var restoreScript = $@"
@echo off
timeout /t 10 /nobreak > nul

REM Registry-Werte wiederherstellen
reg import ""{Path.GetTempPath()}\eac_restore.reg""

REM MAC-Adressen zurücksetzen
for /f ""tokens=*"" %%a in ('reg query ""HKLM\SYSTEM\CurrentControlSet\Control\Class\{{4D36E972-E325-11CE-BFC1-08002BE10318}}"" /s /f ""NetworkAddress"" /d') do (
    reg delete ""%%a"" /f > nul 2>&1
)

REM Restore-Dateien löschen
del /f /q ""{Path.GetTempPath()}\eac_restore.reg"" > nul 2>&1
del /f /q ""{Path.GetTempPath()}\eac_temp_snapshot.json"" > nul 2>&1

REM Task löschen
schtasks /delete /tn ""EacTempRestore"" /f > nul 2>&1

REM Neustart für sauberen Zustand
shutdown /r /t 5 /c ""EAC Spoof wird zurückgesetzt"" /f
exit
";

            var scriptPath = Path.Combine(Path.GetTempPath(), "eac_restore.bat");
            File.WriteAllText(scriptPath, restoreScript);

            var exportPsi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "reg.exe",
                Arguments = $"export HKLM\\SOFTWARE\\Microsoft\\Windows\\NT\\CurrentVersion \"{Path.GetTempPath()}\\eac_restore.reg\" /y",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            System.Diagnostics.Process.Start(exportPsi)?.WaitForExit();

            var taskPsi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "schtasks.exe",
                Arguments = $"/create /tn \"EacTempRestore\" /tr \"{scriptPath}\" /sc onlogon /rl highest /f",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            System.Diagnostics.Process.Start(taskPsi)?.WaitForExit();

            using var runKey = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run", true);
            runKey?.SetValue("EacTempRestore", scriptPath);

            Console.WriteLine("[+] Auto-Restore eingerichtet");
        }

        private void SetValue(string path, string name, object value)
        {
            using var key = Registry.LocalMachine.OpenSubKey(path, true);
            if (key == null) return;

            key.SetValue(name, value);
            Console.WriteLine($"    [>] {name} = {value}");
        }

        private static string GenerateSerial(string prefix, Random rng)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            return prefix + new string(Enumerable.Repeat(chars, 8)
                .Select(s => s[rng.Next(s.Length)]).ToArray());
        }

        private static string RandomVendor(Random rng)
        {
            var vendors = new[] { "Dell Inc.", "HP", "Lenovo", "ASUS", "MSI", "Gigabyte" };
            return vendors[rng.Next(vendors.Length)];
        }

        private static string GenerateRandomMac(Random rng)
        {
            var bytes = new byte[6];
            rng.NextBytes(bytes);
            bytes[0] = (byte)((bytes[0] & 0xFC) | 0x02);
            return string.Join(":", bytes.Select(b => b.ToString("X2")));
        }
    }
}
