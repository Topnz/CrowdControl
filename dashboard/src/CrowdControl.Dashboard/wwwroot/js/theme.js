// Light or dark theme (Settings › Dashboard › Dark mode).
// Loaded in <head> without defer, so the theme is set before the page is drawn and nothing flashes white.
// Until the user picks one, the theme follows the system (prefers-color-scheme) and changes with it;
// a choice is remembered in localStorage. theme.css holds the colours for [data-theme="dark"].
(function () {
    const storageKey = "cc-theme";
    const systemDark = window.matchMedia("(prefers-color-scheme: dark)");

    function stored() {
        try {
            const value = window.localStorage.getItem(storageKey);
            return value === "light" || value === "dark" ? value : null;
        } catch {
            return null; // localStorage can be blocked (e.g. some private windows)
        }
    }

    function current() {
        return stored() ?? (systemDark.matches ? "dark" : "light");
    }

    function apply(theme) {
        const root = document.documentElement;
        root.dataset.theme = theme;
        root.dataset.bsTheme = theme; // Bootstrap 5.3 inside Material Dashboard follows data-bs-theme
    }

    apply(current());

    systemDark.addEventListener("change", function () {
        if (stored() === null) {
            apply(current());
        }
    });

    window.ccTheme = {
        // "light" or "dark": the theme shown now
        get: current,
        // Shows the theme and remembers it; then it no longer follows the system
        set: function (theme) {
            if (theme !== "light" && theme !== "dark") {
                return;
            }
            try {
                window.localStorage.setItem(storageKey, theme);
            } catch {
                // not remembered; the theme still changes for this visit
            }
            apply(theme);
        }
    };
})();
