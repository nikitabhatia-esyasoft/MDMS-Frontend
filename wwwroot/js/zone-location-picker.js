(() => {
    const picker = document.querySelector("[data-zone-location-picker]");
    if (!picker) return;

    const form = picker.closest("form");
    const latitude = form.elements.namedItem("Input.Latitude");
    const longitude = form.elements.namedItem("Input.Longitude");
    const location = form.elements.namedItem("Input.Location");
    const pincode = form.elements.namedItem("Input.Pincode");
    const search = picker.querySelector("[data-location-search]");
    const searchButton = picker.querySelector("[data-search-location]");
    const status = picker.querySelector("[data-location-status]");
    const results = picker.querySelector("[data-location-results]");
    const mapElement = picker.querySelector("[data-location-map]");

    if (!window.L) {
        status.textContent = "The map could not load. Enter the location and coordinates below.";
        return;
    }

    const hasCoordinates = latitude.value !== "" && longitude.value !== "" &&
        latitude.validity.valid && longitude.validity.valid;
    const center = hasCoordinates ? [Number(latitude.value), Number(longitude.value)] : [22.5, 79];
    const map = L.map(mapElement, { scrollWheelZoom: false }).setView(center, hasCoordinates ? 15 : 5);
    L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
        maxZoom: 19,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
    }).addTo(map);

    let marker = hasCoordinates ? L.marker(center).addTo(map) : null;
    let activeLookup;
    const geocoder = new URL(picker.dataset.geocoderUrl);
    if (!geocoder.pathname.endsWith("/")) geocoder.pathname += "/";

    function placePin(lat, lng) {
        const point = [lat, lng];
        if (marker) marker.setLatLng(point);
        else marker = L.marker(point).addTo(map);
        latitude.value = lat.toFixed(6);
        longitude.value = lng.toFixed(6);
    }

    function applyAddress(properties) {
        const postcode = properties.postcode ?? "";
        location.value = formatAddress(properties).slice(0, location.maxLength);
        pincode.value = /^[0-9]{6}$/.test(postcode) ? postcode : "";
        status.textContent = pincode.value ? "Location selected." : "Location selected. Enter the six-digit pincode.";
    }

    function formatAddress({ name, housenumber, street, district, city, county, state, postcode, country }) {
        const streetAddress = [housenumber, street].filter(Boolean).join(" ");
        return [...new Set([name, streetAddress, district, city || county, state, postcode, country].filter(Boolean))].join(", ");
    }

    function clearResults() {
        results.replaceChildren();
        results.hidden = true;
    }

    function showMatches(features) {
        const matches = document.createDocumentFragment();

        for (const feature of features) {
            const [lng, lat] = feature.geometry?.coordinates ?? [];
            if (!Number.isFinite(lat) || !Number.isFinite(lng) || Math.abs(lat) > 90 || Math.abs(lng) > 180) continue;
            const properties = feature.properties ?? {};
            const address = formatAddress(properties);
            if (!address) continue;

            const button = document.createElement("button");
            button.type = "button";
            button.className = "list-group-item list-group-item-action";
            button.textContent = address;
            button.addEventListener("click", () => {
                placePin(lat, lng);
                map.setView([lat, lng], 16);
                search.value = address;
                applyAddress(properties);
                clearResults();
                search.focus();
            });
            matches.append(button);
        }

        if (!matches.childElementCount) {
            status.textContent = "No matching places. Try a city, landmark, street, or pincode.";
            return;
        }

        results.replaceChildren(matches);
        results.hidden = false;
        status.textContent = "Choose a result to place the pin.";
    }

    async function findAddress(path, params, fromPin) {
        activeLookup?.abort();
        clearResults();
        const lookup = new AbortController();
        activeLookup = lookup;
        status.textContent = fromPin ? "Looking up the address…" : "Searching for places…";

        try {
            const url = new URL(path, geocoder);
            Object.entries(params).forEach(([name, value]) => url.searchParams.set(name, value));
            url.searchParams.set("limit", fromPin ? "1" : "5");
            const response = await fetch(url, {
                signal: AbortSignal.any([lookup.signal, AbortSignal.timeout(8000)])
            });
            if (!response.ok) throw new Error("Address lookup failed.");

            const { features } = await response.json();
            if (lookup.signal.aborted) return;
            const matches = Array.isArray(features) ? features : [];
            if (!fromPin) {
                showMatches(matches);
            } else if (matches[0]?.properties) {
                applyAddress(matches[0].properties);
            } else {
                status.textContent = "Coordinates selected. Enter the location and pincode manually.";
            }
        } catch {
            if (lookup.signal.aborted) return;
            status.textContent = fromPin
                ? "Coordinates selected. Enter the location and pincode manually."
                : "Place search is temporarily unavailable. Try again or click the map.";
        } finally {
            if (activeLookup === lookup) activeLookup = undefined;
        }
    }

    map.on("click", ({ latlng: { lat, lng } }) => {
        placePin(lat, lng);
        location.value = "";
        pincode.value = "";
        void findAddress("reverse", { lat: latitude.value, lon: longitude.value }, true);
    });

    function searchAddress() {
        const query = search.value.trim();
        if (!query) {
            status.textContent = "Enter a place or address.";
            return;
        }
        const { lat, lng } = map.getCenter();
        void findAddress("api", { q: query, lat, lon: lng }, false);
    }

    searchButton.addEventListener("click", searchAddress);
    search.addEventListener("input", () => {
        activeLookup?.abort();
        clearResults();
        status.textContent = "";
    });
    search.addEventListener("keydown", event => {
        if (event.key === "Enter" && !event.isComposing) {
            event.preventDefault();
            searchAddress();
        }
    });
    [latitude, longitude, location, pincode].forEach(field => {
        field.addEventListener("input", () => {
            activeLookup?.abort();
            clearResults();
            status.textContent = "";
        });
    });
    picker.addEventListener("toggle", () => {
        if (picker.open) map.invalidateSize();
    });
    search.disabled = searchButton.disabled = false;
    status.textContent = "Search for an address or click the map.";
})();
