(() => {
    const form = document.getElementById("portal-session-form");
    const dialog = document.getElementById("portal-session-expired");
    if (!form || !dialog) return;

    const activityInterval = 5000;
    const statusInterval = 10000;
    let lastActivity = 0;
    let lastRecordedActivity = 0;
    let lastActivityRequest = 0;
    let timer;
    let inFlight = false;
    let expired = false;

    function showExpired() {
        if (expired) return;
        expired = true;
        window.clearTimeout(timer);
        if (typeof dialog.showModal === "function") {
            dialog.showModal();
        } else {
            location.assign("/session-expired");
        }
    }

    function scheduleCheck(delay) {
        window.clearTimeout(timer);
        if (!expired && !document.hidden)
            timer = window.setTimeout(verifySession, delay);
    }

    async function verifySession() {
        if (expired || document.hidden || inFlight) return;

        window.clearTimeout(timer);
        inFlight = true;
        let delay = statusInterval;
        const activity = lastActivity;
        const sendActivity = activity > lastRecordedActivity;
        if (sendActivity) lastActivityRequest = Date.now();

        try {
            const options = {
                cache: "no-store",
                signal: AbortSignal.timeout(8000)
            };
            if (sendActivity) {
                options.method = "POST";
                options.body = new FormData(form);
            }

            const response = await fetch(form.action, options);
            if (response.status === 401 || response.redirected) {
                showExpired();
                return;
            }

            if (response.ok) {
                if (sendActivity) lastRecordedActivity = activity;

                const status = await response.json();
                const remaining = Date.parse(status?.expiresAt) - Date.parse(status?.serverTime);
                if (Number.isFinite(remaining))
                    delay = Math.min(statusInterval, Math.max(100, remaining + 100));
            }
        } catch {
            // A network interruption does not establish that the session expired.
        } finally {
            inFlight = false;
            if (lastActivity > lastRecordedActivity && lastActivity > activity)
                delay = Math.min(delay, Math.max(0, lastActivityRequest + activityInterval - Date.now()));
            scheduleCheck(delay);
        }
    }

    for (const event of ["pointerdown", "keydown", "scroll"]) {
        window.addEventListener(event, () => {
            lastActivity = Date.now();
            if (lastActivity - lastActivityRequest >= activityInterval)
                void verifySession();
        }, { passive: true, capture: event === "scroll" });
    }

    dialog.addEventListener("cancel", event => event.preventDefault());
    window.addEventListener("mdms:session-expired", showExpired);
    window.addEventListener("pagehide", () => window.clearTimeout(timer));
    window.addEventListener("pageshow", event => {
        if (event.persisted) void verifySession();
    });
    document.addEventListener("visibilitychange", () => {
        if (document.hidden) window.clearTimeout(timer);
        else void verifySession();
    });
    void verifySession();
})();
