(() => {
    // Use the server-rendered links to preserve the current filters and scroll position.
    const dialog = document.querySelector("dialog[open]");
    if (dialog && dialog.showModal) {
        dialog.removeAttribute("open");
        dialog.showModal();
        const closeLink = dialog.querySelector(".dd-modal-close");
        dialog.addEventListener("cancel", event => {
            event.preventDefault();
            closeLink.click();
        });
        dialog.addEventListener("click", event => {
            if (event.target !== dialog) return;
            const rect = dialog.getBoundingClientRect();
            if (event.clientX < rect.left || event.clientX > rect.right ||
                event.clientY < rect.top || event.clientY > rect.bottom) closeLink.click();
        });
    }

    document.addEventListener("submit", event => {
        const prompt = event.target.dataset.confirm;
        if (prompt && !window.confirm(prompt)) event.preventDefault();
    });
})();
