namespace MarkdownViewer.About;

/// <summary>One row in the About dialog: a component the app is built from or runs on.</summary>
/// <param name="ComponentName">Display name, e.g. "Markdig".</param>
/// <param name="Version">Version found at runtime, or a short explanation when it could not be found.</param>
/// <param name="License">License the component is distributed under.</param>
/// <param name="Purpose">What the app uses the component for.</param>
public sealed record ComponentVersion(string ComponentName, string Version, string License, string Purpose);
