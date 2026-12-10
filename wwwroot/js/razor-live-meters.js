(() => {
    const select = document.getElementById("live-meter");
    const rows = document.getElementById("live-meter-rows");
    const status = document.getElementById("live-meter-status");
    const metric = document.getElementById("live-meter-metric");
    const chart = document.getElementById("live-meter-chart");
    const latestPower = document.getElementById("live-meter-power");
    const chartStatus = document.getElementById("live-meter-chart-status");
    if (!select || !rows || !status || !metric || !chart || !latestPower || !chartStatus) return;

    const readings = new Map();
    const number = new Intl.NumberFormat(undefined, { maximumFractionDigits: 3 });
    let request;
    let pollTimer;
    let reconnectTimer;
    let stopped = false;
    let hub;
    let available = true;

    function draw(points) {
        const width = chart.clientWidth;
        const height = chart.clientHeight;
        if (!width || !height) return;
        const ratio = window.devicePixelRatio || 1;
        chart.width = width * ratio;
        chart.height = height * ratio;
        const ctx = chart.getContext("2d");
        ctx.scale(ratio, ratio);
        const power = metric.value === "powerKw";
        const unit = power ? "kW" : "kWh";
        chart.setAttribute("aria-label", power ? "Live power demand in kilowatts" : "Live consumption in kilowatt-hours");
        const values = points.map(point => point[metric.value]);
        const visible = values.filter(Number.isFinite);
        chartStatus.textContent = visible.length ? "" : !points.length
            ? "No readings in this interval."
            : "Waiting for live power readings.";
        if (!visible.length) return;

        const left = 60, right = width - 16, top = 15, bottom = height - 30;
        if (right <= left || bottom <= top) return;
        const max = Math.max(...visible) || 1;
        const first = points[0].time;
        const span = points.at(-1).time - first;
        const x = index => span ? left + (right - left) * (points[index].time - first) / span : (left + right) / 2;
        const y = value => bottom - (bottom - top) * value / max;
        ctx.font = "11px system-ui";
        ctx.fillStyle = getComputedStyle(chart).color;
        ctx.strokeStyle = ctx.fillStyle;
        ctx.textAlign = "right";
        for (let tick = 0; tick <= 4; tick++) {
            const value = max * tick / 4;
            ctx.fillText(number.format(value) + " " + unit, left - 6, y(value) + 3);
            ctx.globalAlpha = 0.2;
            ctx.beginPath();
            ctx.moveTo(left, y(value));
            ctx.lineTo(right, y(value));
            ctx.stroke();
            ctx.globalAlpha = 1;
        }
        ctx.textAlign = "left";
        ctx.fillText(new Date(first).toLocaleTimeString(), left, height - 9);
        if (span && right - left >= 140) {
            ctx.textAlign = "right";
            ctx.fillText(new Date(first + span).toLocaleTimeString(), right, height - 9);
        }

        ctx.strokeStyle = power ? "#d97706" : "#2563eb";
        ctx.fillStyle = ctx.strokeStyle;
        ctx.lineWidth = 2;
        ctx.beginPath();
        let previous = false;
        values.forEach((value, index) => {
            if (!Number.isFinite(value)) {
                previous = false;
                return;
            }
            if (previous) ctx.lineTo(x(index), y(value));
            else ctx.moveTo(x(index), y(value));
            previous = true;
        });
        ctx.stroke();
        values.forEach((value, index) => {
            if (!Number.isFinite(value)) return;
            ctx.beginPath();
            ctx.arc(x(index), y(value), 2.5, 0, Math.PI * 2);
            ctx.fill();
        });
    }

    function render() {
        const points = [...readings.values()].sort((a, b) => a.time - b.time);
        const latest = points.findLast(point => Number.isFinite(point.powerKw));
        latestPower.textContent = latest ? number.format(latest.powerKw) + " kW" : "Waiting for live power readings";
        draw(points);

        const fragment = document.createDocumentFragment();
        for (const point of points.slice(-30).reverse()) {
            const row = document.createElement("tr");
            for (const value of [new Date(point.time).toLocaleString(), point.consumptionKwh, point.powerKw, point.cumulativeReading]) {
                const cell = document.createElement("td");
                cell.textContent = typeof value === "number" ? number.format(value) : (value ?? "—");
                row.append(cell);
            }
            fragment.append(row);
        }
        rows.replaceChildren(fragment);
    }

    function merge(incoming) {
        for (const reading of incoming) {
            const time = Date.parse(reading.timestamp);
            if (reading.meterId !== select.value || !Number.isFinite(time)) continue;
            const previous = readings.get(time);
            readings.set(time, {
                ...reading,
                time,
                powerKw: reading.powerKw ?? previous?.powerKw,
                cumulativeReading: reading.cumulativeReading ?? previous?.cumulativeReading
            });
        }
        const times = [...readings.keys()].sort((a, b) => a - b);
        for (const time of times.slice(0, Math.max(0, times.length - 120))) readings.delete(time);
        render();
    }

    async function refresh() {
        if (stopped || !select.value || request) return;
        const current = new AbortController();
        request = current;
        const url = new URL(select.dataset.readingsUrl, location.href);
        url.searchParams.set("meterId", select.value);
        try {
            const response = await fetch(url, {
                cache: "no-store",
                signal: AbortSignal.any([current.signal, AbortSignal.timeout(8000)]),
                headers: { "X-MDMS-Background": "1" }
            });
            if (current.signal.aborted) return;
            if (response.redirected || [401, 403, 404].includes(response.status)) {
                available = false;
                readings.clear();
                render();
                status.textContent = "This meter is no longer available.";
                return;
            }
            if (!response.ok) throw new Error("Readings unavailable");
            const data = await response.json();
            if (current.signal.aborted) return;
            merge(data.readings);
            status.textContent = readings.size ? "Readings updated." : "No readings in this interval.";
        } catch {
            if (!current.signal.aborted) status.textContent = "Could not refresh readings. Retrying.";
        } finally {
            if (request === current) {
                request = undefined;
                if (!stopped && available) pollTimer = window.setTimeout(refresh, 5000);
            }
        }
    }

    function reset() {
        window.clearTimeout(pollTimer);
        request?.abort();
        request = undefined;
        available = true;
        readings.clear();
        render();
        status.textContent = select.value ? "Loading readings…" : "Choose a meter to view its live readings.";
        void refresh();
    }

    if (window.signalR) {
        hub = new window.signalR.HubConnectionBuilder()
            .withUrl("/hubs/meters", {
                transport: window.signalR.HttpTransportType.LongPolling,
                headers: { "X-MDMS-Hub": "1" }
            })
            .withAutomaticReconnect()
            .build();
        async function connect() {
            if (stopped) return;
            try {
                await hub.start();
                if (stopped) await hub.stop();
            } catch {
                if (!stopped) reconnectTimer = window.setTimeout(connect, 5000);
            }
        }
        hub.on("MeterReadingsReceived", batch => {
            if (stopped || !available || !Array.isArray(batch)) return;
            const selected = batch.filter(reading => reading.meterId === select.value);
            if (!selected.length) return;
            merge(selected);
            status.textContent = "Live readings updated.";
        });
        hub.onclose(() => {
            if (!stopped) reconnectTimer = window.setTimeout(connect, 5000);
        });
        void connect();
    }

    select.addEventListener("change", reset);
    metric.addEventListener("change", render);
    const observer = new ResizeObserver(render);
    observer.observe(chart);
    window.addEventListener("pagehide", () => {
        stopped = true;
        observer.disconnect();
        window.clearTimeout(pollTimer);
        window.clearTimeout(reconnectTimer);
        request?.abort();
        if (hub) void hub.stop().catch(() => {});
    });
    window.addEventListener("pageshow", event => {
        if (event.persisted) location.reload();
    });
    reset();
})();
