using Xunit;

namespace Tamp.AzureCli.V2.Tests;

/// <summary>#18: the resolved az must be one the operating system can start. Neither case needs az installed.</summary>
public sealed class AzLocatorTests
{
    private const string Wbin = @"C:\Program Files\Microsoft SDKs\Azure\CLI2\wbin";

    private static string? Find(string? path, bool isWindows, params string[] files) =>
        AzLocator.Find(path, isWindows, files.Contains);

    [Fact]
    public void Windows_Msi_Install_Resolves_The_Cmd_And_Not_The_Bash_Script_Beside_It() =>
        Assert.Equal($@"{Wbin}\az.cmd", Find($@"C:\Windows;{Wbin}\", true, $@"{Wbin}\az", $@"{Wbin}\az.cmd"));

    [Fact]
    public void Windows_Pip_Install_Resolves_The_Bat_And_Not_The_Bash_Script_Beside_It() =>
        Assert.Equal(@"C:\Python\Scripts\az.bat", Find(@"C:\Python\Scripts", true, @"C:\Python\Scripts\az", @"C:\Python\Scripts\az.bat"));

    [Fact]
    public void Windows_Prefers_Exe_Then_Cmd_Then_Bat_Within_A_Directory()
    {
        Assert.Equal(@"C:\a\az.exe", Find(@"C:\a", true, @"C:\a\az.bat", @"C:\a\az.cmd", @"C:\a\az.exe"));
        Assert.Equal(@"C:\a\az.cmd", Find(@"C:\a", true, @"C:\a\az.bat", @"C:\a\az.cmd"));
    }

    [Fact]
    public void Windows_Skips_A_Directory_That_Has_Only_The_Bash_Script()
    {
        Assert.Equal(@"C:\b\az.cmd", Find(@"C:\a;C:\b", true, @"C:\a\az", @"C:\b\az.cmd"));
        Assert.Null(Find(@"C:\a", true, @"C:\a\az"));
    }

    [Fact]
    public void Windows_Accepts_A_Quoted_Path_Entry() =>
        Assert.Equal($@"{Wbin}\az.cmd", Find($"\"{Wbin}\"", true, $@"{Wbin}\az.cmd"));

    [Fact]
    public void Unix_Resolves_The_Bare_Name_Only()
    {
        Assert.Equal("/usr/bin/az", Find("/opt/x:/usr/bin", false, "/opt/x/az.cmd", "/opt/x/az.exe", "/usr/bin/az"));
        Assert.Null(Find("/opt/x", false, "/opt/x/az.cmd"));
    }

    [Fact]
    public void The_First_Path_Entry_Wins()
    {
        Assert.Equal(@"C:\a\az.bat", Find(@"C:\a;C:\b", true, @"C:\a\az.bat", @"C:\b\az.exe"));
        Assert.Equal("/a/az", Find("/a:/b", false, "/a/az", "/b/az"));
    }

    [Fact]
    public void Entries_That_Are_Not_Absolute_Are_Skipped()
    {
        Assert.Equal(@"C:\b\az.cmd", Find(@".;tools;;C:\b", true, @".\az.cmd", @"tools\az.cmd", @"\az.cmd", @"C:\b\az.cmd"));
        Assert.Equal("/b/az", Find(".:tools::/b", false, "./az", "tools/az", "az", "/b/az"));
    }

    [Fact]
    public void An_Empty_Path_Finds_Nothing()
    {
        Assert.Null(Find(null, true));
        Assert.Null(Find("", false));
    }
}
