using System.Diagnostics;
using System.Reflection;

namespace MeetingNotes.Tests.Store;

/// <summary>Builds the real package with the script; takes minutes and a certificate in the user store.</summary>
[TestClass]
[TestCategory("Live")]
[ExplicitCategory("Live")]
public sealed class StorePackageLiveTests
{
    [TestMethod]
    public void Built_package_carries_the_requested_version()
    {
        var root = StorePackageTests.Root;
        using var process = Process.Start(new ProcessStartInfo("powershell", $"-NoProfile -File \"{Path.Combine(root, "scripts", "build-msix.ps1")}\" -Version 9.8.7 -SelfSigned")
        {
            WorkingDirectory = root,
        })!;
        process.WaitForExit();
        Assert.AreEqual(0, process.ExitCode);

        var msix = Directory.GetFiles(Path.Combine(root, "artifacts"), "MeetingNotes-Test.msix").Single();
        using var archive = System.IO.Compression.ZipFile.OpenRead(msix);
        var corePath = Path.Combine(Path.GetTempPath(), $"MeetingNotes.Core.{Guid.NewGuid():N}.dll");
        try
        {
            System.IO.Compression.ZipFileExtensions.ExtractToFile(archive.GetEntry("MeetingNotes.Core.dll")!, corePath);
            Assert.AreEqual(new Version(9, 8, 7, 0), AssemblyName.GetAssemblyName(corePath).Version);
        }
        finally
        {
            File.Delete(corePath);
        }

        using var reader = new StreamReader(archive.GetEntry("AppxManifest.xml")!.Open());
        StringAssert.Contains(reader.ReadToEnd(), "Version=\"9.8.7.0\"");
    }
}
