namespace EMall.ViewModels
{
    // Wrapper view model to wrap the ProductViewModel collection for LoadProducts page.
    // That is done, because the pagination of the products - its easyer like that.
    public class ProductCatalogViewModel
    {
        public IEnumerable<ProductViewModel> Products { get; set; } = [];
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }
        public int TotalItems { get; set; }
        public int PageSize { get; set; } = 20;

        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;
    }
}