namespace EMall.Constants
{
    /// <summary>
    ///  Provides constants for members of WebMVC layer.
    /// </summary>
    public static class WebConstants
    {
        /// <summary>
        ///  Constants that is used in HomeController.
        /// </summary>
        public static class CatalogController
        {
            // Prefix for all errors related to AutoMapper.
            private const string AutoMapper = "AutoMapper error:";

            public const string UnableToMapCategoryOutputServiceModelsToCategoryOutputViewModels
                = $"{AutoMapper}Unable to map CategoryOutputServiceModels to CategoryOutputViewModels.";
        }

        /// <summary>
        ///  Provides common constants that are not related 
        ///  to any entity, service, controller or DTO.
        /// </summary>
        public static class Common
        {
            public const string NoDbConnectionKey = "Connection string 'DefaultConnection' not found.";

            public const string NoAdminEmail 
                = "Unable to retrieve the administrator email for setting up the administrator profile!";

            public const string NoAdminPassword 
                = "Unable to retrieve the administrator password for setting up the administrator profile!";

            public const string SuccessAdminCreate
                = "Successfully created administrator profile with email {0}!";

            public const string UnableToMigrateOnStartUp 
                = "Unsuccessful startup migration! Error message: {0}\n At: {1}\n";

            public const string UnableToCreateAdminRole 
                = "Unable to create role {0} in table AspNetRoles, because of system error.";

            public const string SuccessfullyCreateRole = "Successfully created role {0}!";
            public const string NoConfiguredDeveloperNameForXDeveloper = "No configured developer name!";
            public const string InvalidEmailData = "Invalid email data! Please check the email that you send!";
            public const string SMTPInvalidData = "Some of the SMTP server configuration values are invalid!";
            public const string InvalidEmailCoreData = "Some of the email values are invalid!";
        }

        /// <summary>
        ///  Provides classes with entities names that provides validation constants for it.
        /// </summary>
        public static class Validation
        {
            /// <summary>
            ///  Provides validation constants for OrderViewModel.
            /// </summary>
            public static class OrderViewModel
            {
                public const int CustomerNameMinLen = 2;
                public const int CustomerNameMaxLen = 100;
                public const int ShippingAddressMinLen = 5;
                public const int ShippingAddressMaxLen = 500;

                public const double PriceMin = 0.0;
                public const double PriceMax = 500_000;

                public const string CustomerNameIsRequired = "Customer`s name is required!";
                public const string InvalidCustomerNameLength = "Customer`s name should be between {2} and {1} characters!";
                public const string CustomerEmailIsRequired = "Customer email is required!";
                public const string InvalidCustomerEmail = "Invalid customer email!";
                public const string ShippingAddressIsRequired = "The client address for shipping is required!";
                public const string InvalidShippingAddressLength
                    = "Shipping address of the client should be between {2} and {1} characters!";

                public const string PriceIsRequired = "The price of the product is required!";
                public const string InvalidPriceRange = "The price of the product should be between {1} and {2} euro.";
                public const string StatusIsRequired = "Order status is required!";
            }
        }

        /// <summary>
        ///  Constants that are used in ProductsController.
        /// </summary>
        public static class ProductsController
        {
            public const string UnableToMapProductViewModelToProductServiceModel
                = "AutoMapper: Unable to map ProductViewModel to ProductServiceModel!";

            public const string UnableToMapProductServiceModelToProductViewModel
                = "AutoMapper: Unable to map ProductServiceModel to ProductViewModel!";

            public const string UnableToMapProductServiceModelsToProductViewModels
                = "AutoMapper: Unable to map ProductServiceModels to ProductViewModels!";

            public const string UnableToMapCategoryServiceModelToCategoryViewModel
                = "Unable to map CategoryServiceModel to CategoryViewModel!";

            public const string UnableToMapCategoryServiceModelsToCategoryViewModels
                = "Unable to map CategoryServiceModels to CategoryViewModels!";

            public const string ChoosePictureForTheProduct = "Please, choose picture for the product.";
            public const string InvalidPicture = "The picture shoul be JPEG, PNG or WEBP and should be up to 5 MB!";
            public const string PictureCannotBeSaved = "Picture cannot be saved!";
            public const string UnsuccessfullDeletingOfProduct = "Unssuccessfully deleting operation!";
        }

        /// <summary>
        ///  Constants that are used in CartController.
        /// </summary>
        public static class CartItemController
        {
            // Describes AJAX request type.
            public const string AJAX = "XMLHttpRequest";

            public const string UnableToMapCartItemServiceModelsToCartItemViewModels
                = "Unable to map CartItemServiceModels to CartItemViewModels!";

            public const string InvalidProductID = "The ID of the product should not be negative or zero!";
            public const string InvalidQuantity = "The qunatity of the product should be between 1 and 100!";
            public const string ProductNotFoundInCart = "The product with the specified ID was not found in the shopping cart!";
            public const string InvalidPayment = "Choose valid payment method, Please!";
            public const string PayWithCash = "Методът за плащане в кеш е избран.";
            public const string PayWithBank = "Методът за плащане чрез банков превод е избран.";
            public const string PayWithSomeTypeOfCard = "Методът за плащане с карта е избран.";
        }
    }
}