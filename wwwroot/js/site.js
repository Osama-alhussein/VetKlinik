(function () {
    const modalEl = document.getElementById("confirmActionModal");
    if (!modalEl || typeof bootstrap === "undefined") {
        document.addEventListener("submit", function (e) {
            const msg = e.target.getAttribute("data-confirm");
            if (msg && !window.confirm(msg)) {
                e.preventDefault();
            }
        });
        return;
    }

    const modal = new bootstrap.Modal(modalEl);
    const bodyEl = document.getElementById("confirmActionModalBody");
    const okBtn = document.getElementById("confirmActionModalOk");
    let pendingForm = null;

    document.addEventListener("submit", function (e) {
        const form = e.target;
        const msg = form.getAttribute("data-confirm");
        if (!msg || form.dataset.confirmed === "true") return;

        e.preventDefault();
        pendingForm = form;
        if (bodyEl) bodyEl.textContent = msg;
        modal.show();
    });

    if (okBtn) {
        okBtn.addEventListener("click", function () {
            if (!pendingForm) return;
            pendingForm.dataset.confirmed = "true";
            modal.hide();
            pendingForm.submit();
        });
    }
})();
