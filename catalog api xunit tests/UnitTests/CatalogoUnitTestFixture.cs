using AutoMapper;
using catalog_api.Context;
using catalog_api.DTOs.Mappings;
using catalog_api.Repositories;
using catalog_api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace catalog_api_xunit_tests.UnitTests;

public class CatalogoUnitTestFixture
{
    public IUnitOfWork repository;
    public IMapper mapper;
    public IMemoryCache cache;

    public static DbContextOptions<AppDbContext> dbContextOptions { get; }

    public static string connectionString =
        "Server=localhost;Database=CatalogoDB;Uid=root;Pwd=your_password;";

    static CatalogoUnitTestFixture()
    {
        dbContextOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseMySql(connectionString, ServerVersion.AutoDetect(connectionString))
            .Options;
    }

    public CatalogoUnitTestFixture()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile(new CatalogoDTOMappingProfile());
        });

        mapper = config.CreateMapper();
        
        var context = new AppDbContext(dbContextOptions);

        repository = new UnitOfWork(context);

        cache = new MemoryCache(new MemoryCacheOptions());
    }
}
