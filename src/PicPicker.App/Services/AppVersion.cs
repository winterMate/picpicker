using System.Reflection;

namespace PicPicker.App.Services;

/// <summary>The version of the application, as set in <c>Directory.Build.props</c>.</summary>
internal static class AppVersion
{
    /// <summary>The version to show to the user, for example "1.0.0".</summary>
    public static string Current { get; } = Read(typeof(AppVersion).Assembly);

    private static string Read(Assembly assembly)
    {
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString(3)
            ?? string.Empty;

        // Build metadata such as "+<commit>" is of no use to the user.
        var metadataStart = version.IndexOf('+', StringComparison.Ordinal);
        return metadataStart < 0 ? version : version[..metadataStart];
    }
}
