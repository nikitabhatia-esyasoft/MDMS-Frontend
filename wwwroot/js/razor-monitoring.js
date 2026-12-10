(() => {
    const results = document.querySelector("[data-command-monitor]");
    if (!results || results.dataset.commandMonitor !== "true") return;

    let hub;
    let refreshTimer;
    let reconnectTimer;
    let running = false;
    let pendingRefresh = false;
    let stopped = false;

    function stopMonitoring() {
        stopped = true;
        window.clearTimeout(refreshTimer);
        window.clearTimeout(reconnectTimer);
        if (hub) void hub.stop().catch(() => {});
    }

    function revoke() {
        stopMonitoring();
        results.textContent = "Command results are no longer available.";
    }

    async function refreshCommands() {
        if (stopped) return;
        if (running) {
            pendingRefresh = true;
            return;
        }
        window.clearTimeout(refreshTimer);
        running = true;
        pendingRefresh = false;

        try {
            const response = await fetch(window.location.href, {
                cache: "no-store",
                signal: AbortSignal.timeout(8000),
                headers: { "X-MDMS-Background": "1" }
            });
            if (stopped) return;
            if (response.redirected || response.status === 401) {
                stopMonitoring();
                const destination = new URL(response.url, window.location.href);
                if (response.status === 401 || ["/login", "/session-expired"].includes(destination.pathname))
                    window.dispatchEvent(new Event("mdms:session-expired"));
                else
                    window.location.assign(response.url);
                return;
            }
            if ([403, 404].includes(response.status)) {
                revoke();
                return;
            }
            if (!response.ok) throw new Error();
            const next = new DOMParser().parseFromString(await response.text(), "text/html")
                .querySelector("[data-command-monitor]");
            if (stopped) return;
            if (!next) {
                revoke();
                return;
            }
            {
                const expanded = new Set(Array.from(results.querySelectorAll("details[open]"), (item) => item.id));
                for (const item of next.querySelectorAll("details")) item.open = expanded.has(item.id);
                results.replaceChildren(...next.childNodes);
                results.dataset.commandMonitor = next.dataset.commandMonitor;
                if (results.dataset.commandMonitor !== "true") stopMonitoring();
            }
        } catch {
            const warning = results.querySelector("[data-command-refresh-error]");
            if (warning) warning.textContent = "Could not refresh command results. Retrying.";
        } finally {
            running = false;
            if (!stopped) refreshTimer = window.setTimeout(refreshCommands, pendingRefresh ? 0 : 3000);
        }
    }

    if (window.signalR && results.dataset.commandRequest) {
        const requestId = results.dataset.commandRequest;
        hub = new window.signalR.HubConnectionBuilder()
            .withUrl("/hubs/commands", {
                transport: window.signalR.HttpTransportType.LongPolling,
                headers: { "X-MDMS-Hub": "1" }
            })
            .withAutomaticReconnect()
            .build();

        async function subscribe() {
            await hub.invoke("SubscribeRequest", requestId);
        }

        async function start() {
            if (stopped) return;
            try {
                await hub.start();
                if (stopped) await hub.stop();
                else await subscribe();
            } catch {
                if (!stopped) {
                    await hub.stop().catch(() => {});
                    window.clearTimeout(reconnectTimer);
                    reconnectTimer = window.setTimeout(start, 5000);
                }
            }
        }

        hub.on("CommandSubscriptionReady", (id) => {
            if (!stopped && id === requestId) {
                void refreshCommands();
            }
        });
        hub.on("BulkCommandChanged", (event) => {
            if (event.requestId === requestId) void refreshCommands();
        });
        hub.on("CommandAccessRevoked", (id) => {
            if (id === requestId) revoke();
        });
        hub.onreconnecting(() => {
            void refreshCommands();
        });
        hub.onreconnected(() => {
            void subscribe().catch(() => hub.stop().catch(() => {}));
        });
        hub.onclose(() => {
            if (!stopped) {
                void refreshCommands();
                window.clearTimeout(reconnectTimer);
                reconnectTimer = window.setTimeout(start, 5000);
            }
        });
        void start();
    }

    window.addEventListener("pagehide", stopMonitoring);
    window.addEventListener("pageshow", event => {
        if (event.persisted) location.reload();
    });
    refreshTimer = window.setTimeout(refreshCommands, 3000);
})();
