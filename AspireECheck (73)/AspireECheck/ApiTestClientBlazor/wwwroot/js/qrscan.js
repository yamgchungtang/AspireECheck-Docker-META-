// Camera-frame-capture helper for 'Pay You' QR scanning (PayYou.razor). All actual QR decoding
// happens server-side in C# (Services/QrCodeHelper.cs, via ZXing.Net) - this file only starts the
// camera, grabs the current frame onto a <canvas>, and hands the PNG back as a data URL. No
// third-party JS QR-decoding library is loaded, matching this project's existing minimal-custom-JS
// style (see webauthn.js's own doc comment).
(function () {
    var qrScanStreams = {};

    // Starts the device camera (rear/"environment" camera preferred on phones/tablets) and
    // attaches it to the <video> element identified by videoId. Throws if the browser/OS denies
    // camera access or no camera is available - the caller's try/catch in PayYou.razor surfaces
    // that as a status message.
    window.qrScanStart = async function (videoId) {
        var video = document.getElementById(videoId);
        if (!video) throw new Error("qrScanStart: element '" + videoId + "' not found.");
        var stream = await navigator.mediaDevices.getUserMedia({
            video: { facingMode: "environment" }
        });
        qrScanStreams[videoId] = stream;
        video.srcObject = stream;
        await video.play();
    };

    // Returns a "data:image/png;base64,...." string for the current video frame, or null if the
    // video has no usable frame yet (e.g. camera still starting up / not yet granted) - callers
    // just retry on the next poll rather than treating null as an error.
    window.qrScanCaptureFrame = function (videoId, canvasId) {
        var video = document.getElementById(videoId);
        var canvas = document.getElementById(canvasId);
        if (!video || !canvas || !video.videoWidth || !video.videoHeight) {
            return null;
        }
        canvas.width = video.videoWidth;
        canvas.height = video.videoHeight;
        var ctx = canvas.getContext("2d");
        ctx.drawImage(video, 0, 0, canvas.width, canvas.height);
        return canvas.toDataURL("image/png");
    };

    // Releases the camera (stops all tracks) and detaches it from the <video> element. Safe to
    // call even if qrScanStart was never called or already stopped.
    window.qrScanStop = function (videoId) {
        var stream = qrScanStreams[videoId];
        if (stream) {
            stream.getTracks().forEach(function (t) { t.stop(); });
            delete qrScanStreams[videoId];
        }
        var video = document.getElementById(videoId);
        if (video) {
            video.srcObject = null;
        }
    };
})();
