(() => {
    const translate = window.mdmsUiText || (text => text);
    const palette = getComputedStyle(document.documentElement);
    const muted = palette.getPropertyValue("--color-text-secondary").trim();
    const grid = palette.getPropertyValue("--color-chart-grid").trim();
    const primary = palette.getPropertyValue("--color-chart-primary").trim();
    const secondary = palette.getPropertyValue("--color-chart-secondary").trim();
    const container = document.getElementById("zone-map");
    if (container && window.L) {
        const points = JSON.parse(container.dataset.zones);
        const map = L.map(container).setView([20, 80], 5);
        L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
            maxZoom: 19,
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
        }).addTo(map);
        const bounds = [];
        for (const zone of points) {
            const position = [zone.latitude, zone.longitude];
            const popup = document.createElement("div");
            const title = document.createElement("h3");
            title.textContent = zone.zoneName;
            popup.append(title);
            const details = document.createElement("p");
            details.textContent = `${zone.location} · ${translate(zone.isActive ? "Active" : "Deactivated")} · ${zone.activeUserCount} of ${zone.userCount} users active`;
            const consumption = document.createElement("p");
            const usage = zone.monthlyConsumption == null ? "No readings" : `${zone.monthlyConsumption.toLocaleString()} kWh`;
            consumption.textContent = `${usage} · ${zone.criticalAlerts} critical alerts`;
            popup.append(details, consumption);
            L.marker(position).addTo(map).bindPopup(popup);
            bounds.push(position);
        }
        if (bounds.length) map.fitBounds(bounds, { padding: [30, 30], maxZoom: 13 });
    }

    if (!window.Chart) return;
    document.querySelectorAll("canvas[data-consumption]").forEach(canvas => {
        const data = JSON.parse(canvas.dataset.consumption);
        new Chart(canvas, {
            type: "line",
            data: {
                labels: data.map(point => translate(point.label)),
                datasets: [
                    { label: canvas.dataset.currentDates || translate("Current period"), data: data.map(point => point.readingCount ? point.units : null), borderColor: primary },
                    { label: canvas.dataset.previousDates || translate("Previous period"), data: data.map(point => point.previousUnits), borderColor: secondary }
                ]
            },
            options: {
                maintainAspectRatio: false,
                interaction: { intersect: false, mode: "index" },
                plugins: { legend: { labels: { color: muted } } },
                scales: {
                    x: { ticks: { color: muted, maxTicksLimit: 12 }, grid: { color: grid } },
                    y: { ticks: { color: muted }, grid: { color: grid } }
                }
            }
        });
    });
})();