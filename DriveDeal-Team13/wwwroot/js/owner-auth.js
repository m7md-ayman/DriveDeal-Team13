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
            closePayments();
        }
    });

    document.querySelectorAll("[data-auto-dismiss]").forEach(function (alert) {
        window.setTimeout(function () {
            alert.classList.add("dd-alert-dismissed");
            window.setTimeout(function () { alert.hidden = true; }, 250);
        }, 5000);
    });

    var paymentsDrawer = document.querySelector("[data-payments-drawer]");
    var paymentsBackdrop = document.querySelector("[data-payments-backdrop]");
    var paymentsDataNode = document.querySelector("[data-owner-payment-data]");
    var paymentSales = [];
    if (paymentsDataNode) {
        try { paymentSales = JSON.parse(paymentsDataNode.textContent || "[]"); } catch (error) { paymentSales = []; }
    }
    function money(value) {
        return "$" + Number(value || 0).toLocaleString(undefined, { minimumFractionDigits: 0, maximumFractionDigits: 0 });
    }
    function closePayments() {
        if (!paymentsDrawer || !paymentsBackdrop) return;
        paymentsDrawer.classList.remove("is-open");
        paymentsDrawer.setAttribute("aria-hidden", "true");
        paymentsBackdrop.hidden = true;
        document.body.classList.remove("dd-payments-open");
    }
    function showPayments(saleId, opener) {
        if (!paymentsDrawer || !paymentsBackdrop) return;
        var sale = paymentSales.find(function (item) { return Number(item.SaleId) === Number(saleId); });
        if (!sale) return;
        var title = paymentsDrawer.querySelector("[data-payments-title]");
        var image = paymentsDrawer.querySelector("[data-payments-image]");
        var car = paymentsDrawer.querySelector("[data-payments-car]");
        var customer = paymentsDrawer.querySelector("[data-payments-customer]");
        var paid = paymentsDrawer.querySelector("[data-payments-paid]");
        var remaining = paymentsDrawer.querySelector("[data-payments-remaining]");
        var progress = paymentsDrawer.querySelector("[data-payments-progress]");
        var percent = paymentsDrawer.querySelector("[data-payments-percent]");
        var agent = paymentsDrawer.querySelector("[data-payments-agent]");
        var history = paymentsDrawer.querySelector("[data-payments-history]");
        title.textContent = sale.CarLabel + " · Payments";
        image.src = sale.ImagePath;
        image.alt = sale.CarLabel;
        car.textContent = sale.CarLabel;
        customer.textContent = sale.Customer + " · " + sale.PaymentType;
        paid.textContent = money(sale.Paid) + " paid";
        remaining.textContent = money(sale.Remaining) + " remaining";
        var ratio = sale.Price > 0 ? Math.min(100, Math.max(0, sale.Paid * 100 / sale.Price)) : 0;
        progress.style.width = ratio + "%";
        percent.textContent = Math.round(ratio) + "% paid";
        agent.textContent = "Sales agent: " + sale.Agent;
        history.replaceChildren();
        if (!sale.Payments || sale.Payments.length === 0) {
            var empty = document.createElement("p");
            empty.className = "text-secondary small mb-0 p-3";
            empty.textContent = "No payment records for this sale yet.";
            history.appendChild(empty);
        } else {
            sale.Payments.forEach(function (payment) {
                var row = document.createElement("div");
                row.className = "dd-payment-history-row";
                var detail = document.createElement("div");
                var heading = document.createElement("strong");
                heading.textContent = payment.Purpose + " · " + money(payment.Amount);
                var date = document.createElement("span");
                date.className = "d-block small text-secondary mt-1";
                var dateValue = payment.Status === "Paid" ? payment.PaymentDate : payment.DueDate;
                var datePrefix = payment.Status === "Paid" ? "Paid " : "Due ";
                var dateText = "_";
                if (dateValue) { var parts = String(dateValue).slice(0, 10).split("-"); if (parts.length === 3) dateText = new Date(Number(parts[0]), Number(parts[1]) - 1, Number(parts[2])).toLocaleDateString(undefined, { month: "short", day: "numeric", year: "numeric" }); }
                date.textContent = dateValue ? datePrefix + dateText : "_";
                detail.append(heading, date);
                var state = document.createElement("span");
                state.className = "dd-payment-state";
                if (payment.Status === "Paid") state.classList.add("is-paid");
                else if (payment.Status === "Overdue") state.classList.add("is-overdue");
                else state.classList.add("is-upcoming");
                state.textContent = "• " + payment.Status;
                row.append(detail, state);
                history.appendChild(row);
            });
        }
        paymentsBackdrop.hidden = false;
        paymentsDrawer.classList.add("is-open");
        paymentsDrawer.setAttribute("aria-hidden", "false");
        document.body.classList.add("dd-payments-open");
        paymentsDrawer.focus();
    }
    document.querySelectorAll("[data-payments-open]").forEach(function (button) {
        button.addEventListener("click", function () { showPayments(button.getAttribute("data-sale-id"), button); });
    });
    if (paymentsBackdrop) paymentsBackdrop.addEventListener("click", closePayments);
    if (paymentsDrawer) paymentsDrawer.querySelectorAll("[data-payments-close]").forEach(function (button) { button.addEventListener("click", closePayments); });

    var inquiryItems = document.querySelectorAll("[data-inquiry-select]");
    function showInquiryDetails(item) {
        inquiryItems.forEach(function (entry) { entry.classList.toggle("is-selected", entry === item); });
        var values = { car: item.dataset.inquiryCar || "_", sender: item.dataset.inquiryName || "_", type: item.dataset.inquiryType || "_", email: item.dataset.inquiryEmail || "_", message: item.dataset.inquiryMessage || "_", reply: item.dataset.inquiryReply || "_", status: item.dataset.inquiryStatus || "_" };
        document.querySelectorAll("[data-inquiry-detail]").forEach(function (node) {
            var key = node.getAttribute("data-inquiry-detail");
            if (key === "status") { node.className = "dd-status-dot-pill " + (values.status === "Replied" ? "is-paid" : values.status === "Overdue" ? "is-overdue" : "is-upcoming"); }
            if (values[key] !== undefined) node.textContent = key === "reply" && values[key] === "_" ? "No reply yet." : values[key];
        });
        var carCard = document.querySelector("[data-inquiry-car-card]");
        var image = document.querySelector("[data-inquiry-detail-image]");
        var carName = document.querySelector("[data-inquiry-detail-car-label]");
        var carMeta = document.querySelector("[data-inquiry-detail-car-meta]");
        var imagePath = item.dataset.inquiryCarImage || "";
        if (carCard) carCard.hidden = !imagePath;
        if (imagePath && image && carName && carMeta) {
            image.src = imagePath;
            image.alt = item.dataset.inquiryCar || "Vehicle";
            carName.textContent = item.dataset.inquiryCar || "_";
            var color = item.dataset.inquiryCarColor || "_";
            var mileage = item.dataset.inquiryCarMileage || "_";
            carMeta.textContent = color + " · " + mileage + " mi";
        }
        var editLink = document.querySelector("[data-inquiry-edit]");
        if (editLink) editLink.href = item.dataset.inquiryEditUrl || "#";
        var deleteForm = document.querySelector("[data-inquiry-delete]");
        if (deleteForm) {
            var recordId = deleteForm.querySelector("input[name='RecordId']");
            if (recordId) recordId.value = item.dataset.inquiryId || "";
        }
        var showButton = document.querySelector("[data-inquiry-show]");
        if (showButton) {
            showButton.setAttribute("data-inquiry-sender", (item.dataset.inquiryName || "_") + " (" + (item.dataset.inquiryType || "_") + ")");
            showButton.setAttribute("data-inquiry-car", item.dataset.inquiryCar || "_");
            showButton.setAttribute("data-inquiry-date", item.dataset.inquiryDate || "_");
            showButton.setAttribute("data-inquiry-status", item.dataset.inquiryStatus || "_");
            showButton.setAttribute("data-inquiry-message", item.dataset.inquiryMessage || "_");
            showButton.setAttribute("data-inquiry-reply", item.dataset.inquiryReply || "_");
        }
    }
    inquiryItems.forEach(function (item) { item.addEventListener("click", function () { showInquiryDetails(item); }); });
    if (inquiryItems.length > 0) showInquiryDetails(inquiryItems[0]);}());
