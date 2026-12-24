(() => {
    const mainImage = document.getElementById('mainProductImage');
    const thumbnails = document.querySelectorAll('.thumb-btn');

    thumbnails.forEach(button => {
        button.addEventListener('click', () => {
            const nextSource = button.getAttribute('data-img-src');
            if (!mainImage || !nextSource || mainImage.getAttribute('src') === nextSource) {
                return;
            }

            thumbnails.forEach(thumbnail => {
                thumbnail.classList.remove('active');
                thumbnail.setAttribute('aria-pressed', 'false');
            });
            button.classList.add('active');
            button.setAttribute('aria-pressed', 'true');

            mainImage.style.opacity = '0.35';
            window.setTimeout(() => {
                mainImage.src = nextSource;
                mainImage.style.opacity = '';
            }, 140);
        });
    });

    const addButton = document.getElementById('addToCartBtn');
    const actionMessage = document.getElementById('cartActionMessage');
    const requestToken = document.querySelector('#cartAntiForgeryForm input[name="__RequestVerificationToken"]')?.value;

    if (!(addButton instanceof HTMLButtonElement) || !actionMessage) {
        return;
    }

    addButton.addEventListener('click', async () => {
        const productId = addButton.dataset.productId;
        if (!productId || !requestToken) {
            actionMessage.textContent = 'Неуспешна заявка. Обновете страницата и опитайте отново.';
            actionMessage.className = 'cart-action-message is-error';
            actionMessage.hidden = false;
            return;
        }

        const originalContent = addButton.innerHTML;
        addButton.disabled = true;
        addButton.innerHTML = '<span class="spinner-border spinner-border-sm" aria-hidden="true"></span><span>Добавяне...</span>';
        actionMessage.hidden = true;

        try {
            const response = await fetch(`/Cart/Add?productId=${encodeURIComponent(productId)}`, {
                method: 'POST',
                headers: {
                    'X-Requested-With': 'XMLHttpRequest',
                    'RequestVerificationToken': requestToken
                }
            });

            if (!response.ok) {
                const result = await response.json();
                throw new Error(result.message || `Неуспешно добавяне в количката (${response.status}).`);
            }

            addButton.innerHTML = '<i class="bi bi-check2" aria-hidden="true"></i><span>Добавено в количката</span>';
            addButton.classList.add('is-added');
            actionMessage.textContent = 'Продуктът е добавен успешно в количката.';
            actionMessage.className = 'cart-action-message is-success';
            actionMessage.hidden = false;
        } catch (error) {
            console.error(error);
            addButton.innerHTML = originalContent;
            addButton.disabled = false;
            actionMessage.textContent = error instanceof Error
                ? error.message
                : 'Не успяхме да добавим продукта. Опитайте отново.';
            actionMessage.className = 'cart-action-message is-error';
            actionMessage.hidden = false;
        }
    });
})();