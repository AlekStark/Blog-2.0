// Переключение темы (светлая/тёмная)
document.addEventListener('DOMContentLoaded', function () {
    const toggleBtn = document.getElementById('theme-toggle');
    const icon = document.getElementById('theme-icon');

    // Загружаем сохранённую тему
    const savedTheme = localStorage.getItem('theme') || 'light';
    applyTheme(savedTheme);

    if (toggleBtn) {
        toggleBtn.addEventListener('click', function () {
            const isDark = document.body.classList.contains('dark-theme');
            applyTheme(isDark ? 'light' : 'dark');
        });
    }

    function applyTheme(theme) {
        if (theme === 'dark') {
            document.body.classList.add('dark-theme');
            if (icon) icon.className = 'bi bi-sun';
        } else {
            document.body.classList.remove('dark-theme');
            if (icon) icon.className = 'bi bi-moon';
        }
        localStorage.setItem('theme', theme);
    }
});

// Эффект при наведении на карточки статей/тегов
document.querySelectorAll('.hover-lift').forEach(card => {
    card.addEventListener('mouseenter', function () {
        this.style.transform = 'translateY(-3px)';
    });
    card.addEventListener('mouseleave', function () {
        this.style.transform = 'translateY(0)';
    });
});

// Подсветка выбранных тегов (чекбоксы)
document.querySelectorAll('.tag-checkbox, .form-check-input[type="checkbox"]').forEach(cb => {
    cb.addEventListener('change', function () {
        const label = this.nextElementSibling;
        if (this.checked) {
            label.classList.add('fw-bold');
            label.style.color = '#0d6efd';
        } else {
            label.classList.remove('fw-bold');
            label.style.color = '';
        }
    });
});