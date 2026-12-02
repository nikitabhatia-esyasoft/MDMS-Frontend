document.querySelectorAll("[data-profile-tab]").forEach((tab) => {
    tab.addEventListener("click", () => {
        const selected = tab.dataset.profileTab;
        document.querySelectorAll("[data-profile-tab]").forEach((item) => {
            item.classList.toggle("active", item === tab);
        });
        document.querySelectorAll("[data-profile-section]").forEach((section) => {
            const isSelected = section.dataset.profileSection === selected;
            section.hidden = !isSelected;
            section.classList.toggle("active", isSelected);
        });
    });
});
