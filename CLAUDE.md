# Notes for Claude and other contributors

- WPF app on .NET 10 in `src/MarkdownViewer`; Markdown is parsed with Markdig and rendered natively in
  `Rendering/MarkdownFlowDocumentRenderer.cs` (Word export has its own walker in `Export/MarkdownToWordConverter.cs`).
- Mermaid is bundled as `Assets/Mermaid/mermaid.min.js` and drawn in a hidden WebView2 (`Rendering/MermaidDiagramRenderer.cs`).
- Comment the code and use descriptive variable names. Ask the owner before adding any NuGet package or other dependency.

## Showcase page: update it in every feature PR

`src/MarkdownViewer/Assets/Showcase.md` is embedded in the exe and opened with Help → Markdown and Mermaid showcase (F1).
It shows one example of everything the app can display, each as source followed by the result.

Every pull request that adds or changes something visible in a document must update that page in the same PR:

- new or changed Markdown syntax or Markdig extension: add an example to the matching section;
- an app-specific rendering feature (like the code Copy button or clickable tasks): add it to
  "Features only this app has";
- a Mermaid update: compare the diagram types in the new `mermaid.min.js` (look for `detector` functions) with the
  "Mermaid diagrams" section and add a source + diagram example for each new type.

Before committing, render every ` ```mermaid ` block of the page with the bundled `mermaid.min.js` (for example in
headless Chromium, with the same `mermaid.initialize` settings as `Assets/Mermaid/MermaidHost.html`) and check that none fails.
