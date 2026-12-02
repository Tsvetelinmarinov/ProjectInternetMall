// Search or sorts products in the admin page of available products.

(() => {
    const searchBox = document.getElementById("productSearchBox");
    const sortBox = document.getElementById("sortBox");
    const sortDirectoryBox = document.getElementById("sortDirectoryBox");
    const results = document.getElementById("productResults");
    const errorMessage = document.getElementById("productRequestError");
    let searchTimer = 0;
    let activeRequest = new AbortController();

    if (!(searchBox instanceof HTMLInputElement) ||
        !(sortBox instanceof HTMLSelectElement) ||
        !(sortDirectoryBox instanceof HTMLSelectElement) ||
        !results ||
        !errorMessage
    ) {
        return;
    }

    const loadProducts = async (page = 1) => {
        activeRequest.abort();
        const request = new AbortController();
        activeRequest = request;

        const url = new URL(window.location.href);
        url.searchParams.set("categoryId", results.dataset.categoryId || "0");
        url.searchParams.set("sortBy", sortBox.value);
        url.searchParams.set("sortDirectory", sortDirectoryBox.value);
        url.searchParams.set("searchTerm", searchBox.value.trim());
        url.searchParams.set("page", page.toString());

        results.setAttribute("aria-busy", "true");
        errorMessage.classList.add("d-none");

        try {
            const response = await fetch(url, {
                headers: { "X-Requested-With": "XMLHttpRequest" },
                signal: request.signal
            });

            if (!response.ok) {
                throw new Error(`Unsuccessfull request: (${response.status}).`);
            }

            results.innerHTML = await response.text();
            window.history.replaceState({}, "", url);
        } catch (error) {
            if (!(error instanceof DOMException && error.name === "AbortError")) {
                errorMessage.textContent = "Products was not loaded. Try again!";
                errorMessage.classList.remove("d-none");
                console.error(error);
            }
        } finally {
            if (activeRequest === request) {
                results.removeAttribute("aria-busy");
            }
        }
    };

    searchBox.addEventListener("input", () => {
        window.clearTimeout(searchTimer);
        searchTimer = window.setTimeout(() => loadProducts(1), 300);
    });

    sortBox.addEventListener("change", () => loadProducts(1));
    sortDirectoryBox.addEventListener("change", () => loadProducts(1));

    results.addEventListener("click", (event) => {
        if (!(event.target instanceof Element)) {
            return;
        }

        const pageLink = event.target.closest("a[data-page]");
        if (!pageLink || pageLink.closest(".page-item")?.classList.contains("disabled")) {
            return;
        }

        event.preventDefault();
        loadProducts(Number(pageLink.dataset.page));
    });
})();