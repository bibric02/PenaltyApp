// Збереження розрахунку у файл: настільний застосунок — діалог Windows, телефон — «Поділитися», браузер — завантаження.
window.appFiles = (function () {
    const native = !!(window.chrome && window.chrome.webview);
    function download(blob, name) {
        const a = document.createElement('a');
        a.href = URL.createObjectURL(blob); a.download = name;
        document.body.appendChild(a); a.click(); a.remove();
        setTimeout(function () { URL.revokeObjectURL(a.href); }, 10000);
    }
    return {
        saveText: function (name, text, type) {
            const bytes = new TextEncoder().encode(text);
            if (native) {
                let bin = '';
                for (let i = 0; i < bytes.length; i += 0x8000) bin += String.fromCharCode.apply(null, bytes.subarray(i, i + 0x8000));
                window.chrome.webview.postMessage({ type: 'save', name: name, base64: btoa(bin) });
                return;
            }
            const blob = new Blob([bytes], { type: type });
            if (window.matchMedia && matchMedia('(pointer:coarse)').matches && navigator.canShare && window.File) {
                const file = new File([blob], name, { type: type });
                if (navigator.canShare({ files: [file] })) {
                    navigator.share({ files: [file], title: name })
                        .catch(function (err) { if (!err || err.name !== 'AbortError') download(blob, name); });
                    return;
                }
            }
            download(blob, name);
        },
        setLang: function (lang) { document.documentElement.lang = lang; }
    };
})();
