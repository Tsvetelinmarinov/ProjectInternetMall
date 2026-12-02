using AutoMapper;
using EMall.Core.ServiceModels;
using EMall.ViewModels;

namespace EMall.AutoMapper
{
    public class CartItemServiceModelMappingProfile : Profile
    {
        public CartItemServiceModelMappingProfile()
        {
            this.CreateMap<CartItemServiceModel, CartItemViewModel>()
                .ReverseMap();
        }
    }
}