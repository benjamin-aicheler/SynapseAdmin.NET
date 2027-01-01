// The menu is the only part of the static demo that needs a script. It switches the classes MudBlazor's drawer uses.
(() => {
    const drawer = document.querySelector('.mud-drawer');
    const layout = document.querySelector('.mud-layout');
    const button = document.querySelector('[data-demo-menu]');
    // MudBlazor's "md" breakpoint: below it, the menu covers the page.
    const isNarrow = () => window.matchMedia('(max-width: 959px)').matches;
    const isOpen = () => drawer.classList.contains('mud-drawer--open');
    const setOpen = open => {
        drawer.classList.remove('mud-drawer--initial');
        drawer.classList.toggle('mud-drawer--open', open);
        drawer.classList.toggle('mud-drawer--closed', !open);
        layout.className = layout.className.replace(/\bmud-drawer-(open|close)-/, open ? 'mud-drawer-open-' : 'mud-drawer-close-');
        button.setAttribute('aria-expanded', String(open));
    };

    setOpen(!isNarrow());
    button.addEventListener('click', () => setOpen(!isOpen()));
    document.addEventListener('click', event => {
        if (isNarrow() && isOpen() && !drawer.contains(event.target) && !button.contains(event.target)) setOpen(false);
    });
})();
