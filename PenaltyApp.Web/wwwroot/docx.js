// Мінімальний генератор .docx без бібліотек: обходить DOM редактора й пакує результат у zip.
window.docxExport = (function () {
    const enc = new TextEncoder();
    const esc = s => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
    const BLOCK = /^(P|DIV|H[1-6]|UL|OL|TABLE|BLOCKQUOTE)$/;

    const CRC = (function () {
        const t = new Uint32Array(256);
        for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xEDB88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; }
        return t;
    })();
    function crc32(b) { let c = 0xFFFFFFFF; for (let i = 0; i < b.length; i++) c = CRC[(c ^ b[i]) & 0xFF] ^ (c >>> 8); return (c ^ 0xFFFFFFFF) >>> 0; }
    function concat(arrs) {
        const n = arrs.reduce((s, a) => s + a.length, 0), out = new Uint8Array(n); let o = 0;
        for (const a of arrs) { out.set(a, o); o += a.length; }
        return out;
    }
    function b64(s) { const bin = atob(s), u = new Uint8Array(bin.length); for (let i = 0; i < bin.length; i++) u[i] = bin.charCodeAt(i); return u; }

    function zip(files) {
        const parts = [], cd = []; let off = 0;
        const now = new Date();
        const dt = ((now.getFullYear() - 1980) << 9) | ((now.getMonth() + 1) << 5) | now.getDate();
        const tm = (now.getHours() << 11) | (now.getMinutes() << 5) | (now.getSeconds() >> 1);
        for (const f of files) {
            const name = enc.encode(f.name), crc = crc32(f.data), n = f.data.length;
            const lh = new DataView(new ArrayBuffer(30));
            lh.setUint32(0, 0x04034b50, true); lh.setUint16(4, 20, true); lh.setUint16(6, 0x0800, true); lh.setUint16(8, 0, true);
            lh.setUint16(10, tm, true); lh.setUint16(12, dt, true); lh.setUint32(14, crc, true);
            lh.setUint32(18, n, true); lh.setUint32(22, n, true); lh.setUint16(26, name.length, true); lh.setUint16(28, 0, true);
            parts.push(new Uint8Array(lh.buffer), name, f.data);
            const ch = new DataView(new ArrayBuffer(46));
            ch.setUint32(0, 0x02014b50, true); ch.setUint16(4, 20, true); ch.setUint16(6, 20, true); ch.setUint16(8, 0x0800, true);
            ch.setUint16(10, 0, true); ch.setUint16(12, tm, true); ch.setUint16(14, dt, true); ch.setUint32(16, crc, true);
            ch.setUint32(20, n, true); ch.setUint32(24, n, true); ch.setUint16(28, name.length, true);
            ch.setUint32(42, off, true);
            cd.push(new Uint8Array(ch.buffer), name);
            off += 30 + name.length + n;
        }
        const cdSize = cd.reduce((s, x) => s + x.length, 0);
        const e = new DataView(new ArrayBuffer(22));
        e.setUint32(0, 0x06054b50, true); e.setUint16(8, files.length, true); e.setUint16(10, files.length, true);
        e.setUint32(12, cdSize, true); e.setUint32(16, off, true);
        return concat(parts.concat(cd, [new Uint8Array(e.buffer)]));
    }

    function build(root, wMm, hMm, marginMm, landscape) {
        const tw = mm => Math.round(mm * 56.6929);
        const availTw = tw(wMm) - 2 * tw(marginMm);
        const cs = getComputedStyle(root);
        const contentPx = (root.clientWidth - parseFloat(cs.paddingLeft) - parseFloat(cs.paddingRight)) || 1;
        const media = [];

        function run(t, f) {
            return '<w:r><w:rPr>' + (f.b ? '<w:b/>' : '') + (f.i ? '<w:i/>' : '') +
                (f.sz ? '<w:sz w:val="' + f.sz + '"/><w:szCs w:val="' + f.sz + '"/>' : '') +
                (f.u ? '<w:u w:val="single"/>' : '') +
                '</w:rPr><w:t xml:space="preserve">' + esc(t) + '</w:t></w:r>';
        }

        function image(el) {
            const src = el.getAttribute('src') || '';
            let bytes, ext;
            const m = /^data:image\/(png|jpeg|jpg);base64,(.*)$/.exec(src);
            if (m) { ext = m[1] === 'png' ? 'png' : 'jpeg'; bytes = b64(m[2]); }
            else {
                if (!el.naturalWidth) return '';
                const c = document.createElement('canvas');
                c.width = el.naturalWidth; c.height = el.naturalHeight;
                c.getContext('2d').drawImage(el, 0, 0);
                bytes = b64(c.toDataURL('image/png').split(',')[1]); ext = 'png';
            }
            const n = media.length + 1;
            media.push({ name: 'image' + n + '.' + ext, bytes: bytes });
            const wpx = el.getBoundingClientRect().width || el.naturalWidth || contentPx;
            const cx = Math.round(Math.min(1, wpx / contentPx) * availTw * 635);
            const cy = Math.round(cx * ((el.naturalHeight || 1) / (el.naturalWidth || 1)));
            return '<w:r><w:drawing><wp:inline distT="0" distB="0" distL="0" distR="0"><wp:extent cx="' + cx + '" cy="' + cy + '"/>' +
                '<wp:docPr id="' + n + '" name="Picture ' + n + '"/><a:graphic><a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/picture">' +
                '<pic:pic><pic:nvPicPr><pic:cNvPr id="' + n + '" name="image' + n + '"/><pic:cNvPicPr/></pic:nvPicPr>' +
                '<pic:blipFill><a:blip r:embed="rId' + (n + 1) + '"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill>' +
                '<pic:spPr><a:xfrm><a:off x="0" y="0"/><a:ext cx="' + cx + '" cy="' + cy + '"/></a:xfrm><a:prstGeom prst="rect"><a:avLst/></a:prstGeom></pic:spPr>' +
                '</pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r>';
        }

        function inlineNode(ch, fmt, out) {
            if (ch.nodeType === 3) {
                const t = ch.nodeValue.replace(/[ \t\r\n]+/g, ' ');
                if (t) out.push(run(t, fmt));
            } else if (ch.nodeType === 1) {
                const tag = ch.tagName;
                if (tag === 'BR') out.push('<w:r><w:br/></w:r>');
                else if (tag === 'IMG') out.push(image(ch));
                else {
                    const f = Object.assign({}, fmt);
                    if (tag === 'B' || tag === 'STRONG') f.b = 1;
                    if (tag === 'I' || tag === 'EM') f.i = 1;
                    if (tag === 'U') f.u = 1;
                    ch.childNodes.forEach(c => inlineNode(c, f, out));
                }
            }
        }

        const ALIGN = { left: 'left', center: 'center', right: 'right', justify: 'both' };
        function alignOf(el) { return ALIGN[(el.style && el.style.textAlign) || el.getAttribute('align') || ''] || ''; }

        function pxml(out, jc, o) {
            return '<w:p><w:pPr>' + (o.after !== undefined ? '<w:spacing w:after="' + o.after + '"/>' : '') +
                (o.ind ? '<w:ind ' + o.ind + '/>' : '') + (jc ? '<w:jc w:val="' + jc + '"/>' : '') +
                '</w:pPr>' + out.join('') + '</w:p>';
        }

        function para(el, fmt, cell) {
            const out = []; el.childNodes.forEach(c => inlineNode(c, fmt, out));
            return pxml(out, alignOf(el) || (cell ? 'center' : ''), {
                after: cell ? 0 : 120,
                ind: !cell && el.style && el.style.textIndent ? 'w:firstLine="709"' : ''
            });
        }

        function list(el, fmt, res) {
            let i = 0;
            Array.from(el.children).forEach(li => {
                if (li.tagName !== 'LI') return;
                i++;
                const out = [run(el.tagName === 'OL' ? i + '. ' : '• ', fmt)];
                li.childNodes.forEach(c => inlineNode(c, fmt, out));
                res.push(pxml(out, '', { after: 60, ind: 'w:left="567" w:hanging="283"' }));
            });
        }

        function table(t) {
            const rows = Array.from(t.rows);
            const ncol = Math.max.apply(null, rows.map(r => r.cells.length)) || 1;
            const colW = Math.floor(availTw / ncol);
            let x = '<w:tbl><w:tblPr><w:tblW w:w="' + availTw + '" w:type="dxa"/><w:tblBorders>' +
                ['top', 'left', 'bottom', 'right', 'insideH', 'insideV'].map(s => '<w:' + s + ' w:val="single" w:sz="4" w:space="0" w:color="777777"/>').join('') +
                '</w:tblBorders><w:tblLayout w:type="fixed"/><w:tblCellMar><w:left w:w="60" w:type="dxa"/><w:right w:w="60" w:type="dxa"/></w:tblCellMar></w:tblPr><w:tblGrid>' +
                ('<w:gridCol w:w="' + colW + '"/>').repeat(ncol) + '</w:tblGrid>';
            rows.forEach(r => {
                const head = r.parentNode && r.parentNode.tagName === 'THEAD';
                x += '<w:tr><w:trPr><w:cantSplit/>' + (head ? '<w:tblHeader/>' : '') + '</w:trPr>';
                Array.from(r.cells).forEach(c => {
                    const span = c.colSpan || 1;
                    x += '<w:tc><w:tcPr><w:tcW w:w="' + colW * span + '" w:type="dxa"/>' + (span > 1 ? '<w:gridSpan w:val="' + span + '"/>' : '') + '</w:tcPr>';
                    const content = blocks(c, { sz: 18, b: c.tagName === 'TH' ? 1 : 0 }, true);
                    x += content.length ? content.join('') : '<w:p/>';
                    x += '</w:tc>';
                });
                x += '</w:tr>';
            });
            return x + '</w:tbl>';
        }

        function blocks(parent, fmt, cell) {
            const res = []; let buf = [];
            const flush = () => { if (buf.length) { res.push(pxml(buf, cell ? 'center' : '', { after: cell ? 0 : 120 })); buf = []; } };
            parent.childNodes.forEach(ch => {
                if (ch.nodeType === 3) {
                    const t = ch.nodeValue.replace(/[ \t\r\n]+/g, ' ');
                    if (t.trim()) buf.push(run(t, fmt));
                } else if (ch.nodeType === 1) {
                    const tag = ch.tagName;
                    if (tag === 'TABLE') { flush(); res.push(table(ch)); }
                    else if (tag === 'UL' || tag === 'OL') { flush(); list(ch, fmt, res); }
                    else if (BLOCK.test(tag)) {
                        flush();
                        if (/^H[1-6]$/.test(tag)) res.push(para(ch, Object.assign({}, fmt, { b: 1, sz: /^H[12]$/.test(tag) ? 32 : 28 }), cell));
                        else if (Array.from(ch.children).some(c => BLOCK.test(c.tagName))) blocks(ch, fmt, cell).forEach(p => res.push(p));
                        else res.push(para(ch, fmt, cell));
                    } else inlineNode(ch, fmt, buf);
                }
            });
            flush();
            return res;
        }

        const body = blocks(root, { sz: 24 }, false).join('') + '<w:p/>';
        const doc = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>' +
            '<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" xmlns:wp="http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing" xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" xmlns:pic="http://schemas.openxmlformats.org/drawingml/2006/picture"><w:body>' +
            body + '<w:sectPr><w:pgSz w:w="' + tw(wMm) + '" w:h="' + tw(hMm) + '"' + (landscape ? ' w:orient="landscape"' : '') + '/>' +
            '<w:pgMar w:top="' + tw(marginMm) + '" w:right="' + tw(marginMm) + '" w:bottom="' + tw(marginMm) + '" w:left="' + tw(marginMm) + '" w:header="0" w:footer="0" w:gutter="0"/></w:sectPr></w:body></w:document>';

        const styles = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:eastAsia="Times New Roman" w:cs="Times New Roman"/><w:sz w:val="24"/><w:szCs w:val="24"/><w:lang w:val="uk-UA"/></w:rPr></w:rPrDefault><w:pPrDefault><w:pPr><w:spacing w:after="120" w:line="276" w:lineRule="auto"/></w:pPr></w:pPrDefault></w:docDefaults><w:style w:type="paragraph" w:default="1" w:styleId="Normal"><w:name w:val="Normal"/><w:qFormat/></w:style></w:styles>';

        let rels = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>';
        media.forEach((m, i) => { rels += '<Relationship Id="rId' + (i + 2) + '" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/image" Target="media/' + m.name + '"/>'; });
        rels += '</Relationships>';

        const types = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Default Extension="png" ContentType="image/png"/><Default Extension="jpeg" ContentType="image/jpeg"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/><Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/></Types>';
        const rootRels = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>';

        const files = [
            { name: '[Content_Types].xml', data: enc.encode(types) },
            { name: '_rels/.rels', data: enc.encode(rootRels) },
            { name: 'word/document.xml', data: enc.encode(doc) },
            { name: 'word/styles.xml', data: enc.encode(styles) },
            { name: 'word/_rels/document.xml.rels', data: enc.encode(rels) }
        ];
        media.forEach(m => files.push({ name: 'word/media/' + m.name, data: m.bytes }));
        return zip(files);
    }

    return { build: build };
})();
