using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Web.WebView2.Core;

namespace MarkdownViewer.About;

/// <summary>
/// Finds the versions of the app and everything bundled in it, at runtime, so the About dialog never shows a
/// hard-coded number that has gone stale. Library versions come from the attributes compiled into each
/// library's assembly; Mermaid's comes from the mermaid.min.js embedded in the exe; the WebView2 runtime's
/// is asked from Windows (it is installed separately, so it is the only component not inside the exe).
/// </summary>
public static partial class ComponentVersionReader
{
    /// <summary>Name of the embedded mermaid.min.js (see MarkdownViewer.csproj).</summary>
    private const string MermaidResourceName = "MarkdownViewer.Mermaid.mermaid.min.js";

    /// <summary>
    /// Mermaid keeps its version in a small object literal, e.g. <c>{version:"12.3.0"}</c>, which survives
    /// minification. The leading brace avoids an unrelated <c>...,version:"0.0.0"}</c> in the same file.
    /// </summary>
    [GeneratedRegex("""\{version:"(?<mermaidVersion>\d+\.\d+\.\d+[^"]*)"\}""")]
    private static partial Regex MermaidVersionPattern();

    /// <summary>Reading the 5 MB script once per run is enough; the embedded file cannot change while the app runs.</summary>
    private static readonly Lazy<string> cachedMermaidVersion = new(ReadBundledMermaidVersion);

    /// <summary>The app's own version, e.g. "1.0.31", with the commit it was built from when known.</summary>
    public static string ApplicationVersion
    {
        get
        {
            Assembly applicationAssembly = Assembly.GetExecutingAssembly();
            return FormatAssemblyVersion(applicationAssembly);
        }
    }

    /// <summary>All components shown in the About dialog's list, in display order.</summary>
    public static IReadOnlyList<ComponentVersion> ReadAllComponents()
    {
        return
        [
            new ComponentVersion(".NET runtime (with WPF)", RuntimeInformation.FrameworkDescription.Replace(".NET ", ""),
                "MIT", "Runs the app; bundled in the self-contained exe"),
            new ComponentVersion("Markdig", FormatAssemblyVersion(typeof(Markdig.Markdown).Assembly),
                "BSD-2-Clause", "Reads Markdown"),
            new ComponentVersion("ColorCode.Core", FormatAssemblyVersion(typeof(ColorCode.ILanguage).Assembly),
                "MIT", "Colours code blocks"),
            new ComponentVersion("Microsoft.Data.SqlClient", FormatAssemblyVersion(typeof(Microsoft.Data.SqlClient.SqlConnection).Assembly),
                "MIT", "Runs queries on query bookshelves"),
            new ComponentVersion("WebView2 SDK", FormatAssemblyVersion(typeof(CoreWebView2Environment).Assembly),
                "BSD-style", "Hosts the browser that draws Mermaid diagrams"),
            new ComponentVersion("Mermaid", cachedMermaidVersion.Value,
                "MIT", "Draws ```mermaid diagrams; bundled in the exe"),
            new ComponentVersion("WebView2 runtime (Edge)", ReadInstalledWebView2RuntimeVersion(),
                "Microsoft", "Installed in Windows, not in the exe"),
        ];
    }

    /// <summary>
    /// Version of an assembly as its authors published it. The informational version is preferred (it holds
    /// the real NuGet version, e.g. "1.4.2", where the plain assembly version is often fixed at "1.0.0.0").
    /// A "+commit" suffix added by the build is shortened to "(commit abc1234)".
    /// </summary>
    private static string FormatAssemblyVersion(Assembly assembly)
    {
        string? informationalVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (string.IsNullOrWhiteSpace(informationalVersion))
        {
            // No informational version: fall back to the assembly version (always present).
            return assembly.GetName().Version?.ToString() ?? "unknown";
        }

        int commitSeparatorIndex = informationalVersion.IndexOf('+');
        if (commitSeparatorIndex < 0)
        {
            return informationalVersion;
        }

        string releaseVersion = informationalVersion[..commitSeparatorIndex];
        string commitHash = informationalVersion[(commitSeparatorIndex + 1)..];
        const int shortCommitHashLength = 7;
        string shortCommitHash = commitHash.Length > shortCommitHashLength ? commitHash[..shortCommitHashLength] : commitHash;
        return $"{releaseVersion} (commit {shortCommitHash})";
    }

    /// <summary>Finds the version written inside the embedded mermaid.min.js.</summary>
    private static string ReadBundledMermaidVersion()
    {
        try
        {
            using Stream? mermaidScriptStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(MermaidResourceName);
            if (mermaidScriptStream is null)
            {
                return "not bundled";
            }

            using var mermaidScriptReader = new StreamReader(mermaidScriptStream, Encoding.UTF8);
            string mermaidScriptText = mermaidScriptReader.ReadToEnd();
            Match versionMatch = MermaidVersionPattern().Match(mermaidScriptText);
            return versionMatch.Success ? versionMatch.Groups["mermaidVersion"].Value : "unknown (version not found in mermaid.min.js)";
        }
        catch (Exception readError)
        {
            return $"unknown ({readError.Message})";
        }
    }

    /// <summary>Asks Windows which WebView2 (Edge) runtime is installed; Mermaid diagrams need one.</summary>
    private static string ReadInstalledWebView2RuntimeVersion()
    {
        try
        {
            return CoreWebView2Environment.GetAvailableBrowserVersionString();
        }
        catch (WebView2RuntimeNotFoundException)
        {
            return "not installed (Mermaid diagrams cannot be drawn)";
        }
        catch (Exception lookupError)
        {
            return $"unknown ({lookupError.Message})";
        }
    }
}
