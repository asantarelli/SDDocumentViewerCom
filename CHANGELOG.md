# Changelog

All notable changes to SDDocumentViewerCom will be documented in this file.

## [1.0.4] - 2026-05-08

Actualización de Webview2

## [1.0.0] - 2026-01-29

### Added
- Initial release of SDDocumentViewerCom
- Multi-format document viewing support:
  - PDF documents (using PDF.js)
  - Images (PNG, JPG, GIF, BMP, WebP, SVG)
- Navigation controls:
  - First/Previous/Next/Last page buttons
  - Direct page number input
  - Keyboard navigation (Arrow keys, Page Up/Down, Home/End)
- Zoom controls:
  - Zoom In/Out buttons
  - Preset zoom levels (50%, 75%, 100%, 125%, 150%, 200%)
  - Fit to Width
  - Fit to Page
  - Keyboard shortcuts (Ctrl+Plus, Ctrl+Minus, Ctrl+0)
- Print functionality
- COM events for Clarion integration:
  - ControlReady
  - DocumentLoaded/DocumentLoadFailed
  - PageChanged
  - ZoomChanged
  - DocumentClosed
  - ErrorOccurred
- Status bar with document information
- Loading indicator overlay
- Error toast notifications
