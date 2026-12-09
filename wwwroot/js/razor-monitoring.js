(() => {
    const select = document.getElementById("live-meter");
    const rows = document.getElementById("live-meter-rows");
    const status = document.getElementById("live-meter-status");
    let timer;
    let controller;
    let meterHub;
    let readingsInFlight = false;

    async function updateReadings() {
        if (!select.value || readingsInFlight) return;
        window.clearTimeout(timer);
        readingsInFlight = true;
        const request = new AbortController();
        controller = request;
        const url = new URL(select.dataset.readingsUrl, window.location.href);
        url.searchParams.set("meterId", select.value);
        let retry = true;

        try {
            const response = await fetch(url, { signal: request.signal, headers: { "X-MDMS-Background": "1" } });
            if (request.signal.aborted) return;
            if (response.redirected || [401, 403, 404].includes(response.status)) {
                rows.replaceChildren();
                status.textContent = "This meter is no longer available.";
                retry = false;
                return;
            }
            if (!response.ok) throw new Error();
            const data = await response.json();
            if (request.signal.aborted) return;
            const fragment = document.createDocumentFragment();
            for (const reading of [...data.readings].reverse()) {
                const row = document.createElement("tr");
                for (const value of [
                    new Date(reading.timestamp).toLocaleString(),
                    reading.consumptionKwh,
                    reading.cumulativeReading ?? "—"
                ]) {
                    const cell = document.createElement("td");
                    cell.textContent = value;
                    row.append(cell);
                }
                fragment.append(row);
            }
            rows.replaceChildren(fragment);
            status.textContent = data.readings.length ? "Readings updated." : "No readings in this interval.";
        } catch {
            if (!request.signal.aborted) status.textContent = "Could not refresh readings. Retrying.";
        } finally {
            if (controller === request) readingsInFlight = false;
            if (retry && !request.signal.aborted) timer = window.setTimeout(updateReadings, 5000);
        }
    }

    if (select && rows && status) {
        select.addEventListener("change", () => {
            window.clearTimeout(timer);
            controller?.abort();
            rows.replaceChildren();
            status.textContent = "";
            void updateReadings();
        });
        window.addEventListener("pagehide", () => {
            window.clearTimeout(timer);
            controller?.abort();
        });
        void updateReadings();
    }

    const results = document.querySelector("[data-command-monitor]");
    if (!results || results.dataset.commandMonitor !== "true") return;

    let hub;
    let refreshTimer;
    let reconnectTimer;
    let running = false;
    let pendingRefresh = false;
    let stopped = false;
    let connected = false;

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
                headers: { "X-MDMS-Background": "1" }
            });
            if (stopped) return;
            if (response.redirected) {
                stopMonitoring();
                window.location.assign(response.url);
                return;
            }
            if ([401, 403, 404].includes(response.status)) {
                revoke();
                return;
            }
            if (!response.ok) throw new Error();
            const next = new DOMParser().parseFromString(await response.text(), "text/html")
                .querySelector("[data-command-monitor]");
            if (stopped) return;
            if (next) {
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
            if (!stopped) refreshTimer = window.setTimeout(refreshCommands, pendingRefresh ? 0 : connected ? 15000 : 3000);
        }
    }

    if (window.signalR) {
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
                connected = true;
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
            connected = false;
            void refreshCommands();
        });
        hub.onreconnected(() => {
            void subscribe().catch(() => hub.stop().catch(() => {}));
        });
        hub.onclose(() => {
            connected = false;
            if (!stopped) {
                void refreshCommands();
                window.clearTimeout(reconnectTimer);
                reconnectTimer = window.setTimeout(start, 5000);
            }
        });
        void start();
    }

    window.addEventListener("pagehide", stopMonitoring);
    refreshTimer = window.setTimeout(refreshCommands, 3000);
})();
