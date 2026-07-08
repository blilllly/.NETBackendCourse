using ApiEcommerce.Models;
using ApiEcommerce.Models.Dtos;
using Mapster;

namespace ApiEcommerce.Mapping;

public static class MapsterConfiguration
{
  public static void Register()
  {
    TypeAdapterConfig<Product, ProductDto>.NewConfig()
      .Map(dest => dest.CategoryName, src => src.Category != null ? src.Category.Name : string.Empty);

    TypeAdapterConfig<Category, CategoryDto>.NewConfig();
    TypeAdapterConfig<Category, CreateCategoryDto>.NewConfig();

    TypeAdapterConfig<User, UserDto>.NewConfig();
    TypeAdapterConfig<User, CreateUserDto>.NewConfig();
    TypeAdapterConfig<User, UserLoginDto>.NewConfig();
    TypeAdapterConfig<User, UserLoginResponseDto>.NewConfig();
    TypeAdapterConfig<ApplicationUser, UserDataDto>.NewConfig();
    TypeAdapterConfig<ApplicationUser, UserDto>.NewConfig();

    TypeAdapterConfig<Product, CreateProductDto>.NewConfig();
    TypeAdapterConfig<Product, UpdateProductDto>.NewConfig();
  }
}
