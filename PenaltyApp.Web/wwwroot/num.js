// Форматування числових полів під час набору: "1234567,5" -> "1 234 567,5", курсор не стрибає.
window.numInput = {
    fmt(raw) {
        let s = raw.replace(/\./g, ',').replace(/[^\d,]/g, '');
        const i = s.indexOf(',');
        let int = i < 0 ? s : s.slice(0, i);
        const frac = i < 0 ? null : s.slice(i + 1).replace(/,/g, '');
        int = int.replace(/^0+(?=\d)/, '');
        if (int === '' && frac !== null) int = '0';
        int = int.replace(/\B(?=(\d{3})+(?!\d))/g, ' ');
        return frac === null ? int : int + ',' + frac;
    },
    input(el) {
        const pos = el.selectionStart ?? el.value.length;
        const sig = el.value.slice(0, pos).replace(/\./g, ',').replace(/[^\d,]/g, '').length;
        const v = numInput.fmt(el.value);
        if (v === el.value) return;
        el.value = v;
        let n = 0, p = 0;
        while (p < v.length && n < sig) { if (/[\d,]/.test(v[p])) n++; p++; }
        el.setSelectionRange(p, p);
    },
    focus(el) {
        // Якщо там лише нуль — прибрати, щоб не стирати вручну.
        if (/^[0\s,]*$/.test(el.value)) el.value = '';
    }
};
