# SDDocumentViewerCom

Multi-format Document Viewer COM Control for Clarion, powered by Microsoft WebView2.

## Features

- **PDF** rendering via PDF.js
- **Images**: PNG, JPG/JPEG, GIF, BMP, WebP, SVG
- **Text files**: TXT
- **HTML files**: HTML, HTM
- **Video**: MP4, WebM, OGG
- Page navigation (First / Previous / Next / Last, direct page input)
- Zoom controls: 50%–200%, Fit to Width, Fit to Page
- Keyboard shortcuts: Arrow keys, Page Up/Down, Home/End, Ctrl+Plus/Minus/0
- Print support
- Status bar with document info
- Loading indicator and error notifications
- Registration-Free COM (RegFree) — no Windows registry entries required

## Requirements

- Clarion 11 or later (32-bit / x86)
- .NET Framework 4.7.2
- Microsoft WebView2 Runtime (x86)
- Windows 10 or Windows 11

## Installation

1. Copy `SDDocumentViewerCom.dll` and all dependency DLLs to your Clarion `accessory\bin\` folder.
2. Copy `SDDocumentViewerCom.manifest` to your Clarion `accessory\resources\` folder.
3. Copy the `wwwroot\` folder to your Clarion `accessory\resources\wwwroot\`.
4. Reference the control in your application manifest (see below).

### Application Manifest

Add this dependency to your application's `.manifest` file:

```xml
<dependency>
  <dependentAssembly>
    <assemblyIdentity
        name="SDDocumentViewerCom"
        version="1.0.4.0"
        processorArchitecture="x86"
        type="win32"/>
  </dependentAssembly>
</dependency>
```

## COM Interface

### ProgID

```
SDDocumentViewerCom.SDDocumentViewerComControl
```

### Properties

| Property | Type | Description |
|---|---|---|
| `IsReady` | Boolean | `TRUE` when WebView2 is fully initialized |
| `LastError` | String | Last error message |
| `Source` | String | Current document path or URL |
| `CurrentPage` | Long | Current page number (1-based) |
| `TotalPages` | Long | Total pages in the document |
| `ZoomLevel` | Long | Current zoom percentage |

### Methods — Document

| Method | Parameters | Description |
|---|---|---|
| `LoadDocument(filePath)` | String | Load a document from a local file path |
| `LoadFromUrl(url)` | String | Load a document from a URL |
| `CloseDocument()` | — | Close the current document |
| `Print()` | — | Print the current document |

### Methods — Navigation

| Method | Parameters | Description |
|---|---|---|
| `GoToFirstPage()` | — | Navigate to the first page |
| `GoToLastPage()` | — | Navigate to the last page |
| `GoToNextPage()` | — | Navigate to the next page |
| `GoToPreviousPage()` | — | Navigate to the previous page |
| `GoToPage(pageNumber)` | Long | Navigate to a specific page (1-based) |
| `GetCurrentPage()` | — | Get current page number |
| `SetCurrentPage(pageNumber)` | Long | Navigate to a specific page |

### Methods — Zoom

| Method | Parameters | Description |
|---|---|---|
| `ZoomIn()` | — | Zoom in |
| `ZoomOut()` | — | Zoom out |
| `FitToWidth()` | — | Fit document width to viewer |
| `FitToPage()` | — | Fit entire page to viewer |
| `ResetZoom()` | — | Reset zoom to 100% |
| `SetZoomLevel(zoomPercent)` | Long | Set zoom level (10–500) |
| `GetZoomLevel()` | — | Get current zoom level |

### Methods — Utility

| Method | Parameters | Description |
|---|---|---|
| `Refresh()` | — | Reload the current view |
| `ExecuteScript(script)` | String | Execute JavaScript in the WebView2 context |
| `PostMessage(message)` | String | Post a message string to JavaScript |
| `About()` | — | Show version info dialog |

### Events

| Event | Parameters | Description |
|---|---|---|
| `ControlReady` | — | WebView2 initialized and ready |
| `DocumentLoaded(filePath, totalPages)` | String, Long | Document loaded successfully |
| `DocumentLoadFailed(filePath, errorMessage)` | String, String | Document failed to load |
| `PageChanged(pageNumber, totalPages)` | Long, Long | Current page changed |
| `ZoomChanged(zoomPercent)` | Long | Zoom level changed |
| `DocumentClosed` | — | Document closed |
| `ErrorOccurred(errorMessage)` | String | An error occurred |
| `NavigationCompleted(url, success)` | String, Boolean | URL navigation completed |

## GUIDs (Reference)

| Component | GUID |
|---|---|
| TypeLib | `671A2FE7-DF13-44EA-91F3-B85468230F9E` |
| Interface | `55667938-583D-4059-BA98-04AECA227886` |
| Events | `BB53DBB2-1179-4DE8-9F68-301F2145071B` |
| Class | `5DA7E3A6-8A4F-4905-8193-2B9B49A93534` |

## Changelog

See [CHANGELOG.md](CHANGELOG.md).

## ☕ ¿Te fue útil?

Si esta herramienta te ahorró tiempo, podés invitarme un café:

[![Donar con PayPal](https://www.paypalobjects.com/es_ES/i/btn/btn_donate_LG.gif)](https://www.paypal.com/donate/?business=informacion@sdigitales.com.ar)

## License

MIT License — see [LICENSE](LICENSE).
