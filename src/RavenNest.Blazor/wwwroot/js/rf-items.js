// The items page (Pages/Front/Items.razor): keeps the picked item's row in view and its page at the top,
// and copies an item's address.
window.rfItems = {
    // the row only moves into view when it is out of it, so picking from the list never jumps the page
    reveal: function (rowId) {
        var row = document.getElementById(rowId);
        var detail = document.querySelector('.rf-items-detail');
        if (detail) detail.scrollTop = 0;
        // the phone's sheet covers the page; the page under it should not scroll along
        var sheet = !!detail && getComputedStyle(detail).position === 'fixed';
        document.documentElement.classList.toggle('rf-items-sheet-open', sheet);
        var nearest = function () { if (row) row.scrollIntoView({ block: 'nearest' }); };
        if (!sheet && detail) {
            // with the page still at the top the item's page is a strip under the filters: the page goes down
            // to where it sits whole, which leaves the picked row in view as well
            var stickyTop = parseFloat(getComputedStyle(detail).top) || 0;
            var below = detail.getBoundingClientRect().top - stickyTop;
            if (below > 1) {
                window.scrollBy({ top: below, behavior: 'smooth' });
                setTimeout(nearest, 450);
                return true;
            }
        }
        nearest();
        return true;
    },
    closed: function () {
        document.documentElement.classList.remove('rf-items-sheet-open');
    },
    copy: async function (text) {
        try {
            await navigator.clipboard.writeText(text);
            return true;
        } catch (e) {
            return false;
        }
    }
};
