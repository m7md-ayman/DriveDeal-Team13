(function () {
    function setPasswordState(button, showPassword) {
        var inputId = button.getAttribute("aria-controls");
        var input = document.getElementById(inputId);
        var icon = button.querySelector("svg");
        if (!input) return;

        if (showPassword) {
            input.type = "text";
            button.setAttribute("aria-label", "Hide password");
            button.setAttribute("aria-pressed", "true");
            if (icon) {
                icon.innerHTML = '<path d="M3 3l18 18M10.6 6.1A10.5 10.5 0 0 1 12 6c6 0 10 6 10 6a16 16 0 0 1-3 3M6.2 7.1C3.6 8.8 2 12 2 12s4 6 10 6c1 0 2-.2 2.8-.5"/><path d="M9.9 9.9a3 3 0 0 0 4.2 4.2"/>';
            }
        } else {
            input.type = "password";
            button.setAttribute("aria-label", "Show password");
            button.setAttribute("aria-pressed", "false");
            if (icon) {
                icon.innerHTML = '<path d="M2 12s4-6 10-6 10 6 10 6-4 6-10 6-10-6-10-6Z"/><circle cx="12" cy="12" r="3"/>';
            }
        }
    }

    document.querySelectorAll("[data-password-toggle]").forEach(function (button) {
        button.addEventListener("click", function () {
            var input = document.getElementById(button.getAttribute("aria-controls"));
            if (input) {
                setPasswordState(button, input.type === "password");
            }
        });
    });

    var sidebar = document.getElementById("ownerSidebar");
    var backdrop = document.querySelector("[data-sidebar-backdrop]");
    var drawerButton = document.querySelector("[data-sidebar-toggle]");

    function closeSidebar() {
        if (!sidebar || !backdrop || !drawerButton) return;
        sidebar.classList.remove("dd-sidebar-open");
        backdrop.classList.remove("dd-backdrop-open");
        drawerButton.setAttribute("aria-expanded", "false");
        document.body.classList.remove("dd-drawer-active");
    }

    if (sidebar && backdrop && drawerButton) {
        drawerButton.addEventListener("click", function () {
            var isOpen = sidebar.classList.toggle("dd-sidebar-open");
            backdrop.classList.toggle("dd-backdrop-open", isOpen);
            drawerButton.setAttribute("aria-expanded", isOpen ? "true" : "false");
            document.body.classList.toggle("dd-drawer-active", isOpen);
        });
        backdrop.addEventListener("click", closeSidebar);
        document.addEventListener("keydown", function (event) {
            if (event.key === "Escape") closeSidebar();
        });
        window.addEventListener("resize", function () {
            if (window.innerWidth >= 992) closeSidebar();
        });
    }

    var userButton = document.querySelector("[data-user-menu-toggle]");
    var userMenu = document.querySelector("[data-user-menu]");
    if (userButton && userMenu) {
        userButton.addEventListener("click", function () {
            var isOpen = userMenu.hidden;
            userMenu.hidden = !isOpen;
            userButton.setAttribute("aria-expanded", isOpen ? "true" : "false");
        });
        document.addEventListener("click", function (event) {
            if (!userButton.contains(event.target) && !userMenu.contains(event.target)) {
                userMenu.hidden = true;
                userButton.setAttribute("aria-expanded", "false");
            }
        });
    }

    var recordModal = document.querySelector("[data-record-modal]");
    var inquiryModal = document.querySelector("[data-inquiry-modal]");
    var modalOpener = null;

    function openModal(modal, opener) {
        if (!modal) return;
        modalOpener = opener || document.activeElement;
        modal.classList.add("is-open");
        modal.setAttribute("aria-hidden", "false");
        document.body.style.overflow = "hidden";
        var firstField = modal.querySelector("[data-record-form] input:not([type='hidden']):not([disabled]), [data-record-form] select:not([disabled]), [data-record-form] textarea:not([disabled])");
        if (firstField) {
            firstField.focus();
        } else {
            var dialog = modal.querySelector("[role='dialog']");
            if (dialog) dialog.focus();
        }
    }

    function closeModal(modal) {
        if (!modal || !modal.classList.contains("is-open")) return;
        modal.classList.remove("is-open");
        modal.setAttribute("aria-hidden", "true");
        if (!document.querySelector(".dd-record-modal.is-open")) {
            document.body.style.overflow = "";
        }
        if (modalOpener && typeof modalOpener.focus === "function") modalOpener.focus();
        if (modal === recordModal) {
            var url = new URL(window.location.href);
            if (url.searchParams.has("edit")) {
                url.searchParams.delete("edit");
                window.history.replaceState({}, "", url);
            }
        }
    }

    if (recordModal) {
        recordModal.querySelectorAll("[data-modal-close]").forEach(function (button) {
            button.addEventListener("click", function () { closeModal(recordModal); });
        });
        recordModal.addEventListener("click", function (event) {
            if (event.target === recordModal) closeModal(recordModal);
        });

        var addRecordButton = document.querySelector("[data-add-record]");
        if (addRecordButton) {
            addRecordButton.addEventListener("click", function () {
                var form = recordModal.querySelector("[data-record-form]");
                if (form) {
                    form.querySelectorAll("[data-record-input]").forEach(function (input) {
                        if (input.tagName === "SELECT") input.selectedIndex = 0;
                        else input.value = "";
                        input.removeAttribute("aria-invalid");
                    });
                    var password = form.querySelector("#Password");
                    if (password) {
                        password.value = "";
                        password.required = true;
                    }
                    var editFlag = form.querySelector("input[name='IsEdit']");
                    var recordId = form.querySelector("input[name='RecordId']");
                    if (editFlag) editFlag.value = "false";
                    if (recordId) recordId.value = "0";
                    form.querySelectorAll(".text-danger").forEach(function (message) { message.textContent = ""; });
                }
                recordModal.querySelectorAll(".alert").forEach(function (alert) { alert.remove(); });
                var title = recordModal.querySelector("[data-record-modal-title]");
                var submit = recordModal.querySelector("[data-record-submit]");
                if (title) title.textContent = "Add " + recordModal.getAttribute("data-record-entity");
                if (submit) submit.textContent = "Create record";
                openModal(recordModal, addRecordButton);
            });
        }

        if (recordModal.getAttribute("data-open-on-load") === "true") openModal(recordModal, null);
    }

    if (inquiryModal) {
        inquiryModal.querySelectorAll("[data-modal-close]").forEach(function (button) {
            button.addEventListener("click", function () { closeModal(inquiryModal); });
        });
        inquiryModal.addEventListener("click", function (event) {
            if (event.target === inquiryModal) closeModal(inquiryModal);
        });
        document.querySelectorAll("[data-inquiry-show]").forEach(function (button) {
            button.addEventListener("click", function () {
                inquiryModal.querySelectorAll("[data-inquiry-value]").forEach(function (value) {
                    var key = value.getAttribute("data-inquiry-value");
                    var text = button.getAttribute("data-inquiry-" + key) || "";
                    value.textContent = key === "reply" && !text.trim() ? "No reply yet." : text;
                    value.classList.toggle("text-secondary", key === "reply" && !text.trim());
                });
                openModal(inquiryModal, button);
            });
        });
    }

    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape") {
            closeModal(recordModal);
            closeModal(inquiryModal);
        }
    });

    document.querySelectorAll("[data-auto-dismiss]").forEach(function (alert) {
        window.setTimeout(function () {
            alert.classList.add("dd-alert-dismissed");
            window.setTimeout(function () { alert.hidden = true; }, 250);
        }, 5000);
    });
}());
