// Copyright (c) 2026 Emad Adel. All Rights Reserved.
// https://github.com/emadadeldev
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Management.Automation;
using System.Diagnostics;

namespace ITT
{
    class Program
    {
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

            switch (args[0].ToLower())
            {
                case "i":
                case "-i":
                case "-install":
                case "install":
                    await HandleInstallCommand(args);
                    break;
                case "t":
                case "-t":
                case "-tweak":
                case "tweak":
                    await HandleTweakCommand(args);
                    break;
                case "-h":
                case "h":
                case "help":
                case "-help":
                    ShowHelp();
                    break;
                default:
                    Console.WriteLine("[x] Unknown command. Use 'itt help'.");
                    break;
            }
        }

        static void ShowHelp()
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\nCommands\n");
            Console.ResetColor();

            Console.WriteLine("itt\n   Browse the official ITT repository\n");
            Console.WriteLine("-install\n   Install a package\n");
            Console.WriteLine("-h, -help\n   Display this help message\n");
        }

        static async Task HandleInstallCommand(string[] args)
        {
            if (args.Length < 2)
            {
                Console.WriteLine("[i] Usage: itt i <package-name>");
                return;
            }

            var packageNames = args.Skip(1).Where(arg => arg != "-y").ToList();
            if (!packageNames.Any())
            {
                Console.WriteLine("[i] This package not exist on ITT");
                return;
            }

            bool autoConfirm = args.Contains("-y");

            foreach (var packageName in packageNames)
            {
                await InstallPackageAsync(packageName, autoConfirm);
            }
        }

        static async Task HandleTweakCommand(string[] args)
        {
            if (args.Length < 2)
            {
                Console.WriteLine("[i] Usage: itt t <twaek name>");
                return;
            }

            var tewakNames = args.Skip(1).Where(arg => arg != "-y").ToList();
            if (!tewakNames.Any())
            {
                Console.WriteLine("[i] This tweak not exist on ITT");
                return;
            }

            bool autoConfirm = args.Contains("-y");

            foreach (var tweakName in tewakNames)
            {
                await InstallTewakAsync(tweakName, autoConfirm);
            }
        }

        static void HandleQuickInstallCommand(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                Console.WriteLine("[i] Usage: itt q <file.itt>");
                return;
            }

            string fullPath = Path.GetFullPath(filePath);
            string script = $"& {{ $(irm irm raw.githubusercontent.com/emadadeldev/ittea/main/itt.ps1 | iex) }} -i {fullPath}";

            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"iex \\\"{script}\\\"\"",
                UseShellExecute = true,
                Verb = "RunAs"
            };

            try
            {
                var process = Process.Start(psi);
                process.WaitForExit();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[x] Failed to start process: {ex.Message}");
            }
        }

        static async Task InstallPackageAsync(string packageName, bool autoConfirm)
        {
            if (!autoConfirm)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("[i] By installing, you accept licenses for the packages.");
                Console.ResetColor();

                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"Are you sure you want to install the package '{packageName}' (y/No)");
                Console.ResetColor();

                string confirmation = Console.ReadLine()?.ToLower();
                if (confirmation != "yes" && confirmation != "y")
                {
                    return;
                }
            }

            Console.WriteLine($"[i] Downloading the following package {packageName}");

            string programDataPath = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string ittPath = Path.Combine(programDataPath, "itt");
            string libPath = Path.Combine(ittPath, "downloads");

            CreateDirectoriesIfNotExist(ittPath, libPath, packageName);

            string installScriptContent = await DownloadInstallScript(packageName);
            await WriteInstallScriptToFile(ittPath, packageName, installScriptContent);

            await ExecuteInstallScriptInSameSession(ittPath, packageName);
        }

        static async Task InstallTewakAsync(string tweakName, bool autoConfirm)
        {
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine($"[+] Applying the following twaeks: {tweakName}");
            Console.ResetColor();

            if (!autoConfirm)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"Are you sure you want to applying '{tweakName}'? (yes/y to confirm)");
                string confirmation = Console.ReadLine()?.ToLower();
                if (confirmation != "yes" && confirmation != "y")
                {
                    return;
                }
            }

            await ExecuteRemoteScript(tweakName);
        }

        static void CreateDirectoriesIfNotExist(string ittPath, string libPath, string packageName)
        {
            if (!Directory.Exists(ittPath))
            {
                Directory.CreateDirectory(ittPath);
                Directory.CreateDirectory(libPath);
            }

            string packageFolder = Path.Combine(libPath, packageName);
            Directory.CreateDirectory(packageFolder);
            string toolsFolder = Path.Combine(packageFolder, "tools");
            Directory.CreateDirectory(toolsFolder);
        }

        static async Task<string> DownloadInstallScript(string packageName)
        {
            string packageUrl = $"https://raw.githubusercontent.com/emadadeldev/itt-packages/main/automation/{packageName}/install.ps1";
            try
            {
                return await client.GetStringAsync(packageUrl);
            }
            catch
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("[x] The required package could not be found, or there may be a problem with your internet connection.");
                Console.ResetColor();
                return null;
            }
        }

        static async Task WriteInstallScriptToFile(string ittPath, string packageName, string installScriptContent)
        {
            string toolsFolder = Path.Combine(ittPath, "downloads", packageName, "tools");
            string installScriptPath = Path.Combine(toolsFolder, "install.ps1");

            try
            {
                using (var writer = new StreamWriter(installScriptPath))
                {
                    await writer.WriteAsync(installScriptContent);
                }
            }
            catch 
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[x] Error writing install");
                Console.ResetColor();
            }
        }

        static async Task ExecuteInstallScriptInSameSession(string ittPath, string packageName)
        {
            string helperScriptPath = Path.Combine(ittPath, "automation", "functions", "Install-ITTPackage.ps1");
            string installScriptPath = Path.Combine(ittPath, "downloads", packageName, "tools", "install.ps1");

            string psScript = $@"
                $env:PSModulePath = ';{Path.GetDirectoryName(helperScriptPath)}'
                . '{helperScriptPath}'
                . '{installScriptPath}'
            ";

            // Run PowerShell in the same session using PowerShell APIs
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
                    var info = ps.Streams.Information[e.Index].ToString();
                    Console.Write("\r" + info); 
                };

                await Task.Run(() => ps.Invoke());
            }
        }

        static async Task ExecuteRemoteScript(string TwaekName)
        {
            string scriptUrl = $"https://raw.githubusercontent.com/emadadeldev/itt-tweaks/main/{TwaekName}/run.ps1";

            // Run PowerShell in the same session using PowerShell APIs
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

                await Task.Run(() => ps.Invoke());
            }
        }
    }
}
