namespace EMall.Core.Common
{
    /// <summary>
    ///  Provides constants for exceptions, validation etc. for Service layer types.
    /// </summary>
    public static class ServiceConstants
    {
        /// <summary>
        ///  Provides constants for classes related to Category entity.
        /// </summary>
        public static class CategoryRelated
        {
            // Default prefix for all error related to AutoMapper.
            private const string AutoMapper = "AutoMapper error: ";

            public const string UnableToMapCategoryToCategoryServiceOutputModel
                = $"{AutoMapper}Unable to map Category to CategoryServiceOutputModel.";

            public const string CategoryNameShouldNotBeNullOrWhiteSpace
                = "Category name should not be null, empty or only white spaces!";

            public const string UnableToMapCategoryToCategoryServiceModel
                = $"{AutoMapper}Unable to map Category entity to CategoryServiceModel!";
        }

        /// <summary>
        ///  Provides constants for classes related to Order entity.
        /// </summary>
        public static class OrderRelated
        {
            public const string UnableToCastIAsyncEnumerableToIEnumerable
                = "Unable to cast IAsyncEnumerable to IEnumerable!";

            public const string UnableToMapOrdersToOrderOutputServiceModels
                = "Unable to map Orders to OrderOutputServiceModels!";

            public const string SortingKeyCannotBeNull = "Sorting keyword can not be null!";
            public const string SortingDirectionKeyCannotBeNull = "Sorting direction keyword can not be null!";
            public const string InvalidSortingKey = "Unrecognized sorting keyword!";
            public const string InvalidSortingDirectoryKey = "Unrecognized sorting directory keyword!";

            public const string UnableToMapOrderToOrderOutputServiceModel
                = "Unable to map Order to OrderOutputServiceModel!";

            public const string InvalidOrderId = "Invalid order ID! Something went wrong!";
            public const string OrderServiceModelWithNewDataIsNull
                = "The OrderServiceModel with the new data is null!";

            public const string UnableToMapOrderServiceModelToOrder
                = "Unable to map OrderServiceModel to Order entity!";
        }

        /// <summary>
        ///  Provides constants for classes related to Product entity.
        /// </summary>
        public static class ProductRelated
        {
            public const string UnableToMapProductServiceModelToProduct
                = "AutoMapper: Unable to map ProductServiceModel to Product entity!";

            public const string UnableToMapProductToProductServiceModel
                = "AutoMapper: Unable to map Product entity to ProductServiceModel!";

            public const string ProductIdShouldNotBeNegativeOrZero
                = "The ID of the product should not be negative or zero!";

            public const string InvalidProductCategoryId = "Invalid category ID! Unknown category!";
            public const string InvalidProductId = "The ID of the product should not be negative or zero!";
        }

        /// <summary>
        ///  Provides constants for classes related to CartItem entity.
        /// </summary>
        public static class CartItemRelated
        {
            public const string NullContextInContextAccessor = "The HttpContext in the accessor is null!";
            public const string NoItemsForSpecifiedUser = "The cart of the specified user is empty!";
            public const string NullOwnerId = "The ID of the owner is null!";
            public const string InvalidProductId = "The ID of the product should not be negative or zero!";
            public const string InvalidQuantity = "The quantity of the product should not be negative or zero!";

            public const string UnableToMapCartItemToCartItemServiceModel
                = "AutoMapper: Unable to map CartItem to CartItemServiceModel!";

            public const string NullGuestId = "The ID of the guest is null!";
            public const string NullUserId = "The ID of the logged-in user is null!";
        }
    }
}