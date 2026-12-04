// The quest page (Components/QuestBoard.razor): after a chain is picked its story starts at the top. Side by side the
// story panel stays in view by itself (position: sticky); when the story sits under the list (a narrow window) the
// page goes down to it, since it may be far below the row that was picked.
window.rfQuests = {
    reveal: function () {
        var detail = document.querySelector('.qp-master .qp-detail');
        if (!detail) return false;
        detail.scrollTop = 0;
        if (getComputedStyle(detail).position !== 'sticky') {
            var top = detail.getBoundingClientRect().top;
            if (top < 0 || top > window.innerHeight * 0.5) detail.scrollIntoView({ block: 'start', behavior: 'smooth' });
        }
        return true;
    }
};
