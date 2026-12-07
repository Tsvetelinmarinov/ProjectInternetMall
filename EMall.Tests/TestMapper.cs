using AutoMapper;
using EMall.AutoMapper;
using EMall.Core.AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;

namespace EMall.Tests;

internal static class TestMapper
{
    public static IMapper Create()
    {
        var configuration = new MapperConfiguration(
            cfg =>
            {
                cfg.AddMaps(typeof(ProductMappingProfile).Assembly);
                cfg.AddMaps(typeof(ProductServiceMappingProfile).Assembly);
            },
            NullLoggerFactory.Instance);

        return configuration.CreateMapper();
    }
}
