// SD Document Viewer Control JavaScript
// Multi-format document viewer supporting PDF, images, and Office documents

(function() {
    'use strict';

    // PDF.js worker configuration
    if (typeof pdfjsLib !== 'undefined') {
        pdfjsLib.GlobalWorkerOptions.workerSrc = 'https://cdnjs.cloudflare.com/ajax/libs/pdf.js/3.11.174/pdf.worker.min.js';
    }

    // Configuration
    const CONFIG = {
        controlName: 'SDDocumentViewerCom',
        debug: true,
        zoomStep: 25,
        minZoom: 10,
        maxZoom: 500,
        supportedFormats: {
            pdf: ['pdf'],
            image: ['png', 'jpg', 'jpeg', 'gif', 'bmp', 'webp', 'svg'],
            text: ['txt'],
            html: ['html', 'htm'],
            video: ['mp4', 'webm', 'ogg'],
            office: ['doc', 'docx', 'xls', 'xlsx', 'ppt', 'pptx']
        }
    };

    // State
    let state = {
        documentType: null,  // 'pdf', 'image', 'office', or null
        filePath: null,
        currentPage: 0,
        totalPages: 0,
        zoomLevel: 100,
        pdfDoc: null,
        isLoading: false
    };

    // DOM elements
    const elements = {
        viewerContent: null,
        emptyState: null,
        documentContainer: null,
        pdfCanvas: null,
        imageViewer: null,
        textViewer: null,
        htmlViewer: null,
        videoViewer: null,
        loadingOverlay: null,
        errorToast: null,
        pageInput: null,
        totalPages: null,
        zoomSelect: null,
        statusText: null,
        documentInfo: null,
        btnFirst: null,
        btnPrev: null,
        btnNext: null,
        btnLast: null,
        btnZoomIn: null,
        btnZoomOut: null,
        btnPrint: null
    };

    // Initialize DOM references
    function initElements() {
        elements.viewerContent = document.getElementById('viewerContent');
        elements.emptyState = document.getElementById('emptyState');
        elements.documentContainer = document.getElementById('documentContainer');
        elements.pdfCanvas = document.getElementById('pdfCanvas');
        elements.imageViewer = document.getElementById('imageViewer');
        elements.textViewer = document.getElementById('textViewer');
        elements.htmlViewer = document.getElementById('htmlViewer');
        elements.videoViewer = document.getElementById('videoViewer');
        elements.loadingOverlay = document.getElementById('loadingOverlay');
        elements.errorToast = document.getElementById('errorToast');
        elements.pageInput = document.getElementById('pageInput');
        elements.totalPages = document.getElementById('totalPages');
        elements.zoomSelect = document.getElementById('zoomSelect');
        elements.statusText = document.getElementById('statusText');
        elements.documentInfo = document.getElementById('documentInfo');
        elements.btnFirst = document.getElementById('btnFirst');
        elements.btnPrev = document.getElementById('btnPrev');
        elements.btnNext = document.getElementById('btnNext');
        elements.btnLast = document.getElementById('btnLast');
        elements.btnZoomIn = document.getElementById('btnZoomIn');
        elements.btnZoomOut = document.getElementById('btnZoomOut');
        elements.btnPrint = document.getElementById('btnPrint');
    }

    // Initialize event listeners
    function initEventListeners() {
        // Navigation
        elements.btnFirst.addEventListener('click', () => goToPage(1));
        elements.btnPrev.addEventListener('click', () => goToPage(state.currentPage - 1));
        elements.btnNext.addEventListener('click', () => goToPage(state.currentPage + 1));
        elements.btnLast.addEventListener('click', () => goToPage(state.totalPages));

        elements.pageInput.addEventListener('change', (e) => {
            const page = parseInt(e.target.value, 10);
            if (!isNaN(page)) {
                goToPage(page);
            }
        });

        elements.pageInput.addEventListener('keypress', (e) => {
            if (e.key === 'Enter') {
                const page = parseInt(e.target.value, 10);
                if (!isNaN(page)) {
                    goToPage(page);
                }
            }
        });

        // Zoom
        elements.btnZoomIn.addEventListener('click', () => zoomIn());
        elements.btnZoomOut.addEventListener('click', () => zoomOut());
        elements.zoomSelect.addEventListener('change', (e) => {
            const value = e.target.value;
            if (value === 'fit-width') {
                fitToWidth();
            } else if (value === 'fit-page') {
                fitToPage();
            } else {
                setZoom(parseInt(value, 10));
            }
        });

        // Print
        elements.btnPrint.addEventListener('click', () => printDocument());

        // Keyboard shortcuts
        document.addEventListener('keydown', handleKeyboard);
    }

    function handleKeyboard(e) {
        if (!state.documentType) return;

        switch (e.key) {
            case 'ArrowLeft':
            case 'PageUp':
                if (!e.ctrlKey) goToPage(state.currentPage - 1);
                break;
            case 'ArrowRight':
            case 'PageDown':
                if (!e.ctrlKey) goToPage(state.currentPage + 1);
                break;
            case 'Home':
                if (e.ctrlKey) goToPage(1);
                break;
            case 'End':
                if (e.ctrlKey) goToPage(state.totalPages);
                break;
            case '+':
            case '=':
                if (e.ctrlKey) {
                    e.preventDefault();
                    zoomIn();
                }
                break;
            case '-':
                if (e.ctrlKey) {
                    e.preventDefault();
                    zoomOut();
                }
                break;
            case '0':
                if (e.ctrlKey) {
                    e.preventDefault();
                    setZoom(100);
                }
                break;
        }
    }

    // C# communication
    function sendToCSharp(type, data) {
        const message = JSON.stringify({ type, ...data });

        // Try host object first
        if (typeof chrome !== 'undefined' && chrome.webview && chrome.webview.hostObjects) {
            try {
                chrome.webview.hostObjects.sync.SDDocumentViewerComHost.SendMessage(message);
                return;
            } catch (e) {
                if (CONFIG.debug) console.log('Host object not available, using postMessage');
            }
        }

        // Fallback to postMessage
        if (typeof chrome !== 'undefined' && chrome.webview) {
            chrome.webview.postMessage(message);
        }
    }

    function notifyDocumentLoaded(filePath, totalPages) {
        sendToCSharp('documentLoaded', { filePath, totalPages });
    }

    function notifyPageChanged(pageNumber, totalPages) {
        sendToCSharp('pageChanged', { pageNumber, totalPages });
    }

    function notifyZoomChanged(zoomPercent) {
        sendToCSharp('zoomChanged', { zoomPercent });
    }

    function notifyError(error) {
        sendToCSharp('error', { error });
    }

    // Utility functions
    function getFileExtension(filePath) {
        const match = filePath.match(/\.([^.]+)$/);
        return match ? match[1].toLowerCase() : '';
    }

    function getDocumentType(filePath) {
        const ext = getFileExtension(filePath);

        if (CONFIG.supportedFormats.pdf.includes(ext)) return 'pdf';
        if (CONFIG.supportedFormats.image.includes(ext)) return 'image';
        if (CONFIG.supportedFormats.office.includes(ext)) return 'office';

        return null;
    }

    function showLoading(show) {
        state.isLoading = show;
        elements.loadingOverlay.classList.toggle('active', show);
    }

    function showError(message) {
        elements.errorToast.textContent = message;
        elements.errorToast.classList.add('active');
        setTimeout(() => {
            elements.errorToast.classList.remove('active');
        }, 5000);
        notifyError(message);
    }

    function updateStatus(text) {
        elements.statusText.textContent = text;
    }

    function updateUI() {
        const hasDocument = state.documentType !== null;
        const isPdf = state.documentType === 'pdf';
        const isImage = state.documentType === 'image';
        const isVideo = state.documentType === 'video';
        const isText = state.documentType === 'text';
        const isHtml = state.documentType === 'html';
        const hasMultiplePages = state.totalPages > 1;
        const supportsZoom = isPdf || isImage; // Only PDF and images support zoom

        // Show/hide containers
        elements.emptyState.style.display = hasDocument ? 'none' : 'flex';
        elements.documentContainer.style.display = hasDocument ? 'block' : 'none';

        // Update navigation controls
        elements.btnFirst.disabled = !hasDocument || !hasMultiplePages || state.currentPage <= 1;
        elements.btnPrev.disabled = !hasDocument || !hasMultiplePages || state.currentPage <= 1;
        elements.btnNext.disabled = !hasDocument || !hasMultiplePages || state.currentPage >= state.totalPages;
        elements.btnLast.disabled = !hasDocument || !hasMultiplePages || state.currentPage >= state.totalPages;
        elements.pageInput.disabled = !hasDocument || !hasMultiplePages;
        elements.pageInput.value = state.currentPage || 1;
        elements.pageInput.max = state.totalPages;
        elements.totalPages.textContent = state.totalPages;

        // Update zoom controls (only for PDF and images)
        elements.zoomSelect.disabled = !hasDocument || !supportsZoom;
        elements.btnZoomIn.disabled = !hasDocument || !supportsZoom || state.zoomLevel >= CONFIG.maxZoom;
        elements.btnZoomOut.disabled = !hasDocument || !supportsZoom || state.zoomLevel <= CONFIG.minZoom;

        // Update zoom select value
        const zoomOptions = ['50', '75', '100', '125', '150', '200'];
        if (zoomOptions.includes(String(state.zoomLevel))) {
            elements.zoomSelect.value = String(state.zoomLevel);
        }

        // Update print button
        elements.btnPrint.disabled = !hasDocument;

        // Update document info
        if (hasDocument) {
            const fileName = state.filePath ? state.filePath.split(/[/\\]/).pop() : 'Document';
            elements.documentInfo.textContent = fileName;
        } else {
            elements.documentInfo.textContent = '';
        }
    }

    // Document loading
    window.loadDocument = async function(filePath) {
        if (CONFIG.debug) console.log('Loading document:', filePath);

        const docType = getDocumentType(filePath);
        if (!docType) {
            showError('Unsupported file format');
            return;
        }

        showLoading(true);
        updateStatus('Loading document...');

        try {
            // Close any existing document
            closeDocumentInternal();

            state.filePath = filePath;
            state.documentType = docType;

            switch (docType) {
                case 'pdf':
                    await loadPdf(filePath);
                    break;
                case 'image':
                    await loadImage(filePath);
                    break;
                case 'office':
                    showError('Office documents require Microsoft Office Viewer or conversion');
                    break;
            }

            updateUI();
            updateStatus('Document loaded');
            notifyDocumentLoaded(filePath, state.totalPages);

        } catch (error) {
            console.error('Error loading document:', error);
            showError('Failed to load document: ' + error.message);
            closeDocumentInternal();
        } finally {
            showLoading(false);
        }
    };

    window.loadFromUrl = async function(url) {
        if (CONFIG.debug) console.log('Loading from URL:', url);
        await window.loadDocument(url);
    };

    /**
     * Load document from base64 data (called from C#)
     * This is the preferred method as it bypasses WebView2 file:// restrictions
     */
    window.loadDocumentFromBase64 = async function(filePath, docType, base64Data) {
        if (CONFIG.debug) console.log('Loading document from base64:', filePath, 'type:', docType);

        showLoading(true);
        updateStatus('Loading document...');

        try {
            // Close any existing document
            closeDocumentInternal();

            state.filePath = filePath;
            state.documentType = docType;

            switch (docType) {
                case 'pdf':
                    await loadPdfFromBase64(base64Data);
                    break;
                case 'image':
                    await loadImageFromBase64(base64Data, filePath);
                    break;
                case 'text':
                    await loadTextFromBase64(base64Data);
                    break;
                case 'html':
                    await loadHtmlFromBase64(base64Data);
                    break;
                case 'video':
                    await loadVideoFromBase64(base64Data, filePath);
                    break;
                default:
                    showError('Unsupported document type: ' + docType);
                    return;
            }

            updateUI();
            updateStatus('Document loaded');
            notifyDocumentLoaded(filePath, state.totalPages);

        } catch (error) {
            console.error('Error loading document:', error);
            showError('Failed to load document: ' + error.message);
            closeDocumentInternal();
        } finally {
            showLoading(false);
        }
    };

    /**
     * Load PDF from base64 data
     */
    async function loadPdfFromBase64(base64Data) {
        // Convert base64 to Uint8Array
        const binaryString = atob(base64Data);
        const bytes = new Uint8Array(binaryString.length);
        for (let i = 0; i < binaryString.length; i++) {
            bytes[i] = binaryString.charCodeAt(i);
        }

        // Load PDF from binary data
        const loadingTask = pdfjsLib.getDocument({ data: bytes });
        state.pdfDoc = await loadingTask.promise;
        state.totalPages = state.pdfDoc.numPages;
        state.currentPage = 1;

        // Hide other viewers
        hideAllViewers();
        elements.pdfCanvas.style.display = 'block';

        await renderPdfPage(1);
    }

    /**
     * Load image from base64 data
     */
    async function loadImageFromBase64(base64Data, filePath) {
        return new Promise((resolve, reject) => {
            const img = elements.imageViewer;

            img.onload = () => {
                state.totalPages = 1;
                state.currentPage = 1;
                hideAllViewers();
                img.style.display = 'block';
                applyZoomToImage();
                resolve();
            };

            img.onerror = () => {
                reject(new Error('Failed to load image'));
            };

            // Determine MIME type from extension
            const ext = filePath.split('.').pop().toLowerCase();
            let mimeType = 'image/png';
            switch (ext) {
                case 'jpg':
                case 'jpeg':
                    mimeType = 'image/jpeg';
                    break;
                case 'gif':
                    mimeType = 'image/gif';
                    break;
                case 'bmp':
                    mimeType = 'image/bmp';
                    break;
                case 'webp':
                    mimeType = 'image/webp';
                    break;
                case 'svg':
                    mimeType = 'image/svg+xml';
                    break;
            }

            // Set image source as data URL
            img.src = `data:${mimeType};base64,${base64Data}`;
        });
    }

    /**
     * Load text file from base64 data
     */
    async function loadTextFromBase64(base64Data) {
        // Decode base64 to text
        const text = decodeBase64ToText(base64Data);

        // Hide other viewers
        hideAllViewers();

        // Show text viewer
        elements.textViewer.textContent = text;
        elements.textViewer.style.display = 'block';
        elements.documentContainer.classList.add('text-mode');

        state.totalPages = 1;
        state.currentPage = 1;
    }

    /**
     * Load HTML file from base64 data
     */
    async function loadHtmlFromBase64(base64Data) {
        // Decode base64 to HTML
        const html = decodeBase64ToText(base64Data);

        // Hide other viewers
        hideAllViewers();

        // Show HTML viewer in iframe
        elements.htmlViewer.srcdoc = html;
        elements.htmlViewer.style.display = 'block';
        elements.documentContainer.classList.add('html-mode');

        state.totalPages = 1;
        state.currentPage = 1;
    }

    /**
     * Load video file from base64 data
     */
    async function loadVideoFromBase64(base64Data, filePath) {
        return new Promise((resolve, reject) => {
            const video = elements.videoViewer;

            video.onloadedmetadata = () => {
                state.totalPages = 1;
                state.currentPage = 1;
                resolve();
            };

            video.onerror = () => {
                reject(new Error('Failed to load video'));
            };

            // Determine MIME type from extension
            const ext = filePath.split('.').pop().toLowerCase();
            let mimeType = 'video/mp4';
            switch (ext) {
                case 'webm':
                    mimeType = 'video/webm';
                    break;
                case 'ogg':
                    mimeType = 'video/ogg';
                    break;
            }

            // Hide other viewers
            hideAllViewers();

            // Set video source as data URL
            video.src = `data:${mimeType};base64,${base64Data}`;
            video.style.display = 'block';
            elements.documentContainer.classList.add('video-mode');
        });
    }

    /**
     * Decode base64 to UTF-8 text
     */
    function decodeBase64ToText(base64Data) {
        const binaryString = atob(base64Data);
        const bytes = new Uint8Array(binaryString.length);
        for (let i = 0; i < binaryString.length; i++) {
            bytes[i] = binaryString.charCodeAt(i);
        }
        const decoder = new TextDecoder('utf-8');
        return decoder.decode(bytes);
    }

    /**
     * Hide all viewer elements
     */
    function hideAllViewers() {
        elements.pdfCanvas.style.display = 'none';
        elements.imageViewer.style.display = 'none';
        elements.textViewer.style.display = 'none';
        elements.htmlViewer.style.display = 'none';
        elements.videoViewer.style.display = 'none';

        // Remove mode classes
        elements.documentContainer.classList.remove('text-mode', 'html-mode', 'video-mode');
    }

    async function loadPdf(filePath) {
        // Convert file path to URL for PDF.js
        let url = filePath;
        if (!filePath.startsWith('http') && !filePath.startsWith('file://')) {
            url = 'file:///' + filePath.replace(/\\/g, '/');
        }

        const loadingTask = pdfjsLib.getDocument(url);
        state.pdfDoc = await loadingTask.promise;
        state.totalPages = state.pdfDoc.numPages;
        state.currentPage = 1;

        elements.pdfCanvas.style.display = 'block';
        elements.imageViewer.style.display = 'none';

        await renderPdfPage(1);
    }

    async function renderPdfPage(pageNum) {
        if (!state.pdfDoc) return;

        const page = await state.pdfDoc.getPage(pageNum);
        const scale = state.zoomLevel / 100;
        const viewport = page.getViewport({ scale });

        const canvas = elements.pdfCanvas;
        const context = canvas.getContext('2d');

        canvas.height = viewport.height;
        canvas.width = viewport.width;

        const renderContext = {
            canvasContext: context,
            viewport: viewport
        };

        await page.render(renderContext).promise;
    }

    async function loadImage(filePath) {
        return new Promise((resolve, reject) => {
            const img = elements.imageViewer;

            img.onload = () => {
                state.totalPages = 1;
                state.currentPage = 1;
                elements.pdfCanvas.style.display = 'none';
                img.style.display = 'block';
                applyZoomToImage();
                resolve();
            };

            img.onerror = () => {
                reject(new Error('Failed to load image'));
            };

            // Convert file path to URL
            let url = filePath;
            if (!filePath.startsWith('http') && !filePath.startsWith('file://')) {
                url = 'file:///' + filePath.replace(/\\/g, '/');
            }
            img.src = url;
        });
    }

    function applyZoomToImage() {
        const scale = state.zoomLevel / 100;
        elements.imageViewer.style.transform = `scale(${scale})`;
        elements.imageViewer.style.transformOrigin = 'top left';
    }

    // Navigation
    window.goToPage = async function(pageNum) {
        if (!state.documentType) return;
        if (pageNum < 1 || pageNum > state.totalPages) return;
        if (pageNum === state.currentPage) return;

        state.currentPage = pageNum;

        if (state.documentType === 'pdf') {
            showLoading(true);
            try {
                await renderPdfPage(pageNum);
            } finally {
                showLoading(false);
            }
        }

        updateUI();
        notifyPageChanged(pageNum, state.totalPages);
    };

    window.goToFirstPage = function() {
        goToPage(1);
    };

    window.goToLastPage = function() {
        goToPage(state.totalPages);
    };

    window.goToNextPage = function() {
        goToPage(state.currentPage + 1);
    };

    window.goToPreviousPage = function() {
        goToPage(state.currentPage - 1);
    };

    // Zoom
    window.setZoom = async function(zoomPercent) {
        if (!state.documentType) return;

        zoomPercent = Math.max(CONFIG.minZoom, Math.min(CONFIG.maxZoom, zoomPercent));
        state.zoomLevel = zoomPercent;

        if (state.documentType === 'pdf') {
            showLoading(true);
            try {
                await renderPdfPage(state.currentPage);
            } finally {
                showLoading(false);
            }
        } else if (state.documentType === 'image') {
            applyZoomToImage();
        }

        updateUI();
        notifyZoomChanged(zoomPercent);
    };

    window.zoomIn = function() {
        setZoom(state.zoomLevel + CONFIG.zoomStep);
    };

    window.zoomOut = function() {
        setZoom(state.zoomLevel - CONFIG.zoomStep);
    };

    window.fitToWidth = async function() {
        if (!state.documentType || !state.pdfDoc) return;

        const page = await state.pdfDoc.getPage(state.currentPage);
        const viewport = page.getViewport({ scale: 1 });
        const containerWidth = elements.viewerContent.clientWidth - 40; // padding
        const scale = (containerWidth / viewport.width) * 100;

        setZoom(Math.floor(scale));
    };

    window.fitToPage = async function() {
        if (!state.documentType || !state.pdfDoc) return;

        const page = await state.pdfDoc.getPage(state.currentPage);
        const viewport = page.getViewport({ scale: 1 });
        const containerWidth = elements.viewerContent.clientWidth - 40;
        const containerHeight = elements.viewerContent.clientHeight - 40;

        const scaleW = containerWidth / viewport.width;
        const scaleH = containerHeight / viewport.height;
        const scale = Math.min(scaleW, scaleH) * 100;

        setZoom(Math.floor(scale));
    };

    window.resetZoom = function() {
        setZoom(100);
    };

    // Print
    window.printDocument = function() {
        if (!state.documentType) return;
        window.print();
    };

    // Close document
    function closeDocumentInternal() {
        if (state.pdfDoc) {
            state.pdfDoc.destroy();
            state.pdfDoc = null;
        }

        state.documentType = null;
        state.filePath = null;
        state.currentPage = 0;
        state.totalPages = 0;
        state.zoomLevel = 100;

        // Hide all viewers
        hideAllViewers();

        // Clear content
        elements.imageViewer.src = '';
        elements.textViewer.textContent = '';
        elements.htmlViewer.srcdoc = '';
        elements.videoViewer.src = '';
        elements.videoViewer.pause();

        updateUI();
    }

    window.closeDocument = function() {
        closeDocumentInternal();
        updateStatus('Ready');
        sendToCSharp('documentClosed', {});
    };

    // Initialize
    function init() {
        if (CONFIG.debug) console.log('Initializing ' + CONFIG.controlName);

        initElements();
        initEventListeners();
        updateUI();

        // Notify C# that we're ready
        sendToCSharp('ready', { controlName: CONFIG.controlName });

        updateStatus('Ready');
    }

    // Start when DOM is ready
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }

})();
