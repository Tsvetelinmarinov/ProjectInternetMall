(() => {
    const mainImg = document.getElementById('mainProductImage');
    const thumbs = document.querySelectorAll('.thumb-btn');

    thumbs.forEach(btn => {
        btn.addEventListener('click', () => {
            const nextSrc = btn.getAttribute('data-img-src');
            if (!nextSrc || mainImg.getAttribute('src') === nextSrc) return;

            thumbs.forEach(t => t.classList.remove('active'));
            btn.classList.add('active');

            mainImg.style.opacity = '0.2';
            mainImg.style.transform = 'scale(0.97)';

            setTimeout(() => {
                mainImg.src = nextSrc;
                mainImg.style.opacity = '1';
                mainImg.style.transform = '';
            }, 160);
        });
    });

    const addBtn = document.getElementById('addToCartBtn');
    if (addBtn) {
        addBtn.addEventListener('click', () => {
            const originalText = addBtn.textContent;
            addBtn.textContent = 'Добавено ✓';
            addBtn.disabled = true;

            setTimeout(() => {
                addBtn.textContent = originalText;
                addBtn.disabled = false;
            }, 1400);
        });
    }
})();