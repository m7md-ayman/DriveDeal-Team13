document.querySelectorAll("[data-password-toggle]").forEach(function (button) {
    button.addEventListener("click", function () {
        var input = document.getElementById(button.getAttribute("aria-controls"));
        if (!input) return;
        var show = input.type === "password";
        input.type = show ? "text" : "password";
        button.setAttribute("aria-label", show ? "Hide password" : "Show password");
        button.setAttribute("aria-pressed", show ? "true" : "false");
        var icon = button.querySelector("svg");
        if (icon) icon.innerHTML = show ? '<path d="M3 3l18 18M10.6 6.1A10.5 10.5 0 0 1 12 6c6 0 10 6 10 6a16 16 0 0 1-3 3M6.2 7.1C3.6 8.8 2 12 2 12s4 6 10 6c1 0 2-.2 2.8-.5"/><path d="M9.9 9.9a3 3 0 0 0 4.2 4.2"/>' : '<path d="M2 12s4-6 10-6 10 6 10 6-4 6-10 6-10-6-10-6Z"/><circle cx="12" cy="12" r="3"/>';
    });
});
var scrollStorageKey = "dd-scroll:" + window.location.pathname;
document.addEventListener("click", function (event) {
    if (!event.target.closest("[data-keep-scroll]")) return;
    var boxScrolls = Array.from(document.querySelectorAll("[data-keep-scroll-box]"), function (box) { return box.scrollTop; });
    sessionStorage.setItem(scrollStorageKey, JSON.stringify([window.scrollY, boxScrolls]));
});
document.addEventListener("DOMContentLoaded", function () {
    var savedScroll = sessionStorage.getItem(scrollStorageKey); if (savedScroll === null) return;
    sessionStorage.removeItem(scrollStorageKey);
    var scrollState = JSON.parse(savedScroll);
    window.scrollTo({ top: Number(scrollState[0]), behavior: "instant" });
    document.querySelectorAll("[data-keep-scroll-box]").forEach(function (box, index) { box.scrollTop = Number(scrollState[1][index] || 0); });
});
