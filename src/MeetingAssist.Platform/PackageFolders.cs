using System.Runtime.InteropServices;
using Windows.Storage;

namespace MeetingAssist.Platform;

public static partial class PackageFolders
{
    private const int AppModelErrorNoPackage = 15700;

    /// <summary>The package's local data folder, or null when the app runs unpackaged.</summary>
    public static string? LocalFolderOrNull()
    {
        var length = 0u;
        return GetCurrentPackageFullName(ref length, IntPtr.Zero) == AppModelErrorNoPackage
            ? null
            : ApplicationData.Current.LocalFolder.Path;
    }

    [LibraryImport("kernel32.dll")]
    private static partial int GetCurrentPackageFullName(ref uint packageFullNameLength, IntPtr packageFullName);
}
