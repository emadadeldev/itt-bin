
// Copyright (c) 2026 Emad Adel. All Rights Reserved.
// https://github.com/emadadeldev
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Management.Automation;
using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;

namespace ITT
{
    class Program
    {
        private const string LatestReleaseUrl = "https://api.github.com/repos/emadadeldev/bin/releases/latest";

        private static readonly string CurrentVersion =
            Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "1.0.0";

        private static readonly HttpClient client = new HttpClient();

        static async Task Main(string[] args)
        {
            if (args.Length == 0)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://github.com/emadadeldev/ittea",
                    UseShellExecute = true
                });

                return;
            }

            switch (args[0].ToLowerInvariant())
            {
                case "version":
                case "-version":
                case "ver":
                case "v":
                case "-v":
                case "-ver":
                    Console.WriteLine(Ver());
                    break;
                case "i":
                case "-i":
                case "-install":
                case "install":
                    await ProcessInstallCommand(args);
                    break;

                case "t":
                case "-t":
                case "-tweak":
                case "tweak":
                    await ProcessTweakCommand(args);
                    break;

                case "-h":
                case "h":
                case "help":
                case "-help":
                    DisplayHelp();
                    break;

                default:
                    Console.WriteLine("[ERROR] Unknown command. Use 'itt help'.");
                    break;
            }
        }


        static string Ver()
        {
            return System.Reflection.Assembly.GetEntryAssembly()
                ?.GetName().Version?.ToString(3) ?? "Unknown";
        }

        static void DisplayHelp()
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\nCommands\n");
            Console.ResetColor();

            Console.WriteLine("itt\n   Browse the official ITT repository\n");
            Console.WriteLine("-install\n   Install a package\n");
            Console.WriteLine("-tweak\n   Apply a system tweak\n");
            Console.WriteLine("-h, -help\n   Display this help message\n");
        }

        static async Task ProcessInstallCommand(string[] args)
        {
            if (args.Length < 2)
            {
                Console.WriteLine("[INFO] Usage: itt install <package-name>");
                return;
            }

            var packageNames = args.Skip(1)
                .Where(arg => arg != "-y")
                .ToList();

            if (!packageNames.Any())
            {
                Console.WriteLine("[INFO] No package specified.");
                return;
            }

            bool autoConfirm = args.Contains("-y");

            foreach (var packageName in packageNames)
            {
                await InstallPackageAsync(packageName, autoConfirm);
            }
        }

        static async Task ProcessTweakCommand(string[] args)
        {
            if (args.Length < 2)
            {
                Console.WriteLine("[INFO] Usage: itt tweak <tweak-name>");
                return;
            }

            var tweakNames = args.Skip(1)
                .Where(arg => arg != "-y")
                .ToList();

            if (!tweakNames.Any())
            {
                Console.WriteLine("[INFO] No tweak specified.");
                return;
            }

            bool autoConfirm = args.Contains("-y");

            foreach (var tweakName in tweakNames)
            {
                await ApplyTweakAsync(tweakName, autoConfirm);
            }
        }

        static async Task InstallPackageAsync(string packageName, bool autoConfirm)
        {
            if (!autoConfirm)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.Write("[INFO] ");
                Console.ResetColor();
                Console.WriteLine("By installing, you accept licenses for the packages.");

                Console.Write("Are you sure you want to install package ");

                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.Write($"'{packageName}'");
                Console.ResetColor();

                Console.Write(" (y/N): ");

                string confirmation = Console.ReadLine()?.Trim().ToLowerInvariant();

                if (confirmation != "yes" && confirmation != "y")
                {
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.WriteLine("[CANCELLED] Installation cancelled.");
                    Console.ResetColor();
                    return;
                }
            }

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write("[INFO] ");
            Console.ResetColor();
            Console.WriteLine($"Downloading package '{packageName}'...");

            string programDataPath = Environment.GetFolderPath(
                Environment.SpecialFolder.CommonApplicationData);

            string ittPath = Path.Combine(programDataPath, "itt");
            string downloadsPath = Path.Combine(ittPath, "downloads");

            EnsurePackageDirectories(ittPath, downloadsPath, packageName);

            string installScriptContent = await DownloadPackageScriptAsync(packageName);

            if (installScriptContent == null)
                return;

            bool saved = SavePackageScript(
                ittPath, packageName, installScriptContent);

            if (!saved)
                return;

            bool installed = await ExecutePackageInstallationAsync(
                ittPath, packageName);

            if (!installed)
                return;

            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write("[SUCCESS] ");
            Console.ResetColor();
            Console.WriteLine($"Package '{packageName}' has been installed successfully.");
        }

        static async Task ApplyTweakAsync(string tweakName, bool autoConfirm)
        {
            if (!autoConfirm)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.Write("[INFO] ");
                Console.ResetColor();
                Console.WriteLine("You are about to apply a system configuration change.");

                Console.Write("Are you sure you want to apply ");

                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.Write($"'{tweakName}'");
                Console.ResetColor();

                Console.Write(" (y/N): ");

                string confirmation = Console.ReadLine()?.Trim().ToLowerInvariant();

                if (confirmation != "yes" && confirmation != "y")
                {
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.WriteLine("[CANCELLED] Operation cancelled.");
                    Console.ResetColor();
                    return;
                }
            }

            bool applied = await ExecuteRemoteTweakScriptAsync(tweakName);

            if (!applied)
                return;

            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write("[SUCCESS] ");
            Console.ResetColor();
            Console.WriteLine($"Tweak '{tweakName}' has been applied successfully.");
        }

        static void EnsurePackageDirectories(
            string ittPath,
            string downloadsPath,
            string packageName)
        {
            Directory.CreateDirectory(ittPath);
            Directory.CreateDirectory(downloadsPath);

            string packageFolder = Path.Combine(downloadsPath, packageName);
            string toolsFolder = Path.Combine(packageFolder, "tools");

            Directory.CreateDirectory(packageFolder);
            Directory.CreateDirectory(toolsFolder);
        }

        static async Task<string> DownloadPackageScriptAsync(string packageName)
        {
            string packageUrl =
                $"https://raw.githubusercontent.com/emadadeldev/itt-packages/main/automation/{packageName}/install.ps1";

            try
            {
                return await client.GetStringAsync(packageUrl);
            }
            catch (HttpRequestException)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("[ERROR] Unable to download the package. Check the package name or your internet connection.");
                Console.ResetColor();

                return null;
            }
            catch (TaskCanceledException)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("[ERROR] The download request timed out.");
                Console.ResetColor();

                return null;
            }
        }

        static bool SavePackageScript(
            string ittPath,
            string packageName,
            string installScriptContent)
        {
            string toolsFolder = Path.Combine(
                ittPath, "downloads", packageName, "tools");

            string installScriptPath = Path.Combine(
                toolsFolder, "install.ps1");

            try
            {
                Directory.CreateDirectory(toolsFolder);
                File.WriteAllText(installScriptPath, installScriptContent);


                return true;
            }
            catch (IOException ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[ERROR] Unable to save installation script: {ex.Message}");
                Console.ResetColor();

                return false;
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[ERROR] Access denied: {ex.Message}");
                Console.ResetColor();

                return false;
            }
        }

        static async Task<bool> ExecutePackageInstallationAsync(
            string ittPath,
            string packageName)
        {
            string helperScriptPath = Path.Combine(
                ittPath, "automation", "functions", "Install-ITTPackage.ps1");

            string installScriptPath = Path.Combine(
                ittPath, "downloads", packageName, "tools", "install.ps1");

            if (!File.Exists(helperScriptPath) || !File.Exists(installScriptPath))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("[ERROR] Required installation files are missing.");
                Console.ResetColor();

                return false;
            }

            string psScript = $@"
                $env:PSModulePath = ';{Path.GetDirectoryName(helperScriptPath)}'
                . '{helperScriptPath}'
                . '{installScriptPath}'
            ";

            using (PowerShell ps = PowerShell.Create())
            {
                ps.AddScript(psScript);

                ps.Streams.Error.DataAdded += (sender, e) =>
                {
                    var error = ps.Streams.Error[e.Index];

                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine(error.ToString());
                    Console.ResetColor();
                };

                ps.Streams.Information.DataAdded += (sender, e) =>
                {
                    var record = ps.Streams.Information[e.Index];
                    string info = record.MessageData?.ToString() ?? record.ToString();

                    if (info.Contains("Downloading") && info.Contains("%"))
                    {
                        Console.Write("\r" + info.PadRight(Console.WindowWidth - 1));
                    }
                    else
                    {
                        Console.WriteLine();
                        Console.WriteLine(info);
                    }
                };

                try
                {
                    await Task.Run(() => ps.Invoke());

                    Console.WriteLine();

                    return !ps.HadErrors;
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[ERROR] Installation failed: {ex.Message}");
                    Console.ResetColor();

                    return false;
                }
            }
        }

        static async Task<bool> ExecuteRemoteTweakScriptAsync(string tweakName)
        {
            string scriptUrl =
                $"https://raw.githubusercontent.com/emadadeldev/itt-tweaks/main/{tweakName}/run.ps1";

            using (PowerShell ps = PowerShell.Create())
            {
                string psScript = $"irm '{scriptUrl}' | iex";

                ps.AddScript(psScript);

                ps.Streams.Error.DataAdded += (sender, e) =>
                {
                    var error = ps.Streams.Error[e.Index];

                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine(error.ToString());
                    Console.ResetColor();
                };

                ps.Streams.Information.DataAdded += (sender, e) =>
                {
                    var info = ps.Streams.Information[e.Index].ToString();
                    Console.Write("\r" + info);
                };

                try
                {
                    await Task.Run(() => ps.Invoke());

                    Console.WriteLine();

                    return !ps.HadErrors;
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[ERROR] Operation failed: {ex.Message}");
                    Console.ResetColor();

                    return false;
                }
            }
        }
    }
}
