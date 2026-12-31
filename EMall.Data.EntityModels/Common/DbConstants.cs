namespace EMall.Data.EntityModels.Common
{
    /// <summary>
    ///  Provides constants for exceptions, validation etc. for Database layer types.
    /// </summary>
    public static class DbConstants
    {
        /// <summary>
        ///  Provides constants for entity validation.
        /// </summary>
        public static class Validation
        {
            #region Entity Product

            public const int ProductNameMinLen = 1;
            public const int ProductNameMaxLen = 100;
            public const int ProductDescriptionMaxLen = 5000;
            public const int ProductDescriptionMinLen = 20;

            public const double ProductPriceMin = 0.00;
            public const double ProductPriceMax = double.MaxValue;

            public const string ProductNameIsRequired = "Product name is required!";
            public const string InvalidProductNameLength = "Product name should be between {2} and {1} characters.";
            public const string InvalidProductDescriptionLength = "Product description should be between {1} and {2} characters.";

            #endregion
            #region Entity Category

            public const int CategoryNameMinLen = 2;
            public const int CategoryNameMaxLen = 40;
            public const int CategoryDescriptionMinLen = 10;
            public const int CategoryDescriptionMaxLen = 1000;

            public const string InvalidCategoryNameLength = "Category name should be between {2} and {1} characters.";
            public const string CategoryNameIsRequired = "Category name is required!";
            public const string InvalidCategoryDescription = "Category description should be between {2} and {1} characters.";
            public const string CategoryDescriptionIsRequired = "Category description is required.";

            #endregion
            #region Entity ProductClaim

            public const int ProductClaimNameMinLen = 2;
            public const int ProductClaimNameMaxLen = 100;
            public const int ProductClaimValueMinLen = 2;
            public const int ProductClaimValueMaxLen = 100;

            public const string ProductClaimNameIsRequired = "The name of the product claim is required!";
            public const string ProductClaimValueIsRequired = "The value of the product claim is required!";
            public const string InvalidProductClaimName = "The name of the product claim should be between {2} and {1} characters.";
            public const string InvalidProductClaimValue = "The value of the product claim should be between {2} and {1} characters.";

            #endregion
            #region Entity Order

            public const int OrderCustomerNameMinLen = 2;
            public const int OrderCustomerNameMaxLen = 100;

            public const double OrderPriceMin = 0.0;
            public const double OrderPriceMax = double.MaxValue;

            public const string InvalidOrderCustomerNameLength
                = "The name of the order's customer should be between {2} and {1} characters";

            #endregion
            #region ApplicationUser

            #region FirstName

            public const int ApplicationUserFirstNameMinLen = 2;
            public const int ApplicationUserFirstNameMaxLen = 100;

            public const string ApplicationUserFirstName_InvalidLength
                = "The length of the first name should be between {2} and {1} characters!";

            public const string ApplicationUserFirstNameIsRequired = "First name is required!";
            public const string ApplicationUserFirstNameShouldStartWithUppercaseLetter
                = "The first name should start with uppercase letter!";

            /// <summary>
            /// Matches a first name that starts with a Unicode uppercase letter and allows Unicode letters,
            /// combining marks, apostrophes, backticks, hyphens, and single spaces between name parts.
            /// Examples: Anna, Иван, O'Sean, Martin-Lucas, Maria del Carmen.
            /// </summary>
            public const string ApplicationUserFirstNameRegExValidator = @"^\p{Lu}[\p{L}\p{M}'`-]*(?: [\p{L}\p{M}'`-]+)*$";

            #endregion
            #region LastName

            public const int ApplicationUserLastNameMinLen = 2;
            public const int ApplicationUserLastNameMaxLen = 100;

            public const string ApplicationUserLastName_InvalidLength
                = "The length of the last name should be between {2} and {1} characters!";

            public const string ApplicationUserLastNameIsRequired = "Last name is required!";
            public const string ApplicationUserLastNameRegExValidator = @"^\p{Lu}[\p{L}\p{M}'`-]*(?: [\p{L}\p{M}'`-]+)*$";

            public const string ApplicationUserLastNameShouldStartWithUppercaseLetter
                = "The last name should start with uppercase letter!";

            #endregion
            #region BirthDate

            public const string BirthDateIsRequired = "Birth date is required!";

            #endregion

            #endregion
        }

        /// <summary>
        ///  Provides constant for Database layer types that are not
        ///  related to any entity.
        /// </summary>
        public static class AdminDashboardDataSeederRelated
        {
            public const string CategoriesDoesNotExist = "First we should create the first 6 categories!";
            public const string InvalidSeedProductsGrouping = "Seed products must be grouped evenly across the demo orders.";
            public const string NoMockOrdersAvailableInDb = "First we should create orders with IDs 1, 3 and 3.";
        }

        /// <summary>
        ///  Provides constants for entity Category related logic.
        /// </summary>
        public static class CategoryRelated
        {
            public const string NoCategoriesFromDb = "Something went wrong while retrieving the categories from the database!";
            public const string NoSuchCategoryWithThatName = "There is no category with that name in the database!";
        }

        /// <summary>
        /// Provides constants for entity Order related logic.
        /// </summary>
        public static class OrderRelated
        {
            public const string NoOrdersFromDb = "Something went wrong while retrieving the orders from the database.";
            public const string NoOrderFromDb = "Something went wrong while retrieving the order from the database.";
            public const string UpdatingOrderDTOIsNull 
                = "The Order entity that contains the new data for UPDATE operation is null!"; 
        }

        /// <summary>
        /// Provides constants for BaseRepository.cs logic.
        /// </summary>
        public static class BaseRepositoryRelated
        {
            public const string NoSuchEntity = "No such entity with that ID in the database.";    
        }

        /// <summary>
        /// Provides constants for OrderProduct entity related types.
        /// </summary>
        public static class OrderProductRelated
        {
            public const string NoSuchOrderOrProducts = "No such order, or no such products!";
        }

        /// <summary>
        /// Provides constants for entity Product related logic.
        /// </summary>
        public static class ProductRelated
        {
            public const string NoSuchProductInDb = "Product with the specified ID was not found in the database!";
            public const string NoImagesFromDb = "Product images for product with the specified ID was not found in the database!";

        }

        /// <summary>
        /// Provides constants for entity CartItem related logic.
        /// </summary>
        public static class CartItemRelated
        {
            public const string NoItemsForSpecifiedUser
                = "There are no cart items for the user with the specified ID in the database!";

            public const string NoSuchItem = "No such cart item with that ID and product ID in the database!";
        }
    }
}