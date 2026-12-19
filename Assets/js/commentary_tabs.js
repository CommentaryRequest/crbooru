document.querySelectorAll("#artist-commentary").forEach(commentary =>
{
    const tabs = commentary.querySelectorAll(".commentary-tab");

    tabs.forEach(tab =>
    {
        tab.addEventListener("click", () =>
        {
            const selected = tab.dataset.tab;

            tabs.forEach(t =>
            {
                const active = t === tab;
                t.classList.toggle("active", active);
                t.setAttribute("aria-selected", active);
            });

            commentary.querySelectorAll(".commentary-section").forEach(section =>
            {
                section.hidden = section.id !== `${selected}-commentary`;
            });
        });
    });
});
