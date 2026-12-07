(() => {
    const form = document.getElementById("portal-session-form");
    if (!form) return;

    let lastActivity = Date.now();
    let lastRecordedActivity = lastActivity;
    let inFlight = false;

    for (const event of ["pointerdown", "keydown", "scroll"]) {
        window.addEventListener(event, () => { lastActivity = Date.now(); }, { passive: true, capture: event === "scroll" });
    }

    async function verifySession() {
        if (document.hidden || inFlight) return;
        inFlight = true;
        try {
            const active = lastActivity > lastRecordedActivity;
            const activity = lastActivity;
            const response = await fetch(form.action, active ? { method: "POST", body: new FormData(form) } : { cache: "no-store" });
            if (response.status === 401 || response.redirected) {
                location.assign("/session-expired");
                return;
            }
            if (response.ok && active) lastRecordedActivity = activity;
        } catch {
            // Retry at the next check if the connection was interrupted.
        } finally {
            inFlight = false;
        }
    }

    setInterval(verifySession, 30000);
    document.addEventListener("visibilitychange", verifySession);
})();