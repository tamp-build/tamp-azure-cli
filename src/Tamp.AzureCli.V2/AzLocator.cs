namespace Tamp.AzureCli.V2;

/// <summary>Finds the <c>az</c> on <c>PATH</c> that this operating system can start.</summary>
internal static class AzLocator
{
    // On Windows the Azure CLI has no az.exe. The MSI and the zip install az.cmd, pip installs az.bat, and both put
    // a bash script named plain `az` in the same directory. Windows cannot start that one (error 193), so the bare
    // name is not a candidate there.
    private static readonly string[] WindowsNames = ["az.exe", "az.cmd", "az.bat"];
    private static readonly string[] UnixNames = ["az"];

    internal static Tool FromPath()
    {
        var found = Find(Environment.GetEnvironmentVariable("PATH"), OperatingSystem.IsWindows(), File.Exists)
            ?? throw new InvalidOperationException(
                "Could not find the Azure CLI ('az') on PATH. Install it (https://learn.microsoft.com/cli/azure/install-azure-cli) " +
                "and make sure its directory is on PATH.");
        return new Tool(AbsolutePath.Create(found));
    }

    /// <summary>
    /// The first match, directory by directory. Entries that are not absolute are skipped: they would mean a
    /// different file for each working directory.
    /// </summary>
    internal static string? Find(string? path, bool isWindows, Func<string, bool> fileExists)
    {
        var separator = isWindows ? '\\' : '/';
        var names = isWindows ? WindowsNames : UnixNames;
        return (path ?? "").Split(isWindows ? ';' : ':')
            .Select(entry => isWindows ? entry.Trim().Trim('"') : entry)
            .Where(dir => IsAbsolute(dir, isWindows))
            .SelectMany(dir => names.Select(name => dir.TrimEnd(separator) + separator + name))
            .FirstOrDefault(fileExists);
    }

    private static bool IsAbsolute(string dir, bool isWindows) => isWindows
        ? dir.StartsWith(@"\\", StringComparison.Ordinal) || (dir.Length >= 3 && dir[1] == ':' && dir[2] is '\\' or '/')
        : dir.StartsWith('/');
}
