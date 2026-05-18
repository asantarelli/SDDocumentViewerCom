using System;
using System.Runtime.InteropServices;

namespace SDDocumentViewerCom
{
    /// <summary>
    /// COM event interface for the SDDocumentViewerCom Control.
    /// This defines all events that can be fired to Clarion.
    /// </summary>
    [ComVisible(true)]
    [InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
    [Guid("BB53DBB2-1179-4DE8-9F68-301F2145071B")]
    public interface ISDDocumentViewerComControlEvents
    {
        /// <summary>
        /// Fired when WebView2 is fully initialized and ready for use.
        /// </summary>
        [DispId(1)]
        void ControlReady();

        /// <summary>
        /// Fired when an error occurs.
        /// </summary>
        /// <param name="errorMessage">Description of the error</param>
        [DispId(2)]
        void ErrorOccurred(string errorMessage);

        /// <summary>
        /// Fired when a document is successfully loaded.
        /// </summary>
        /// <param name="filePath">Path or URL of the loaded document</param>
        /// <param name="totalPages">Total number of pages in the document</param>
        [DispId(3)]
        void DocumentLoaded(string filePath, int totalPages);

        /// <summary>
        /// Fired when document loading fails.
        /// </summary>
        /// <param name="filePath">Path or URL that failed to load</param>
        /// <param name="errorMessage">Description of the error</param>
        [DispId(4)]
        void DocumentLoadFailed(string filePath, string errorMessage);

        /// <summary>
        /// Fired when the current page changes.
        /// </summary>
        /// <param name="pageNumber">New current page number (1-based)</param>
        /// <param name="totalPages">Total number of pages</param>
        [DispId(5)]
        void PageChanged(int pageNumber, int totalPages);

        /// <summary>
        /// Fired when the zoom level changes.
        /// </summary>
        /// <param name="zoomPercent">New zoom percentage</param>
        [DispId(6)]
        void ZoomChanged(int zoomPercent);

        /// <summary>
        /// Fired when the document is closed.
        /// </summary>
        [DispId(7)]
        void DocumentClosed();

        /// <summary>
        /// Fired when navigation completes (for URL-based documents).
        /// </summary>
        /// <param name="url">The URL that was navigated to</param>
        /// <param name="success">Whether navigation succeeded</param>
        [DispId(8)]
        void NavigationCompleted(string url, bool success);
    }
}
