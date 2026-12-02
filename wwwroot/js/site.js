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
    form.addEventListener("submit", () => {
        const loadingState = document.getElementById("appLoadingState");
        if (!loadingState || !form.checkValidity()) return;
        loadingState.hidden = false;
        loadingState.setAttribute("aria-hidden", "false");
    });
});

document.addEventListener("click", (event) => {
    const link = event.target.closest("a[href]");
    if (!link || link.target === "_blank" || link.hasAttribute("download") || event.defaultPrevented || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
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
