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

    async function findAddress(path, params, fromPin) {
        activeLookup?.abort();
        const lookup = new AbortController();
        activeLookup = lookup;
        status.textContent = fromPin ? "Looking up the address…" : "Searching for the address…";

        try {
            const url = new URL(path, geocoder);
            Object.entries(params).forEach(([name, value]) => url.searchParams.set(name, value));
            url.searchParams.set("limit", "1");
            const response = await fetch(url, { signal: lookup.signal });
            if (!response.ok) throw new Error("Address lookup failed.");
            const { features } = await response.json();
            if (lookup.signal.aborted) return;
            const feature = features?.[0];
            if (!feature) throw new Error("No address found.");

            if (!fromPin) {
                const [lng, lat] = feature.geometry.coordinates;
                placePin(lat, lng);
                map.setView([lat, lng], 16);
            }

            const { name, housenumber, street, district, city, county, state, postcode, country } = feature.properties;
            const streetAddress = [housenumber, street].filter(Boolean).join(" ");
            const address = [name, streetAddress, district, city || county, state, postcode, country]
                .filter(Boolean);
            location.value = [...new Set(address)].join(", ").slice(0, location.maxLength);
            pincode.value = /^[0-9]{6}$/.test(postcode ?? "") ? postcode : "";
            status.textContent = pincode.value ? "Location selected." : "Location selected. Enter the six-digit pincode.";
        } catch {
            if (lookup.signal.aborted) return;
            status.textContent = fromPin
                ? "Coordinates selected. Enter the location and pincode manually."
                : "Address not found. Try a more specific address or click the map.";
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
        if (!query) return;
        const { lat, lng } = map.getCenter();
        void findAddress("api", { q: query, lat, lon: lng }, false);
    }

    searchButton.addEventListener("click", searchAddress);
    search.addEventListener("keydown", event => {
        if (event.key === "Enter" && !event.isComposing) {
            event.preventDefault();
            searchAddress();
        }
    });
    [latitude, longitude, location, pincode].forEach(field => {
        field.addEventListener("input", () => {
            activeLookup?.abort();
            status.textContent = "";
        });
    });
    picker.addEventListener("toggle", () => {
        if (picker.open) map.invalidateSize();
    });
    search.disabled = searchButton.disabled = false;
    status.textContent = "Search for an address or click the map.";
})();
