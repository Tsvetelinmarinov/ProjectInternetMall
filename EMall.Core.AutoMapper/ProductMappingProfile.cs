using AutoMapper;
using EMall.Core.ServiceModels;
using EMall.Data.EntityModels;

namespace EMall.Core.AutoMapper
{
    // Maps Product entity to Product service output model.
    public class ProductMappingProfile : Profile
    {
        public ProductMappingProfile()
        {
            // Map Product -> ProductOutputServiceModel.
            this.CreateMap<Product, ProductServiceModel>()
                .ForMember(
                    destination => destination.ImageUrls,
                    (options) =>
                    {
                        options.MapFrom((source) 
                            => source
                                .Images
                                .OrderBy(image => image.DisplayOrder)
                                .Select(image => image.ImageUrl)
                        );   
                    }
                );

            this.CreateMap<ProductServiceModel, Product>()
                .ForMember(
                    destination => destination.Images,
                    (options) => 
                    {
                        options.MapFrom((source)
                            => source
                                .ImageUrls
                                .Select((imageUrl, index) => new ProductImage
                                {
                                    ImageUrl = imageUrl,
                                    DisplayOrder = index + 1
                                })
                        );
                    }
                );
        }
    }
}