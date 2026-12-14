using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Security.Principal;
using Microsoft.Win32;

namespace EacSpooferMenu
{
    class Program
    {
        private static Dictionary<string, object> _originalValues = new();
        private static readonly string _snapshotPath = Path.Combine(
            Path.GetTempPath(), "eac_menu_snapshot.json");

        static void Main(string[] args)
        {
            // Admin-Check
            if (!IsAdministrator())
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("[!] Admin-Rechte erforderlich!");
                Console.ResetColor();
                Console.WriteLine("Starte als Administrator neu...");

                var psi = new ProcessStartInfo
                {
                    FileName = Process.GetCurrentProcess().MainModule.FileName,
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
                return;
            }

            // Hauptmenü
            while (true)
            {
                ShowMainMenu();
                var choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        SpoofMenu();
                        break;
                    case "2":
                        RestoreNow();
                        break;
                    case "3":
                        CheckStatus();
                        break;
                    case "4":
                        Console.Clear();
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.WriteLine("Auf Wiedersehen!");
                        Console.ResetColor();
                        return;
                    default:
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine("\n[!] Ungültige Auswahl!");
                        Console.ResetColor();
                        Console.WriteLine("Drücke eine Taste...");
                        Console.ReadKey();
                        break;
                }
            }
        }

        static void ShowMainMenu()
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("╔══════════════════════════════════════════╗");
            Console.WriteLine("║      EAC TEMPORÄRER SPOOFER v3.0         ║");
            Console.WriteLine("╚══════════════════════════════════════════╝");
            Console.ResetColor();
            Console.WriteLine();
            Console.WriteLine("Was möchtest du tun?");
            Console.WriteLine();
            Console.WriteLine("  [1] Spoofen (temporär)");
            Console.WriteLine("  [2] Jetzt zurücksetzen");
            Console.WriteLine("  [3] Status prüfen");
            Console.WriteLine("  [4] Beenden");
            Console.WriteLine();
            Console.Write("Deine Wahl: ");
        }

        static void SpoofMenu()
        {
            while (true)
            {
                Console.Clear();
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine("╔══════════════════════════════════════════╗");
                Console.WriteLine("║           SPOOF-AUSWAHL                  ║");
                Console.WriteLine("╚══════════════════════════════════════════╝");
                Console.ResetColor();
                Console.WriteLine();
                Console.WriteLine("Was soll gespooft werden?");
                Console.WriteLine();
                Console.WriteLine("  [1]  MachineGuid (Registry)");
                Console.WriteLine("  [2]  BIOS-Serials");
                Console.WriteLine("  [3]  CPU-Identifikation");
                Console.WriteLine("  [4]  MAC-Adressen");
                Console.WriteLine("  [5]  Hardware-GUIDs");
                Console.WriteLine("  [6]  Windows Product ID");
                Console.WriteLine("  [7]  Volume-Serials (Festplatten)");
                Console.WriteLine("  [8]  GPU-Informationen");
                Console.WriteLine("  [9]  Windows InstallDate");
                Console.WriteLine("  [10] System-Name & Hersteller");
                Console.WriteLine("  [11] ALLES spoofen (empfohlen)");
                Console.WriteLine("  [0]  Zurück zum Hauptmenü");
                Console.WriteLine();
                Console.Write("Deine Wahl: ");

                var choice = Console.ReadLine();
                Console.Clear();

                switch (choice)
                {
                    case "1":
                        Console.WriteLine("[*] Spoofe MachineGuid...");
                        SnapshotValues(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
                        SpoofMachineGuid();
                        break;
                    case "2":
                        Console.WriteLine("[*] Spoofe BIOS-Serials...");
                        SnapshotValues(@"HARDWARE\DESCRIPTION\System\BIOS");
                        SpoofBIOS();
                        break;
                    case "3":
                        Console.WriteLine("[*] Spoofe CPU-Identifikation...");
                        SnapshotValues(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
                        SpoofCPU();
                        break
