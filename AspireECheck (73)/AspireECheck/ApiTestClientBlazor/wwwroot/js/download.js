// Minimal browser-download helper for 'Pay Me' (PayMe.razor): triggers the browser's native
// file-save for a base64-encoded file produced server-side (QRCoder PNG bytes, via
// Services/QrCodeHelper.cs). Matches this project's existing minimal-custom-JS style (see
// webauthn.js's own doc comment) rather than pulling in a third-party download/FileSaver library.
(function () {
    window.downloadBase64File = function (base64, fileName, mimeType) {
        var link = document.createElement("a");
        link.href = "data:" + mimeType + ";base64," + base64;
        link.download = fileName;
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
    };

    // Copies plain text to the clipboard (used by PayMe.razor's QR-content debug viewer so the
    // JSON can be copied without relying on selecting text inside a read-only textarea). Requires
    // a secure context (https or localhost) - returns false rather than throwing if unavailable,
    // so the caller can fall back to telling the user to select the text manually.
    window.copyTextToClipboard = async function (text) {
        try {
            await navigator.clipboard.writeText(text);
            return true;
        } catch (e) {
            return false;
        }
    };

    // Coarse client-device-type label for PayMe.razor's "indicate what type of device" display.
    // navigator.platform is deprecated but still present/accurate enough in every browser that
    // matters here; this is a label for the user, not a security or feature-gating decision.
    window.detectDeviceType = function () {
        var ua = navigator.userAgent || "";
        var platform = navigator.platform || "";
        var isAppleTouch = /Mac/.test(platform) && navigator.maxTouchPoints > 1; // iPadOS reports as "MacIntel"
        if (/iPhone/.test(ua)) return "iPhone";
        if (/iPad/.test(ua) || isAppleTouch) return "iPad";
        if (/Android/.test(ua)) return "Android";
        if (/Win/.test(platform) || /Windows/.test(ua)) return "Windows";
        if (/Mac/.test(platform)) return "Mac";
        if (/Linux/.test(platform)) return "Linux";
        return "未知裝置";
    };

    // Whether this browser supports the File System Access API's showSaveFilePicker - the only
    // way a web page can open a native "Save As" dialog (as opposed to downloadBase64File's
    // silent save straight to the browser's configured Downloads folder). Chromium-based browsers
    // (Edge, Chrome) support it on desktop OSes; Safari and Firefox currently do not.
    window.canSaveFileToDesktop = function () {
        return typeof window.showSaveFilePicker === "function";
    };

    // Opens a native "Save As" dialog defaulting to the Desktop folder (startIn: "desktop" is a
    // File System Access API well-known-directory name) and writes the given base64 PNG bytes to
    // wherever the user confirms. This cannot silently place a file on the desktop without the
    // user clicking "Save" - no web API allows that, by design - but starting the dialog AT the
    // desktop folder makes it a one-click confirmation instead of a manual move afterwards.
    // Returns false (not an error) if the user cancels the dialog, so the caller can tell the two
    // apart; rethrows anything else for the caller to report.
    window.savePngToDesktop = async function (base64, fileName) {
        try {
            var handle = await window.showSaveFilePicker({
                suggestedName: fileName,
                startIn: "desktop",
                types: [{ description: "PNG Image", accept: { "image/png": [".png"] } }],
            });
            var binary = atob(base64);
            var bytes = new Uint8Array(binary.length);
            for (var i = 0; i < binary.length; i++) {
                bytes[i] = binary.charCodeAt(i);
            }
            var writable = await handle.createWritable();
            await writable.write(bytes);
            await writable.close();
            return true;
        } catch (e) {
            if (e && e.name === "AbortError") {
                return false;
            }
            throw e;
        }
    };
})();
