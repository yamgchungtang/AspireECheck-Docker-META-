// 下載檔案
window.downloadFile = function (fileName, base64String, contentType) {
    const link = document.createElement('a');
    link.download = fileName;
    link.href = `data:${contentType};base64,${base64String}`;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
};

// 列印圖片
window.printImage = function (dataUrl) {
    const printWindow = window.open('', '_blank');
    if (printWindow) {
        printWindow.document.write(`
            <!DOCTYPE html>
            <html>
            <head>
                <title>列印支票</title>
                <style>
                    body { margin: 0; padding: 0; }
                    img { width: 100%; height: auto; }
                    @media print {
                        body { margin: 0; }
                        img { page-break-after: always; }
                    }
                </style>
            </head>
            <body onload="window.print(); window.close();">
                <img src="${dataUrl}" />
            </body>
            </html>
        `);
        printWindow.document.close();
    }
};