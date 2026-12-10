document.querySelectorAll("[data-profile-tab]").forEach((tab) => {
    tab.addEventListener("click", () => {
        const selected = tab.dataset.profileTab;
        document.querySelectorAll("[data-profile-tab]").forEach((item) => {
            item.classList.toggle("active", item === tab);
        });
        document.querySelectorAll("[data-profile-section]").forEach((section) => {
            const isSelected = section.dataset.profileSection === selected;
            section.hidden = !isSelected;
            section.classList.toggle("active", isSelected);
        });
    });
});

const loadingState = document.getElementById("appLoadingState");
if (loadingState) {
    let delay;
    let deadline;
    const hideLoading = () => {
        window.clearTimeout(delay);
        window.clearTimeout(deadline);
        loadingState.hidden = true;
        loadingState.setAttribute("aria-hidden", "true");
    };
    const scheduleLoading = event => {
        hideLoading();
        delay = window.setTimeout(() => {
            if (event.defaultPrevented) return;
            loadingState.hidden = false;
            loadingState.setAttribute("aria-hidden", "false");
            deadline = window.setTimeout(hideLoading, 5000);
        }, 200);
    };

    document.addEventListener("submit", event => {
        const form = event.target;
        if (!(form instanceof HTMLFormElement) || !form.matches('form[method="get"], form[data-show-loader]')) return;
        const button = event.submitter;
        const target = button?.getAttribute("formtarget") || form.target;
        if (target && target !== "_self" || form.hasAttribute("data-file-download")) return;
        scheduleLoading(event);
    });
    document.addEventListener("click", event => {
        const link = event.target instanceof Element && event.target.closest("a[href]");
        if (!link || link.target && link.target !== "_self" || link.hasAttribute("download") ||
            link.hasAttribute("data-file-download") || event.button !== 0 ||
            event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
        const destination = new URL(link.href);
        if (destination.origin !== location.origin ||
            destination.hash && destination.pathname === location.pathname && destination.search === location.search) return;
        scheduleLoading(event);
    });
    window.addEventListener("pageshow", hideLoading);
    window.addEventListener("pagehide", hideLoading);
}

const passwordPreview = document.getElementById('profile-password-preview');
if (passwordPreview) {
    const findField = name => passwordPreview.querySelector('[data-password-field="' + name + '"]');
    const password = findField('newPassword');
    const confirmation = findField('confirmPassword');
    const validateMatch = () => confirmation.setCustomValidity(
        password.value === confirmation.value ? '' : 'Enter the same new password in both fields.');
    password.addEventListener('input', validateMatch);
    confirmation.addEventListener('input', validateMatch);
    passwordPreview.querySelector('[data-password-visibility]').addEventListener('change', event => {
        for (const name of ['currentPassword', 'newPassword', 'confirmPassword']) {
            findField(name).type = event.target.checked ? 'text' : 'password';
        }
    });
    passwordPreview.addEventListener('submit', event => {
        event.preventDefault();
        passwordPreview.reset();
        for (const name of ['currentPassword', 'newPassword', 'confirmPassword']) {
            findField(name).type = 'password';
        }
        passwordPreview.querySelector('[data-password-feedback]').textContent =
            'Password fields passed preview validation. Your credentials are unchanged.';
    });
}
