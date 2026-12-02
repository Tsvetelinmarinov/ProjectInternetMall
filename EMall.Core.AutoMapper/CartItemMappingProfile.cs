using AutoMapper;
using EMall.Core.ServiceModels;
using EMall.Data.EntityModels;

namespace EMall.Core.AutoMapper
{
    public class CartItemMappingProfile : Profile
    {
        public CartItemMappingProfile()
        {
            this.CreateMap<CartItem, CartItemServiceModel>()
                .ReverseMap();
        }
    }
}