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

document.querySelectorAll('form[method="get"], form[data-show-loader]').forEach((form) => {
    form.addEventListener("submit", (event) => {
        const loadingState = document.getElementById("appLoadingState");
        if (!loadingState || event.defaultPrevented || form.hasAttribute("data-file-download") || !form.checkValidity()) return;
        loadingState.hidden = false;
        loadingState.setAttribute("aria-hidden", "false");
    });
});

document.addEventListener("click", (event) => {
    const link = event.target.closest("a[href]");
    if (!link || link.target === "_blank" || link.hasAttribute("download") || link.hasAttribute("data-file-download") || event.defaultPrevented || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
    const destination = new URL(link.href, window.location.href);
    if (destination.origin !== window.location.origin || destination.hash && destination.pathname === window.location.pathname && destination.search === window.location.search) return;
    const loadingState = document.getElementById("appLoadingState");
    if (!loadingState) return;
    loadingState.hidden = false;
    loadingState.setAttribute("aria-hidden", "false");
});

window.addEventListener("pageshow", () => {
    const loadingState = document.getElementById("appLoadingState");
    if (!loadingState) return;
    loadingState.hidden = true;
    loadingState.setAttribute("aria-hidden", "true");
});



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
