(() => {
    const root = document.documentElement;
    const storageKey = 'mdms-theme';

    function applyTheme(theme) {
        root.dataset.bsTheme = theme;
        root.dataset.theme = theme;
        document.querySelectorAll('[data-theme-toggle]').forEach(button => {
            button.setAttribute('aria-pressed', String(theme === 'dark'));
        });
    }

    try {
        const accountTheme = root.dataset.accountTheme;
        if (accountTheme === "system") {
            const system = window.matchMedia("(prefers-color-scheme: dark)");
            applyTheme(system.matches ? "dark" : "light");
            system.addEventListener("change", event => applyTheme(event.matches ? "dark" : "light"));
        } else if (accountTheme === "dark" || accountTheme === "light") {
            applyTheme(accountTheme);
        } else {
            applyTheme(localStorage.getItem(storageKey) === "dark" ? "dark" : "light");
        }
    } catch {
        applyTheme('light');
    }

    document.addEventListener('DOMContentLoaded', () => applyTheme(root.dataset.bsTheme));
    document.addEventListener('click', event => {
        if (!(event.target instanceof Element) || !event.target.closest('[data-theme-toggle]')) return;

        const theme = root.dataset.bsTheme === 'dark' ? 'light' : 'dark';
        applyTheme(theme);
        try {
            localStorage.setItem(storageKey, theme);
        } catch {
            // Keep the selected theme on the current page.
        }
    });
})();
