// The wiki's editor (Pages/Front/WikiView.razor): the toolbar wraps the selected text or puts a snippet in at the
// cursor. The text area is bound by Blazor on "change", so after an edit a change event tells it.
window.rfWikiEditor = {
    _area: function (id) {
        return document.getElementById(id);
    },

    _done: function (area, start, end) {
        area.focus();
        area.setSelectionRange(start, end);
        area.dispatchEvent(new Event('change', { bubbles: true }));
    },

    // around the selection (or a placeholder that is then selected): **bold**, *italic*, `code`, [[link]]
    wrap: function (id, before, after, placeholder) {
        var area = this._area(id);
        if (!area) return;
        var s = area.selectionStart, e = area.selectionEnd;
        var text = area.value.substring(s, e) || placeholder || '';
        area.setRangeText(before + text + after, s, e, 'end');
        this._done(area, s + before.length, s + before.length + text.length);
    },

    // at the start of each selected line: "## ", "- ", "1. "
    lines: function (id, prefix) {
        var area = this._area(id);
        if (!area) return;
        var v = area.value, s = area.selectionStart, e = area.selectionEnd;
        var from = v.lastIndexOf('\n', s - 1) + 1;
        var to = v.indexOf('\n', e);
        if (to < 0) to = v.length;
        var block = v.substring(from, to).split('\n').map(function (l) { return prefix + l; }).join('\n');
        area.setRangeText(block, from, to, 'end');
        this._done(area, from, from + block.length);
    },

    // a snippet on lines of its own at the cursor (a table, a block)
    insert: function (id, snippet) {
        var area = this._area(id);
        if (!area) return;
        var v = area.value, s = area.selectionStart;
        var lead = s > 0 && v[s - 1] !== '\n' ? '\n\n' : (s > 1 && v[s - 2] !== '\n' ? '\n' : '');
        var text = lead + snippet + '\n';
        area.setRangeText(text, s, area.selectionEnd, 'end');
        this._done(area, s + text.length, s + text.length);
    },

    // in the middle of a sentence (an item link)
    inline: function (id, snippet) {
        var area = this._area(id);
        if (!area) return;
        var s = area.selectionStart;
        area.setRangeText(snippet, s, area.selectionEnd, 'end');
        this._done(area, s + snippet.length, s + snippet.length);
    }
};
