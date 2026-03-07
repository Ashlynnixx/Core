using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Serilog;

namespace vj0.ViewModels.ApiEndpoints;

public class GithubAPIResponse
{
    public string DownloadUrl => "https://github.com/Tectors/Core/archive/refs/heads/main.zip";

    private static void CopyDirectory(string sourceDir, string destDir)
    {
        Directory.CreateDirectory(destDir);

        foreach (var file in Directory.GetFiles(sourceDir))
        {
            string targetFile = Path.Combine(destDir, Path.GetFileName(file));
            File.Copy(file, targetFile, true);
        }

        foreach (var directory in Directory.GetDirectories(sourceDir))
        {
            string targetSubDir = Path.Combine(destDir, Path.GetFileName(directory));
            CopyDirectory(directory, targetSubDir);
        }
    }

    /// <summary>
    /// Downloads the GitHub ZIP and extracts it flattened to Downloads/latest_commit
    /// </summary>
    public async Task<string> ExtractZipFlattenedAsync()
    {
        string downloads = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads");

        string zipPath = Path.Combine(downloads, "latest_commit.zip");
        string extractPath = Path.Combine(downloads, "latest_commit");
        string tempExtract = Path.Combine(downloads, "latest_commit_temp");

        using var client = new HttpClient();

        Log.Information("Downloading latest commit...");
        var data = await client.GetByteArrayAsync(DownloadUrl);

        if (data.Length == 0)
            throw new Exception("Downloaded file is empty");

        File.WriteAllBytes(zipPath, data);

        if (Directory.Exists(extractPath))
            Directory.Delete(extractPath, true);

        if (Directory.Exists(tempExtract))
            Directory.Delete(tempExtract, true);

        Directory.CreateDirectory(tempExtract);

        Log.Information("Extracting ZIP...");
        ZipFile.ExtractToDirectory(zipPath, tempExtract);

        // GitHub zips contain one root folder (Core-main)
        string coreFolder = Directory.GetDirectories(tempExtract).First();

        Log.Information("Flattening folder...");
        CopyDirectory(coreFolder, extractPath);

        Directory.Delete(tempExtract, true);

        Log.Information($"Extracted to: {extractPath}");

        return extractPath;
    }

    /// <summary>
    /// Runs dotnet publish inside the extracted folder
    /// </summary>
    public static async Task RunDotnetPublish(string folderPath)
    {
        Log.Information("Searching for .csproj...");

        string csproj = Directory
            .GetFiles(folderPath, "*.csproj", SearchOption.AllDirectories)
            .FirstOrDefault()
            ?? throw new Exception("No .csproj file found in repository");

        Log.Information($"Found project: {csproj}");

        string publishFolder = Path.Combine(folderPath, "Release");
        Directory.CreateDirectory(publishFolder);

        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments =
                $"publish \"{csproj}\" -c Release --no-self-contained -r win-x64 -o \"{publishFolder}\" " +
                "-p:PublishSingleFile=true -p:DebugType=None -p:DebugSymbols=false -p:IncludeNativeLibrariesForSelfExtract=true",
            WorkingDirectory = folderPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = false
        };

        using var process = new Process();
        process.StartInfo = psi;

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data != null)
                Log.Information(e.Data);
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data != null)
                Log.Information("ERROR: " + e.Data);
        };

        Log.Information("Running dotnet publish...");

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await process.WaitForExitAsync();

        Log.Information("Dotnet publish completed.");
    }
}