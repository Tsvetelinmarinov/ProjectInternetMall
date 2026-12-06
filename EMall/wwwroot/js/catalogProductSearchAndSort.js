(() => {
    const searchBox = document.getElementById("productSearchBox");
    const sortBox = document.getElementById("productSortBox");
    const directionBox = document.getElementById("productSortDirectionBox");
    const results = document.getElementById("productResults");
    const errorMessage = document.getElementById("productRequestError");
    const searchForm = document.getElementById("productSearchForm");
    const clearButton = document.getElementById("clearProductSearch");
    const displayedCount = document.getElementById("productDisplayedCount");
    const totalCount = document.getElementById("productTotalCount");
    const currentPage = document.getElementById("productCurrentPage");
    const totalPages = document.getElementById("productTotalPages");
    let searchTimer = 0;
    let activeRequest = new AbortController();

    if (!(searchBox instanceof HTMLInputElement) ||
        !(sortBox instanceof HTMLSelectElement) ||
        !(directionBox instanceof HTMLSelectElement) ||
        !results ||
        !errorMessage ||
        !(searchForm instanceof HTMLFormElement) ||
        !(clearButton instanceof HTMLButtonElement) ||
        !displayedCount ||
        !totalCount ||
        !currentPage ||
        !totalPages
    ){
        return;
    }

    const loadProducts = async (page = 1, updateAddress = true) => {
        activeRequest.abort();
        const request = new AbortController();
        activeRequest = request;

        const url = new URL(window.location.href);
        url.searchParams.set("categoryId", results.dataset.categoryId || "0");
        url.searchParams.set("sortBy", sortBox.value);
        url.searchParams.set("sortDirectory", directionBox.value);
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
                throw new Error(`Заявката за продукти не беше успешна (${response.status}).`);
            }

            const responseDocument = new DOMParser().parseFromString(await response.text(), "text/html");
            const updatedResults = responseDocument.getElementById("productSearchResultsContent");

            if (!updatedResults) {
                throw new Error("Отговорът не съдържа списък с продукти.");
            }

            results.innerHTML = updatedResults.innerHTML;
            displayedCount.textContent = updatedResults.dataset.visibleItems || "0";
            totalCount.textContent = updatedResults.dataset.totalItems || "0";
            currentPage.textContent = updatedResults.dataset.currentPage || "1";
            totalPages.textContent = updatedResults.dataset.totalPages || "1";

            if (updateAddress) {
                window.history.replaceState({}, "", url);
            }
        } catch (error) {
            if (!(error instanceof DOMException && error.name === "AbortError")) {
                errorMessage.textContent = "Продуктите не могат да бъдат заредени. Опитайте отново.";
                errorMessage.classList.remove("d-none");
                console.error(error);
            }
        } finally {
            if (activeRequest === request) {
                results.removeAttribute("aria-busy");
            }
        }
    };

    searchForm.addEventListener("submit", event => {
        event.preventDefault();
        window.clearTimeout(searchTimer);
        loadProducts(1);
    });

    searchBox.addEventListener("input", () => {
        window.clearTimeout(searchTimer);
        searchTimer = window.setTimeout(() => loadProducts(1), 300);
    });

    sortBox.addEventListener("change", () => loadProducts(1));

    directionBox.addEventListener("change", () => loadProducts(1));

    clearButton.addEventListener("click", () => {
        window.clearTimeout(searchTimer);
        searchBox.value = "";
        searchBox.focus();
        loadProducts(1);
    });

    results.addEventListener("click", event => {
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

    window.addEventListener("popstate", () => {
        const url = new URL(window.location.href);
        searchBox.value = url.searchParams.get("searchTerm") || "";
        sortBox.value = url.searchParams.get("sortBy") || "name";
        directionBox.value = url.searchParams.get("sortDirectory") || "asc";
        loadProducts(Number(url.searchParams.get("page")) || 1, false);
    });
})();