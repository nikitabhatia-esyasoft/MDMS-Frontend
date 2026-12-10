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
        const markers = [];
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
            const marker = L.marker(position).addTo(map).bindPopup(popup);
            markers.push({ zone, marker });
            bounds.push(position);
        }
        if (bounds.length) map.fitBounds(bounds, { padding: [30, 30], maxZoom: 13 });
        const search = document.getElementById("zone-map-search");
        const searchButton = document.getElementById("zone-map-search-button");
        const results = document.getElementById("zone-map-search-results");
        const status = document.getElementById("zone-map-search-status");
        if (search && searchButton && results && status) {
            const clearResults = () => {
                results.replaceChildren();
                results.hidden = true;
            };
            const findZone = () => {
                clearResults();
                const query = search.value.trim().toLocaleLowerCase();
                if (!query) {
                    status.textContent = "Enter a zone name or location.";
                    return;
                }

                const matches = markers.filter(({ zone }) =>
                    [zone.zoneName, zone.location, zone.zoneId].some(value => value?.toLocaleLowerCase().includes(query)));
                for (const { zone, marker } of matches) {
                    const button = document.createElement("button");
                    button.type = "button";
                    button.className = "list-group-item list-group-item-action";
                    button.textContent = [zone.zoneName, zone.location].filter(Boolean).join(" — ");
                    button.addEventListener("click", () => {
                        map.setView(marker.getLatLng(), Math.max(map.getZoom(), 13));
                        marker.openPopup();
                        search.value = zone.zoneName;
                        clearResults();
                        status.textContent = "Showing " + zone.zoneName + ".";
                        search.focus();
                    });
                    results.append(button);
                }
                results.hidden = matches.length === 0;
                status.textContent = matches.length ? "Choose a zone to show it on the map." : "No matching zones on this map.";
            };

            searchButton.addEventListener("click", findZone);
            search.addEventListener("input", () => {
                clearResults();
                status.textContent = "";
            });
            search.addEventListener("keydown", event => {
                if (event.key !== "Enter" || event.isComposing) return;
                event.preventDefault();
                findZone();
            });
            search.disabled = searchButton.disabled = false;
        }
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