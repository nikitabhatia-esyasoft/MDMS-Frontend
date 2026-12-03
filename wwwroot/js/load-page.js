(async () => {
    const url = new URL(location.href);
    url.searchParams.set('_fullPage', '1');
    try {
        const response = await fetch(url, { headers: { Accept: 'text/html' } });
        if (response.redirected) {
            location.replace(response.url);
            return;
        }

        const html = await response.text();
        document.open();
        document.write(html);
        document.close();
    } catch {
        location.replace(url);
    }
})();
