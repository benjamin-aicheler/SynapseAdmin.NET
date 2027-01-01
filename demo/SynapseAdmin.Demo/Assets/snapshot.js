// Runs in the app's page during the capture. Returns the current page as static HTML; the app's own DOM stays
// unchanged, so the next tab can still be opened. `links` maps the page's URLs to the static site's.
({ links, tabs, root, repository }) => {
    // Values typed or set by Blazor are properties; only attributes end up in the HTML.
    for (const input of document.querySelectorAll('input, textarea')) {
        if (input.tagName === 'TEXTAREA') input.textContent = input.value;
        else if (input.type === 'checkbox' || input.type === 'radio') input.toggleAttribute('checked', input.checked);
        else input.setAttribute('value', input.value);
    }

    const page = document.documentElement.cloneNode(true);
    const all = selector => [...page.querySelectorAll(selector)];
    const element = (tag, attributes, text) => {
        const created = document.createElement(tag);
        for (const [name, value] of Object.entries(attributes)) created.setAttribute(name, value);
        if (text) created.textContent = text;
        return created;
    };

    for (const video of all('video')) video.setAttribute('poster', links[video.querySelector('source')?.getAttribute('src')] ?? '');

    const comments = document.createTreeWalker(page, NodeFilter.SHOW_COMMENT);
    const removed = [];
    while (comments.nextNode()) removed.push(comments.currentNode);
    removed.forEach(comment => comment.remove());
    all('script, base, link[rel="modulepreload"], link[rel="preload"], link[href*="fonts.googleapis.com"], ' +
        '#components-reconnect-modal, #blazor-error-ui, .mud-popover-provider, .mud-tab-slider, source')
        .forEach(node => node.remove());

    // Tabs are pages of their own.
    all('.mud-tab').forEach((tab, index) => {
        const link = element('a', { class: tab.className, href: tabs[index] });
        link.append(...tab.childNodes);
        tab.replaceWith(link);
    });

    for (const node of all('[href]:not(.mud-tab)')) {
        const href = node.getAttribute('href');
        if (/^https?:/.test(href)) continue;
        if (links[href]) {
            node.setAttribute('href', links[href]);
            node.removeAttribute('target');
        } else {
            node.removeAttribute('href');
            node.setAttribute('aria-disabled', 'true');
            node.classList.add('demo-disabled');
        }
    }
    for (const image of all('img[src]')) image.setAttribute('src', links[image.getAttribute('src')] ?? '');

    // The menu button is the only control that works (demo.js).
    const menuButton = page.querySelector('.mud-appbar button');
    menuButton.setAttribute('data-demo-menu', '');
    menuButton.setAttribute('aria-label', 'Menu');
    all('button:not([data-demo-menu]), input, textarea, select').forEach(control => control.setAttribute('disabled', ''));
    all('video, audio').forEach(media => media.removeAttribute('controls'));
    all('[tabindex]').forEach(node => node.removeAttribute('tabindex'));
    // Logout is a menu entry without a link.
    all('.mud-nav-link:not([href])').forEach(entry => {
        entry.setAttribute('aria-disabled', 'true');
        entry.classList.add('demo-disabled');
    });

    const banner = element('div', { class: 'demo-banner', role: 'note' },
        'Demo with sample data: all users, rooms and media are invented, and actions are disabled. ');
    banner.append(element('a', { href: repository }, 'SynapseAdmin.NET on GitHub'));
    page.querySelector('.mud-main-content').prepend(banner);
    page.querySelector('head').append(
        element('meta', { name: 'description', content: 'Demo of SynapseAdmin.NET with sample data' }),
        element('link', { rel: 'stylesheet', href: root + 'assets/demo.css' }),
        element('script', { src: root + 'assets/demo.js', defer: '' }));

    return '<!DOCTYPE html>\n' + page.outerHTML;
}
