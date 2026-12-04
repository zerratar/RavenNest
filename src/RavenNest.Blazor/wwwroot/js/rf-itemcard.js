// Item cards (Components/ItemHoverCard.razor): when an item is hovered or focused, its card is placed beside it in
// the window (the card is position: fixed, so a scrolling panel around the item cannot cut it off): below the item,
// or above it when there is no room below, and kept inside the window sideways.
(function () {
    var GAP = 6;
    var MARGIN = 8;

    function place(host) {
        var card = host.querySelector(':scope > .rf-itemcard');
        if (!card) return;
        var at = host.getBoundingClientRect();
        var w = card.offsetWidth;
        var h = card.offsetHeight;
        var left = Math.min(Math.max(MARGIN, at.left), window.innerWidth - w - MARGIN);
        var top = at.bottom + GAP;
        if (top + h > window.innerHeight - MARGIN && at.top - GAP - h >= MARGIN) top = at.top - GAP - h;
        card.style.left = Math.max(MARGIN, left) + 'px';
        card.style.top = Math.max(MARGIN, top) + 'px';
    }

    function from(event) {
        var target = event.target;
        if (!target || !target.closest) return;
        var host = target.closest('.rf-itemhover');
        // over the card itself it stays where it is
        if (host && !(target.closest('.rf-itemcard'))) place(host);
    }

    document.addEventListener('mouseover', from, true);
    document.addEventListener('focusin', from, true);
    // a scroll moves the item: an open card follows it
    window.addEventListener('scroll', function () {
        var open = document.querySelectorAll('.rf-itemhover:hover, .rf-itemhover:focus-within');
        for (var i = 0; i < open.length; i++) place(open[i]);
    }, true);
})();
