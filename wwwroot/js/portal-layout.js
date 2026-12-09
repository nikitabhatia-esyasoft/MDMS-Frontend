(() => {
    const uuidGlobalPattern = /\b[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\b/gi;
    const tooltipIds = new Map();
    const textWalker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
    let textNode;
    while ((textNode = textWalker.nextNode())) {
        const element = textNode.parentElement;
        if (!element || element.closest("script, style, noscript, textarea, [hidden]")) continue;

        const ids = textNode.nodeValue.match(uuidGlobalPattern);
        if (!ids) continue;

        textNode.nodeValue = textNode.nodeValue.replace(uuidGlobalPattern, id => `${id.slice(0, 7)}...`);
        const tooltipTarget = element.closest("option")
            ? element.closest("select")
            : element.closest("td, th, code, a, span, strong, small, p, label") || element;
        if (!tooltipTarget) continue;

        if (!tooltipIds.has(tooltipTarget)) tooltipIds.set(tooltipTarget, new Set());
        ids.forEach(id => tooltipIds.get(tooltipTarget).add(id));
    }

    tooltipIds.forEach((ids, element) => {
        const existingTitle = element.getAttribute("title") || "";
        const additionalIds = Array.from(ids).filter(id => !existingTitle.includes(id));
        if (additionalIds.length) {
            element.setAttribute("title", [existingTitle, ...additionalIds].filter(Boolean).join("\n"));
        }
    });

    const toggle = document.querySelector("[data-sidebar-toggle]");
    const sidebar = document.getElementById("portal-sidebar");
    const overlay = document.querySelector(".sidebar-overlay");
    if (toggle && sidebar && overlay) {
        const mobile = window.matchMedia("(max-width: 768px)");
        const wrapper = sidebar.parentElement;

        function closeSidebar() {
            wrapper.classList.remove("mobile-open");
            overlay.hidden = true;
            toggle.setAttribute("aria-expanded", String(!mobile.matches && !sidebar.classList.contains("collapsed")));
        }

        closeSidebar();
        toggle.addEventListener("click", () => {
            if (mobile.matches) {
                const open = wrapper.classList.toggle("mobile-open");
                overlay.hidden = !open;
                toggle.setAttribute("aria-expanded", String(open));
            } else {
                const collapsed = sidebar.classList.toggle("collapsed");
                toggle.setAttribute("aria-expanded", String(!collapsed));
            }
        });
        overlay.addEventListener("click", closeSidebar);
        mobile.addEventListener("change", closeSidebar);
        document.addEventListener("keydown", event => {
            if (event.key === "Escape" && wrapper.classList.contains("mobile-open")) {
                closeSidebar();
                toggle.focus();
            }
        });
    }

    document.querySelectorAll('[data-show-password]').forEach(button => {
        button.addEventListener('click', () => {
            const input = button.parentElement.querySelector('input');
            const reveal = input.type === 'password';
            input.type = reveal ? 'text' : 'password';
            button.setAttribute('aria-pressed', String(reveal));
            button.setAttribute('aria-label', reveal ? 'Hide password' : 'Show password');
            button.firstElementChild.className = reveal ? 'bi bi-eye-slash' : 'bi bi-eye';
        });
    });

    document.querySelectorAll("[data-account-theme-button]").forEach(button => {
        button.form.addEventListener("submit", () => {
            button.value = document.documentElement.dataset.theme === "dark" ? "light" : "dark";
        });
    });

    document.querySelectorAll("[data-language-form] select, [data-auto-submit] select").forEach(select => {
        select.addEventListener("change", () => select.form.requestSubmit());
    });

    document.querySelectorAll("[data-auto-dismiss-toast]").forEach(toast => {
        function dismissToast() {
            if (toast.dataset.dismissed === "true") return;
            toast.dataset.dismissed = "true";
            toast.classList.add("is-dismissing");
            window.setTimeout(() => toast.remove(), 180);
        }

        const timer = window.setTimeout(dismissToast, 5000);
        const closeButton = toast.querySelector("[data-dismiss-toast]");
        if (closeButton) {
            closeButton.addEventListener("click", () => {
                window.clearTimeout(timer);
                dismissToast();
            });
        }
    });

    if (document.body.classList.contains("mdms-portal")) {
        localStorage.setItem("mdms-language", document.documentElement.lang);
    }
    const localLanguage = document.querySelector("[data-local-language]");
    if (document.body.hasAttribute("data-restore-language")) {
        document.documentElement.lang = localStorage.getItem("mdms-language") === "hi" ? "hi" : "en";
    }
    if (localLanguage) {
        document.documentElement.lang = localLanguage.value = localStorage.getItem("mdms-language") === "hi" ? "hi" : "en";
        localLanguage.addEventListener("change", () => {
            localStorage.setItem("mdms-language", localLanguage.value);
            location.reload();
        });
    }
})();