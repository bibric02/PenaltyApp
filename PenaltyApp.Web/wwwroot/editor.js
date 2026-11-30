window.pdfEditor = (function () {
    let lastRange = null, selImg = null;
    const SIZES = { A4: [210, 297], A3: [297, 420], A5: [148, 210], Letter: [215.9, 279.4], Legal: [215.9, 355.6] };
    const native = !!(window.chrome && window.chrome.webview);
    if (native) document.documentElement.classList.add('native');
    const doc = () => document.getElementById('doc');

    document.addEventListener('selectionchange', function () {
        const e = doc(); if (!e) return;
        const s = window.getSelection();
        if (s.rangeCount && e.contains(s.anchorNode)) lastRange = s.getRangeAt(0).cloneRange();
    });

    document.addEventListener('click', function (ev) {
        const e = doc(); if (!e) return;
        if (ev.target.tagName === 'IMG' && e.contains(ev.target)) {
            if (selImg) selImg.classList.remove('sel');
            selImg = ev.target; selImg.classList.add('sel');
        } else if (selImg && !(ev.target.closest && ev.target.closest('.toolbar'))) {
            selImg.classList.remove('sel'); selImg = null;
        }
    });

    function restore() {
        const e = doc();
        e.focus();
        const s = window.getSelection();
        if (lastRange) { s.removeAllRanges(); s.addRange(lastRange); }
        else { const r = document.createRange(); r.selectNodeContents(e); r.collapse(false); s.removeAllRanges(); s.addRange(r); }
    }

    function scale(file, cb) {
        const reader = new FileReader();
        reader.onload = function () {
            const img = new Image();
            img.onload = function () {
                const max = 1600, k = Math.min(1, max / Math.max(img.width, img.height));
                const c = document.createElement('canvas');
                c.width = Math.round(img.width * k); c.height = Math.round(img.height * k);
                c.getContext('2d').drawImage(img, 0, 0, c.width, c.height);
                cb(c.toDataURL(file.type === 'image/png' ? 'image/png' : 'image/jpeg', 0.9));
            };
            img.onerror = function () { cb(reader.result); };
            img.src = reader.result;
        };
        reader.readAsDataURL(file);
    }

    function download(blob, name) {
        const a = document.createElement('a');
        a.href = URL.createObjectURL(blob); a.download = name;
        document.body.appendChild(a); a.click(); a.remove();
        setTimeout(function () { URL.revokeObjectURL(a.href); }, 10000);
    }

    function dims(size, orient) {
        const d = SIZES[size] || SIZES.A4;
        return orient === 'landscape' ? [d[1], d[0]] : [d[0], d[1]];
    }

    return {
        init: function (html) { const e = doc(); e.innerHTML = html; selImg = null; lastRange = null; },
        cmd: function (name, value) { restore(); document.execCommand(name, false, value || null); },
        onFile: function (input) {
            const f = input.files && input.files[0];
            if (!f) return;
            scale(f, function (url) { restore(); document.execCommand('insertImage', false, url); });
            input.value = '';
        },
        imgWidth: function (pct) {
            if (!selImg) { alert('Спершу торкніться картинки в документі.'); return; }
            selImg.style.width = pct + '%'; selImg.style.height = 'auto';
        },
        removeImage: function () {
            if (!selImg) { alert('Спершу торкніться картинки в документі.'); return; }
            selImg.remove(); selImg = null;
        },
        // Розмір «аркуша» на екрані = обраний папір і поля.
        setPage: function (size, orient, margin) {
            const e = doc(); if (!e) return;
            const d = dims(size, orient);
            e.style.setProperty('--pw', d[0] + 'mm');
            e.style.setProperty('--pm', (Number(margin) || 0) + 'mm');
        },
        exportWord: function (size, orient, margin) {
            try {
                if (selImg) selImg.classList.remove('sel');
                const d = dims(size, orient);
                const bytes = window.docxExport.build(doc(), d[0], d[1], Number(margin) || 0, orient === 'landscape');
                const name = 'penya-shtraf.docx';
                if (native) {
                    let bin = '';
                    for (let i = 0; i < bytes.length; i += 0x8000) bin += String.fromCharCode.apply(null, bytes.subarray(i, i + 0x8000));
                    window.chrome.webview.postMessage({ type: 'save', name: name, base64: btoa(bin) });
                    return;
                }
                const type = 'application/vnd.openxmlformats-officedocument.wordprocessingml.document';
                const blob = new Blob([bytes], { type: type });
                // Телефон: меню «Поділитися» (Файли, Word, месенджери). На iOS це надійніше за завантаження.
                if (window.matchMedia && matchMedia('(pointer:coarse)').matches && navigator.canShare && window.File) {
                    const file = new File([blob], name, { type: type });
                    if (navigator.canShare({ files: [file] })) {
                        navigator.share({ files: [file], title: name })
                            .catch(function (err) { if (!err || err.name !== 'AbortError') download(blob, name); });
                        return;
                    }
                }
                download(blob, name);
            } catch (e) { alert('Не вдалося створити Word-файл: ' + e.message); }
        },
        print: function (size, orient, margin) {
            if (selImg) selImg.classList.remove('sel');
            const base = SIZES[size] || SIZES.A4, landscape = orient === 'landscape';
            margin = Number(margin) || 0;
            if (native) {
                // Настільний застосунок: C# зберігає PDF без колонтитулів, з обраним папером.
                window.chrome.webview.postMessage({ type: 'print', widthMm: base[0], heightMm: base[1], landscape: landscape, marginMm: margin });
                return;
            }
            // Браузер: поля 0, щоб Chrome/Edge не друкували дату, адресу й номери сторінок.
            const d = dims(size, orient);
            let st = document.getElementById('page-style');
            if (!st) { st = document.createElement('style'); st.id = 'page-style'; document.head.appendChild(st); }
            st.textContent = '@page{size:' + d[0] + 'mm ' + d[1] + 'mm;margin:0}';
            window.print();
        }
    };
})();
