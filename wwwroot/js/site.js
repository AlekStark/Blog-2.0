// Переключение темы (светлая / тёмная)
// Кнопка — ТОЛЬКО в header (id="theme-toggle"). Мобильной кнопки нет.
(function () {
    "use strict";

    if (!document.body) return;

    var toggleBtn = document.getElementById("theme-toggle");
    var icon = document.getElementById("theme-icon");

    // Если шапки нет на странице (редкая страница без _Header) — тихо выходим
    if (!toggleBtn || !icon) return;

    function applyTheme(theme) {
        if (!document.body) return;

        if (theme === "dark") {
            document.body.classList.add("dark-theme");
            document.body.classList.remove("light-theme");
            icon.className = "bi bi-sun";
        } else {
            document.body.classList.remove("dark-theme");
            document.body.classList.add("light-theme");
            icon.className = "bi bi-moon";
        }
        try { localStorage.setItem("theme", theme); } catch (e) { /* приватный режим — ок */ }
    }

    function currentTheme() {
        try { var saved = localStorage.getItem("theme"); if (saved) return saved; } catch (e) { }
        if (window.matchMedia && window.matchMedia("(prefers-color-scheme: dark)").matches)
            return "dark";
        return "light";
    }

    // Клик по ЕДИНСТВЕННОЙ кнопке (header)
    toggleBtn.addEventListener("click", function () {
        var isDark = document.body.classList.contains("dark-theme");
        applyTheme(isDark ? "light" : "dark");
    });

    // Инициализация при загрузке
    applyTheme(currentTheme());
})();