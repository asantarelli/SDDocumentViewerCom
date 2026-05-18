using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;

namespace SDDocumentViewerCom
{
    /// <summary>
    /// Host object for JavaScript to C# communication.
    /// Exposed to JavaScript via window.chrome.webview.hostObjects.SDDocumentViewerComHost
    /// </summary>
    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.AutoDual)]
    public class SDDocumentViewerComHostObject
    {
        private readonly SDDocumentViewerComControl _control;

        public SDDocumentViewerComHostObject(SDDocumentViewerComControl control)
        {
            _control = control;
        }

        /// <summary>
        /// Called by JavaScript when document is loaded
        /// </summary>
        public void OnDocumentLoaded(string filePath, int totalPages)
        {
            _control.HandleDocumentLoaded(filePath, totalPages);
        }

        /// <summary>
        /// Called by JavaScript when page changes
        /// </summary>
        public void OnPageChanged(int pageNumber, int totalPages)
        {
            _control.HandlePageChanged(pageNumber, totalPages);
        }

        /// <summary>
        /// Called by JavaScript when zoom changes
        /// </summary>
        public void OnZoomChanged(int zoomPercent)
        {
            _control.HandleZoomChanged(zoomPercent);
        }

        /// <summary>
        /// Called by JavaScript to report errors
        /// </summary>
        public void OnError(string errorMessage)
        {
            _control.SetError(errorMessage);
        }

        /// <summary>
        /// General message handler from JavaScript
        /// </summary>
        public void SendMessage(string message)
        {
            try
            {
                _control.HandleHostObjectMessage(message);
            }
            catch (Exception ex)
            {
                _control.SetError($"SendMessage error: {ex.Message}");
            }
        }

        /// <summary>
        /// Get control state as JSON
        /// </summary>
        public string GetData()
        {
            try
            {
                return _control.GetControlData();
            }
            catch (Exception ex)
            {
                _control.SetError($"GetData error: {ex.Message}");
                return string.Empty;
            }
        }
    }

    /// <summary>
    /// Multi-format Document Viewer COM Control for Clarion.
    /// Supports PDF, images (PNG, JPG, GIF, BMP, WebP, SVG), text, HTML, and video using WebView2.
    /// </summary>
    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.None)]
    [Guid("5DA7E3A6-8A4F-4905-8193-2B9B49A93534")]
    [ComSourceInterfaces(typeof(ISDDocumentViewerComControlEvents))]
    [ProgId("SDDocumentViewerCom.SDDocumentViewerComControl")]
    public partial class SDDocumentViewerComControl : UserControl, ISDDocumentViewerComControl
    {
        #region Fields

        private WebView2 _webView;
        private SDDocumentViewerComHostObject _hostObject;
        private bool _isReady;
        private bool _isJavaScriptReady;
        private string _lastError;
        private string _currentSource;
        private int _currentPage;
        private int _totalPages;
        private int _zoomLevel;
        private bool _isInitialized;
        private string _pendingDocumentPath;
        private string _pendingDocumentUrl;

        #endregion

        #region COM Event Delegates

        public delegate void ControlReadyDelegate();
        public delegate void ErrorOccurredDelegate(string errorMessage);
        public delegate void DocumentLoadedDelegate(string filePath, int totalPages);
        public delegate void DocumentLoadFailedDelegate(string filePath, string errorMessage);
        public delegate void PageChangedDelegate(int pageNumber, int totalPages);
        public delegate void ZoomChangedDelegate(int zoomPercent);
        public delegate void DocumentClosedDelegate();
        public delegate void NavigationCompletedDelegate(string url, bool success);

        #endregion

        #region COM Events

        public event ControlReadyDelegate ControlReady;
        public event ErrorOccurredDelegate ErrorOccurred;
        public event DocumentLoadedDelegate DocumentLoaded;
        public event DocumentLoadFailedDelegate DocumentLoadFailed;
        public event PageChangedDelegate PageChanged;
        public event ZoomChangedDelegate ZoomChanged;
        public event DocumentClosedDelegate DocumentClosed;
        public event NavigationCompletedDelegate NavigationCompleted;

        #endregion

        #region Constructor

        /// <summary>
        /// Constructor must be parameterless for COM.
        /// CRITICAL: DO NOT create child controls here - use OnHandleCreated.
        /// </summary>
        public SDDocumentViewerComControl()
        {
            _isReady = false;
            _isJavaScriptReady = false;
            _lastError = string.Empty;
            _currentSource = string.Empty;
            _currentPage = 0;
            _totalPages = 0;
            _zoomLevel = 100;
            _isInitialized = false;
            _pendingDocumentPath = null;
            _pendingDocumentUrl = null;

            Size = new Size(800, 600);
            DoubleBuffered = true;
        }

        /// <summary>
        /// Override OnHandleCreated to create WebView2 control.
        /// This is the ONLY safe place for Controls.Add() in COM controls.
        /// </summary>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            if (!DesignMode && !_isInitialized)
            {
                BackColor = Color.White;
                InitializeWebView2Async();
            }
        }

        #endregion

        #region WebView2 Initialization

        private async void InitializeWebView2Async()
        {
            try
            {
                if (_isInitialized)
                    return;

                _isInitialized = true;

                _webView = new WebView2
                {
                    Dock = DockStyle.Fill
                };

                var env = await CoreWebView2Environment.CreateAsync(null, null, null);
                await _webView.EnsureCoreWebView2Async(env);

                _webView.CoreWebView2.Settings.IsScriptEnabled = true;
                _webView.CoreWebView2.Settings.AreDefaultScriptDialogsEnabled = true;
                _webView.CoreWebView2.Settings.IsWebMessageEnabled = true;
                _webView.CoreWebView2.Settings.AreDevToolsEnabled = true;

                // Set up virtual host mapping for local content
                string wwwrootPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot");
                _webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                    "localapp.clarioncontrols",
                    wwwrootPath,
                    CoreWebView2HostResourceAccessKind.Allow);

                // Create and register host object
                _hostObject = new SDDocumentViewerComHostObject(this);
                _webView.CoreWebView2.AddHostObjectToScript("SDDocumentViewerComHost", _hostObject);

                // Wire up events
                _webView.CoreWebView2.NavigationCompleted += CoreWebView2_NavigationCompleted;
                _webView.CoreWebView2.WebMessageReceived += CoreWebView2_WebMessageReceived;

                Controls.Add(_webView);

                // Navigate to the document viewer page
                // Note: _isReady will be set to true when JavaScript sends "ready" message
                _webView.CoreWebView2.Navigate("https://localapp.clarioncontrols/controls/sddocumentviewercom/index.html");
            }
            catch (Exception ex)
            {
                _lastError = $"WebView2 initialization failed: {ex.Message}";
                RaiseErrorOccurred(_lastError);
            }
        }

        #endregion

        #region WebView2 Event Handlers

        private void CoreWebView2_NavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            try
            {
                _currentSource = _webView.Source?.ToString() ?? string.Empty;
                RaiseNavigationCompleted(_currentSource, e.IsSuccess);

                if (!e.IsSuccess)
                {
                    _lastError = $"Navigation failed with status: {e.WebErrorStatus}";
                    RaiseErrorOccurred(_lastError);
                }
            }
            catch { }
        }

        private void CoreWebView2_WebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                string message = e.TryGetWebMessageAsString();
                HandleWebMessage(message);
            }
            catch (Exception ex)
            {
                SetError($"WebMessage error: {ex.Message}");
            }
        }

        #endregion

        #region Message Handling

        private class WebMessage
        {
            public string type { get; set; }
            public string error { get; set; }
            public string filePath { get; set; }
            public int pageNumber { get; set; }
            public int totalPages { get; set; }
            public int zoomPercent { get; set; }
        }

        internal void HandleWebMessage(string message)
        {
            try
            {
                if (string.IsNullOrEmpty(message))
                    return;

                var msg = JsonConvert.DeserializeObject<WebMessage>(message);
                if (msg == null) return;

                switch (msg.type ?? string.Empty)
                {
                    case "ready":
                        HandleJavaScriptReady();
                        break;

                    case "documentLoaded":
                        HandleDocumentLoaded(msg.filePath, msg.totalPages);
                        break;

                    case "pageChanged":
                        HandlePageChanged(msg.pageNumber, msg.totalPages);
                        break;

                    case "zoomChanged":
                        HandleZoomChanged(msg.zoomPercent);
                        break;

                    case "error":
                        SetError(msg.error ?? "Unknown error");
                        break;
                }
            }
            catch (Exception ex)
            {
                SetError($"Message parse error: {ex.Message}");
            }
        }

        internal void HandleHostObjectMessage(string message)
        {
            try
            {
                HandleWebMessage(message);
            }
            catch (Exception ex)
            {
                SetError($"Host object message error: {ex.Message}");
            }
        }

        /// <summary>
        /// Called when JavaScript sends "ready" message - control is now fully operational
        /// </summary>
        private void HandleJavaScriptReady()
        {
            if (_isJavaScriptReady)
                return;

            _isJavaScriptReady = true;
            _isReady = true;

            // Raise ControlReady event now that everything is initialized
            RaiseControlReady();

            // Process any pending document load
            if (!string.IsNullOrEmpty(_pendingDocumentPath))
            {
                string path = _pendingDocumentPath;
                _pendingDocumentPath = null;
                LoadDocument(path);
            }
            else if (!string.IsNullOrEmpty(_pendingDocumentUrl))
            {
                string url = _pendingDocumentUrl;
                _pendingDocumentUrl = null;
                LoadFromUrl(url);
            }
        }

        internal void HandleDocumentLoaded(string filePath, int totalPages)
        {
            _currentSource = filePath;
            _totalPages = totalPages;
            _currentPage = totalPages > 0 ? 1 : 0;
            RaiseDocumentLoaded(filePath, totalPages);
        }

        internal void HandlePageChanged(int pageNumber, int totalPages)
        {
            _currentPage = pageNumber;
            _totalPages = totalPages;
            RaisePageChanged(pageNumber, totalPages);
        }

        internal void HandleZoomChanged(int zoomPercent)
        {
            _zoomLevel = zoomPercent;
            RaiseZoomChanged(zoomPercent);
        }

        internal string GetControlData()
        {
            try
            {
                var data = new
                {
                    isReady = _isReady,
                    source = _currentSource,
                    currentPage = _currentPage,
                    totalPages = _totalPages,
                    zoomLevel = _zoomLevel,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                return JsonConvert.SerializeObject(data);
            }
            catch (Exception ex)
            {
                SetError($"GetControlData error: {ex.Message}");
                return "{}";
            }
        }

        #endregion

        #region ISDDocumentViewerComControl Properties

        [ComVisible(true)]
        [Description("Gets whether WebView2 is ready")]
        public bool IsReady => _isReady;

        [ComVisible(true)]
        [Description("Gets the last error message")]
        public string LastError => _lastError ?? string.Empty;

        [ComVisible(true)]
        [Description("Gets the current document path or URL")]
        public string Source => _currentSource ?? string.Empty;

        [ComVisible(true)]
        [Description("Gets the current page number")]
        public int CurrentPage => _currentPage;

        [ComVisible(true)]
        [Description("Gets the total number of pages")]
        public int TotalPages => _totalPages;

        [ComVisible(true)]
        [Description("Gets the current zoom level")]
        public int ZoomLevel => _zoomLevel;

        #endregion

        #region Getter/Setter Methods

        [ComVisible(true)]
        [Description("Gets the current zoom level")]
        public int GetZoomLevel()
        {
            return _zoomLevel;
        }

        [ComVisible(true)]
        [Description("Sets the zoom level")]
        public void SetZoomLevel(int zoomPercent)
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                if (zoomPercent < 10 || zoomPercent > 500)
                {
                    SetError("Zoom must be between 10 and 500");
                    return;
                }

                _zoomLevel = zoomPercent;
                ExecuteScript($"setZoom({zoomPercent})");
            }
            catch (Exception ex)
            {
                SetError($"SetZoomLevel error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Gets the current page number")]
        public int GetCurrentPage()
        {
            return _currentPage;
        }

        [ComVisible(true)]
        [Description("Sets the current page number")]
        public void SetCurrentPage(int pageNumber)
        {
            GoToPage(pageNumber);
        }

        #endregion

        #region Document Methods

        [ComVisible(true)]
        [Description("Loads a document from a file path")]
        public void LoadDocument(string filePath)
        {
            try
            {
                if (string.IsNullOrEmpty(filePath))
                {
                    SetError("File path cannot be empty");
                    return;
                }

                if (!File.Exists(filePath))
                {
                    SetError($"File not found: {filePath}");
                    RaiseDocumentLoadFailed(filePath, "File not found");
                    return;
                }

                // If JavaScript not ready yet, queue the document for loading
                if (!_isJavaScriptReady || _webView == null)
                {
                    _pendingDocumentPath = filePath;
                    _pendingDocumentUrl = null;
                    return;
                }

                // Determine document type by extension
                string extension = Path.GetExtension(filePath).ToLowerInvariant();
                string docType = GetDocumentType(extension);

                if (string.IsNullOrEmpty(docType))
                {
                    SetError($"Unsupported file format: {extension}");
                    RaiseDocumentLoadFailed(filePath, "Unsupported file format");
                    return;
                }

                // Read file and convert to base64
                byte[] fileBytes = File.ReadAllBytes(filePath);
                string base64Data = Convert.ToBase64String(fileBytes);

                // Store current source
                _currentSource = filePath;

                // Escape the file path for JavaScript
                string escapedPath = filePath.Replace("\\", "\\\\").Replace("'", "\\'");

                // Send to JavaScript with base64 data
                ExecuteScript($"loadDocumentFromBase64('{escapedPath}', '{docType}', '{base64Data}')");
            }
            catch (Exception ex)
            {
                SetError($"LoadDocument error: {ex.Message}");
                RaiseDocumentLoadFailed(filePath, ex.Message);
            }
        }

        /// <summary>
        /// Gets the document type from file extension
        /// </summary>
        private string GetDocumentType(string extension)
        {
            switch (extension)
            {
                case ".pdf":
                    return "pdf";
                case ".png":
                case ".jpg":
                case ".jpeg":
                case ".gif":
                case ".bmp":
                case ".webp":
                case ".svg":
                    return "image";
                case ".txt":
                    return "text";
                case ".html":
                case ".htm":
                    return "html";
                case ".mp4":
                case ".webm":
                case ".ogg":
                    return "video";
                default:
                    return null;
            }
        }

        [ComVisible(true)]
        [Description("Loads a document from a URL")]
        public void LoadFromUrl(string url)
        {
            try
            {
                if (string.IsNullOrEmpty(url))
                {
                    SetError("URL cannot be empty");
                    return;
                }

                // If JavaScript not ready yet, queue the URL for loading
                if (!_isJavaScriptReady || _webView == null)
                {
                    _pendingDocumentUrl = url;
                    _pendingDocumentPath = null;
                    return;
                }

                string escapedUrl = url.Replace("'", "\\'");
                ExecuteScript($"loadFromUrl('{escapedUrl}')");
            }
            catch (Exception ex)
            {
                SetError($"LoadFromUrl error: {ex.Message}");
                RaiseDocumentLoadFailed(url, ex.Message);
            }
        }

        [ComVisible(true)]
        [Description("Closes the current document")]
        public void CloseDocument()
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                _currentSource = string.Empty;
                _currentPage = 0;
                _totalPages = 0;
                ExecuteScript("closeDocument()");
                RaiseDocumentClosed();
            }
            catch (Exception ex)
            {
                SetError($"CloseDocument error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Prints the current document")]
        public void Print()
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                ExecuteScript("printDocument()");
            }
            catch (Exception ex)
            {
                SetError($"Print error: {ex.Message}");
            }
        }

        #endregion

        #region Navigation Methods

        [ComVisible(true)]
        [Description("Navigate to first page")]
        public void GoToFirstPage()
        {
            GoToPage(1);
        }

        [ComVisible(true)]
        [Description("Navigate to last page")]
        public void GoToLastPage()
        {
            GoToPage(_totalPages);
        }

        [ComVisible(true)]
        [Description("Navigate to next page")]
        public void GoToNextPage()
        {
            if (_currentPage < _totalPages)
            {
                GoToPage(_currentPage + 1);
            }
        }

        [ComVisible(true)]
        [Description("Navigate to previous page")]
        public void GoToPreviousPage()
        {
            if (_currentPage > 1)
            {
                GoToPage(_currentPage - 1);
            }
        }

        [ComVisible(true)]
        [Description("Navigate to specific page")]
        public void GoToPage(int pageNumber)
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                if (pageNumber < 1 || pageNumber > _totalPages)
                {
                    SetError($"Page number must be between 1 and {_totalPages}");
                    return;
                }

                ExecuteScript($"goToPage({pageNumber})");
            }
            catch (Exception ex)
            {
                SetError($"GoToPage error: {ex.Message}");
            }
        }

        #endregion

        #region Zoom Methods

        [ComVisible(true)]
        [Description("Zoom in")]
        public void ZoomIn()
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                ExecuteScript("zoomIn()");
            }
            catch (Exception ex)
            {
                SetError($"ZoomIn error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Zoom out")]
        public void ZoomOut()
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                ExecuteScript("zoomOut()");
            }
            catch (Exception ex)
            {
                SetError($"ZoomOut error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Fit document width to viewer")]
        public void FitToWidth()
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                ExecuteScript("fitToWidth()");
            }
            catch (Exception ex)
            {
                SetError($"FitToWidth error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Fit entire page to viewer")]
        public void FitToPage()
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                ExecuteScript("fitToPage()");
            }
            catch (Exception ex)
            {
                SetError($"FitToPage error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Reset zoom to 100%")]
        public void ResetZoom()
        {
            SetZoomLevel(100);
        }

        #endregion

        #region Utility Methods

        [ComVisible(true)]
        [Description("Refresh the current view")]
        public new void Refresh()
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                _webView.CoreWebView2.Reload();
            }
            catch (Exception ex)
            {
                SetError($"Refresh error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Execute JavaScript code")]
        public async void ExecuteScript(string script)
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                if (string.IsNullOrEmpty(script))
                {
                    SetError("Script cannot be empty");
                    return;
                }

                await _webView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch (Exception ex)
            {
                SetError($"ExecuteScript error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Post a message to JavaScript")]
        public void PostMessage(string message)
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                if (string.IsNullOrEmpty(message))
                {
                    SetError("Message cannot be empty");
                    return;
                }

                _webView.CoreWebView2.PostWebMessageAsString(message);
            }
            catch (Exception ex)
            {
                SetError($"PostMessage error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Shows control name and version information")]
        public void About()
        {
            try
            {
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                var name = assembly.GetName().Name;
                var version = assembly.GetName().Version;
                var versionStr = $"{version.Major}.{version.Minor}.{version.Build}";

                MessageBox.Show(
                    $"{name}\nVersion: {versionStr}\n\nMulti-format Document Viewer\nSupports: PDF, Images, Office Documents\n\nWebView2 Runtime: {CoreWebView2Environment.GetAvailableBrowserVersionString()}",
                    "About",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch { }
        }

        #endregion

        #region Helper Methods

        internal void SetError(string error)
        {
            _lastError = error ?? string.Empty;
            RaiseErrorOccurred(_lastError);
        }

        #endregion

        #region Event Raising Methods

        private void RaiseControlReady()
        {
            if (ControlReady != null)
            {
                try { ControlReady(); }
                catch { }
            }
        }

        private void RaiseErrorOccurred(string errorMessage)
        {
            if (ErrorOccurred != null)
            {
                try { ErrorOccurred(errorMessage ?? string.Empty); }
                catch { }
            }
        }

        private void RaiseDocumentLoaded(string filePath, int totalPages)
        {
            if (DocumentLoaded != null)
            {
                try { DocumentLoaded(filePath ?? string.Empty, totalPages); }
                catch { }
            }
        }

        private void RaiseDocumentLoadFailed(string filePath, string errorMessage)
        {
            if (DocumentLoadFailed != null)
            {
                try { DocumentLoadFailed(filePath ?? string.Empty, errorMessage ?? string.Empty); }
                catch { }
            }
        }

        private void RaisePageChanged(int pageNumber, int totalPages)
        {
            if (PageChanged != null)
            {
                try { PageChanged(pageNumber, totalPages); }
                catch { }
            }
        }

        private void RaiseZoomChanged(int zoomPercent)
        {
            if (ZoomChanged != null)
            {
                try { ZoomChanged(zoomPercent); }
                catch { }
            }
        }

        private void RaiseDocumentClosed()
        {
            if (DocumentClosed != null)
            {
                try { DocumentClosed(); }
                catch { }
            }
        }

        private void RaiseNavigationCompleted(string url, bool success)
        {
            if (NavigationCompleted != null)
            {
                try { NavigationCompleted(url ?? string.Empty, success); }
                catch { }
            }
        }

        #endregion

        #region Cleanup

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_webView != null)
                {
                    _webView.Dispose();
                    _webView = null;
                }
            }

            base.Dispose(disposing);
        }

        #endregion
    }
}
