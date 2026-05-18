using System;
using System.Runtime.InteropServices;

namespace SDDocumentViewerCom
{
    /// <summary>
    /// Main COM interface for the SDDocumentViewerCom Control.
    /// Multi-format document viewer supporting PDF, images, and Office documents.
    /// </summary>
    [ComVisible(true)]
    [Guid("55667938-583D-4059-BA98-04AECA227886")]
    [InterfaceType(ComInterfaceType.InterfaceIsDual)]
    public interface ISDDocumentViewerComControl
    {
        #region Properties

        /// <summary>
        /// Gets whether WebView2 is fully initialized and ready.
        /// </summary>
        [DispId(1)]
        bool IsReady { get; }

        /// <summary>
        /// Gets the last error message.
        /// </summary>
        [DispId(2)]
        string LastError { get; }

        /// <summary>
        /// Gets the current document path or URL.
        /// </summary>
        [DispId(3)]
        string Source { get; }

        /// <summary>
        /// Gets the current page number (1-based).
        /// </summary>
        [DispId(4)]
        int CurrentPage { get; }

        /// <summary>
        /// Gets the total number of pages in the document.
        /// </summary>
        [DispId(5)]
        int TotalPages { get; }

        /// <summary>
        /// Gets the current zoom level (percentage, e.g., 100 = 100%).
        /// </summary>
        [DispId(6)]
        int ZoomLevel { get; }

        #endregion

        #region Getter/Setter Methods

        /// <summary>
        /// Gets the current zoom level.
        /// </summary>
        /// <returns>Zoom percentage (e.g., 100 for 100%)</returns>
        [DispId(10)]
        int GetZoomLevel();

        /// <summary>
        /// Sets the zoom level.
        /// </summary>
        /// <param name="zoomPercent">Zoom percentage (10-500)</param>
        [DispId(11)]
        void SetZoomLevel(int zoomPercent);

        /// <summary>
        /// Gets the current page number.
        /// </summary>
        /// <returns>Current page (1-based)</returns>
        [DispId(12)]
        int GetCurrentPage();

        /// <summary>
        /// Sets the current page number.
        /// </summary>
        /// <param name="pageNumber">Page number to navigate to (1-based)</param>
        [DispId(13)]
        void SetCurrentPage(int pageNumber);

        #endregion

        #region Document Methods

        /// <summary>
        /// Loads a document from a file path.
        /// Supports PDF, images (PNG, JPG, GIF, BMP, WebP, SVG), text, HTML, and video files.
        /// </summary>
        /// <param name="filePath">Full path to the document file</param>
        [DispId(20)]
        void LoadDocument(string filePath);

        /// <summary>
        /// Loads a document from a URL.
        /// </summary>
        /// <param name="url">URL of the document</param>
        [DispId(21)]
        void LoadFromUrl(string url);

        /// <summary>
        /// Closes the current document and clears the viewer.
        /// </summary>
        [DispId(22)]
        void CloseDocument();

        /// <summary>
        /// Prints the current document.
        /// </summary>
        [DispId(23)]
        void Print();

        #endregion

        #region Navigation Methods

        /// <summary>
        /// Navigates to the first page of the document.
        /// </summary>
        [DispId(30)]
        void GoToFirstPage();

        /// <summary>
        /// Navigates to the last page of the document.
        /// </summary>
        [DispId(31)]
        void GoToLastPage();

        /// <summary>
        /// Navigates to the next page.
        /// </summary>
        [DispId(32)]
        void GoToNextPage();

        /// <summary>
        /// Navigates to the previous page.
        /// </summary>
        [DispId(33)]
        void GoToPreviousPage();

        /// <summary>
        /// Navigates to a specific page.
        /// </summary>
        /// <param name="pageNumber">Page number (1-based)</param>
        [DispId(34)]
        void GoToPage(int pageNumber);

        #endregion

        #region Zoom Methods

        /// <summary>
        /// Zooms in by a predefined increment.
        /// </summary>
        [DispId(40)]
        void ZoomIn();

        /// <summary>
        /// Zooms out by a predefined increment.
        /// </summary>
        [DispId(41)]
        void ZoomOut();

        /// <summary>
        /// Fits the document width to the viewer.
        /// </summary>
        [DispId(42)]
        void FitToWidth();

        /// <summary>
        /// Fits the entire page to the viewer.
        /// </summary>
        [DispId(43)]
        void FitToPage();

        /// <summary>
        /// Resets zoom to 100%.
        /// </summary>
        [DispId(44)]
        void ResetZoom();

        #endregion

        #region Utility Methods

        /// <summary>
        /// Refresh the current view.
        /// </summary>
        [DispId(50)]
        void Refresh();

        /// <summary>
        /// Execute JavaScript code in the viewer.
        /// </summary>
        /// <param name="script">JavaScript code to execute</param>
        [DispId(51)]
        void ExecuteScript(string script);

        /// <summary>
        /// Post a message to JavaScript.
        /// </summary>
        /// <param name="message">Message string (usually JSON)</param>
        [DispId(52)]
        void PostMessage(string message);

        /// <summary>
        /// Displays control name and version information.
        /// </summary>
        [DispId(53)]
        void About();

        #endregion
    }
}
