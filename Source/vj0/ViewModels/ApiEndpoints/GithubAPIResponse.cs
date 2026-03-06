using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Threading.Tasks;

namespace vj0.ViewModels.ApiEndpoints;

public class GithubAPIResponse
{
    public string DownloadUrl => "https://github.com/Tectors/Core/archive/refs/heads/main.zip";

    /// <summary>
    /// Downloads the ZIP and extracts it flattened to Downloads/latest_commit
    /// </summary>
    public async Task<string> ExtractZipFlattenedAsync()
    {
        string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        string zipPath = Path.Combine(downloads, "latest_commit.zip");
        string extractPath = Path.Combine(downloads, "latest_commit");

        // Download
        using var client = new HttpClient();
        var data = await client.GetByteArrayAsync(DownloadUrl);
        if (data.Length == 0) throw new Exception("Downloaded file is empty");
        File.WriteAllBytes(zipPath, data);

        // Delete old extraction if exists
        if (Directory.Exists(extractPath))
            Directory.Delete(extractPath, true);

        // Extract ZIP to a temp folder first
        string tempExtract = Path.Combine(downloads, "latest_commit_temp");
        if (Directory.Exists(tempExtract))
            Directory.Delete(tempExtract, true);

        ZipFile.ExtractToDirectory(zipPath, tempExtract);

        // GitHub ZIP always contains Core-main, move contents up
        string[] rootDirs = Directory.GetDirectories(tempExtract);
        string coreFolder = rootDirs.Length == 1 ? rootDirs[0] : tempExtract;

        // Move everything to extractPath
        Directory.CreateDirectory(extractPath);

        foreach (var dir in Directory.GetDirectories(coreFolder))
        {
            string targetDir = Path.Combine(extractPath, Path.GetFileName(dir));
            Directory.Move(dir, targetDir);
        }

        foreach (var file in Directory.GetFiles(coreFolder))
        {
            string targetFile = Path.Combine(extractPath, Path.GetFileName(file));
            File.Move(file, targetFile);
        }

        // Clean temp folder
        Directory.Delete(tempExtract, true);

        Console.WriteLine($"Extracted and flattened to: {extractPath}");
        return extractPath;
    }

    /// <summary>
    /// Runs dotnet publish inside the extracted folder
    /// </summary>
    public static void RunDotnetPublish(string folderPath)
    {
        string projectFolder = Path.Combine(folderPath, "Source", "vj0");

        // Make sure the project folder exists
        if (!Directory.Exists(projectFolder))
        {
            Console.WriteLine($"Project folder not found: {projectFolder}");
            return;
        }

        string publishFolder = Path.Combine(folderPath, "Release");
        Directory.CreateDirectory(publishFolder);

        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"publish \"{projectFolder}\" -c Release --no-self-contained -r win-x64 -o \"{publishFolder}\" -p:PublishSingleFile=true -p:DebugType=None -p:DebugSymbols=false -p:IncludeNativeLibrariesForSelfExtract=true",
            WorkingDirectory = folderPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = false
        };

        using var process = new Process();
        process.StartInfo = psi;

        // Log output in real-time
        process.OutputDataReceived += (sender, e) => { if (e.Data != null) Console.WriteLine(e.Data); };
        process.ErrorDataReceived += (sender, e) => { if (e.Data != null) Console.WriteLine("ERROR: " + e.Data); };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();
    
        Console.WriteLine("Dotnet publish completed.");
    }
}