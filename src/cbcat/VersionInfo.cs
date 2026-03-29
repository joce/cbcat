using System.Reflection;

namespace Cbcat;

internal static class VersionInfo
{
    public static string GetDisplayVersion(Assembly assembly) =>
        FormatDisplayVersion(GetProductVersion(assembly));

    public static string GetProductVersion(Assembly assembly)
    {
        var informationalVersion =
            assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        if (string.IsNullOrWhiteSpace(informationalVersion))
        {
            return assembly.GetName().Version?.ToString() ?? "0.0.0";
        }

        var plusIndex = informationalVersion.IndexOf('+');
        return plusIndex >= 0
            ? informationalVersion[..plusIndex]
            : informationalVersion;
    }

    public static string FormatDisplayVersion(string version) => $"cbcat {version}";
}
