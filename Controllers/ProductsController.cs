using ApiEcommerce.Models;
using ApiEcommerce.Models.Dtos;
using ApiEcommerce.Models.Dtos.Responses;
using ApiEcommerce.Repository.IRepository;
using Asp.Versioning;
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiEcommerce.Controllers
{
  [Authorize(Roles = "Admin")]
  [Route("api/v{version:apiVersion}/[controller]")]
  [ApiController]
  [ApiVersionNeutral]
  public class ProductsController : ControllerBase
  {
    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;

    public ProductsController
    (
      IProductRepository productRepository,
      ICategoryRepository categoryRepository
    )
    {
      _productRepository = productRepository;
      _categoryRepository = categoryRepository;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetProducts()
    {
      var products = _productRepository.GetProducts();
      var productsDto = products.Adapt<List<ProductDto>>();
      return Ok(productsDto);
    }

    [HttpGet("{productId:int}", Name = "GetProduct")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetProduct(int productId)
    {
      var product = _productRepository.GetProduct(productId);
      if (product == null)
        return NotFound($"La categoría con el id {productId} no existe");

      var productDto = product.Adapt<ProductDto>();
      return Ok(productDto);
    }

    [HttpGet("Paged", Name = "GetProductsInPage")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetProductsInPages([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 5)
    {
      if (pageNumber < 1 || pageSize < 1)
        return BadRequest("Los parámetros de paginación no son válidos");

      var totalProducts = _productRepository.GetTotalProducts();
      var totalPages = (int)Math.Ceiling((double)totalProducts / pageSize);

      if (pageNumber > totalPages)
        return NotFound("No hay más páginas disponibles");

      var products = _productRepository.GetProductsInPages(pageNumber, pageSize);
      var productDto = products.Adapt<List<ProductDto>>();

      var paginationResponse = new PaginationResponse<ProductDto>
      {
        PageNumber = pageNumber,
        PageSize = pageSize,
        TotalPages = totalPages,
        Items = productDto
      };

      return Ok(paginationResponse);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public IActionResult CreateProduct([FromForm] CreateProductDto createProductDto)
    {
      if (createProductDto == null)
        return BadRequest(ModelState);

      if (_productRepository.ProductExists(createProductDto.Name))
      {
        ModelState.AddModelError("CustomError", $"El producto {createProductDto.Name} ya existe");
        return BadRequest(ModelState);
      }

      if (!_categoryRepository.CategoryExist(createProductDto.CategoryId))
      {
        ModelState.AddModelError("CustomError", $"La categoría con id {createProductDto.CategoryId} no existe");
        return BadRequest(ModelState);
      }

      var product = createProductDto.Adapt<Product>();

      // Agregando imagen
      if (createProductDto.Image != null)
      {
        UploadProductImage(createProductDto, product);
      }
      else
      {
        product.ImgUrl = "https://placehold.co/300x300";
      }

      if (!_productRepository.CreateProduct(product))
      {
        ModelState.AddModelError("CustomError", $"Algo salió mal al guardar el producto {product.Name}");
        return StatusCode(500, ModelState);
      }

      var createdProduct = _productRepository.GetProduct(product.ProductId);
      var productDto = createdProduct.Adapt<ProductDto>();
      return CreatedAtRoute("GetProduct", new { productId = product.ProductId }, productDto);
    }

    [HttpGet("searchProductByCategory/{categoryId:int}", Name = "GetProductsForCategory")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetProductsForCategory(int categoryId)
    {
      var products = _productRepository.GetProductsForCategory(categoryId);
      if (products?.Count == 0)
        return NotFound($"No existen productos con la categoría: {categoryId}");

      var productsDto = products.Adapt<List<ProductDto>>();
      return Ok(productsDto);
    }

    [HttpGet("searchProductByNameDescription/{searchTerm}", Name = "SearchProducts")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult SearchProducts(string searchTerm)
    {
      var product = _productRepository.SearchProducts(searchTerm);
      if (product?.Count == 0)
        return NotFound($"No existe {searchTerm} en los registros");

      var productDto = product.Adapt<List<ProductDto>>();
      return Ok(productDto);
    }

    [HttpPatch("buyProduct/{productName}/{quantity:int}", Name = "BuyProduct")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult BuyProduct(string productName, int quantity)
    {
      if (string.IsNullOrWhiteSpace(productName) || quantity <= 0)
        return BadRequest("El nombre del proudcto o la cantidad no son válidos");

      var foundProduct = _productRepository.ProductExists(productName);

      if (!foundProduct)
        return NotFound($"El producto '{productName}' no existe");

      if (!_productRepository.BuyProduct(productName, quantity))
      {
        ModelState.AddModelError("CustomError", $"No se pudo comprar el producto {productName} o la cantidad solicitada es mayor al stock disponible");
        return BadRequest(ModelState);
      }

      var units = quantity == 1 ? "unidad" : "unidades";
      return Ok($"Se compró {quantity} {units} del producto '{productName}'");
    }

    [HttpPut("{productId:int}", Name = "UpdateProduct")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult UpdateProduct(int productId, [FromForm] UpdateProductDto updateProductDto)
    {
      if (updateProductDto == null)
        return BadRequest(ModelState);

      if (!_productRepository.ProductExists(productId))
      {
        ModelState.AddModelError("CustomError", $"El producto no existe");
        return BadRequest(ModelState);
      }

      if (!_categoryRepository.CategoryExist(updateProductDto.CategoryId))
      {
        ModelState.AddModelError("CustomError", $"La categoría con el {updateProductDto.CategoryId} no existe");
        return BadRequest(ModelState);
      }

      var product = updateProductDto.Adapt<Product>();
      product.ProductId = productId;

      // Agregando imagen
      if (updateProductDto.Image != null)
      {
        UploadProductImage(updateProductDto, product);
      }
      else
      {
        product.ImgUrl = "https://placehold.co/300x300";
      }

      if (!_productRepository.UpdateProduct(product))
      {
        ModelState.AddModelError("CustomError", $"Algo salió mal al actualizar el registro {product.Name}");
        return StatusCode(500, ModelState);
      }
      return NoContent();
    }

    private void UploadProductImage(dynamic productDto, Product product)
    {
      string fileName = product.ProductId + Guid.NewGuid().ToString() + Path.GetExtension(productDto.Image.FileName);
      var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "ProductsImages");

      if (!Directory.Exists(imagesFolder))
      {
        Directory.CreateDirectory(imagesFolder);
      }

      var filePath = Path.Combine(imagesFolder, fileName);

      FileInfo file = new FileInfo(filePath);

      if (file.Exists)
      {
        file.Delete();
      }

      using var fileStream = new FileStream(filePath, FileMode.Create);
      productDto.Image.CopyTo(fileStream);

      var baseUrl = $"{HttpContext.Request.Scheme}://{HttpContext.Request.Host.Value}{HttpContext.Request.PathBase.Value}";
      product.ImgUrl = $"{baseUrl}/ProductsImages/{fileName}";
      product.ImgUrlLocal = filePath;
    }

    [HttpDelete("{productId:int}", Name = "DeleteProduct")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult DeleteProduct(int productId)
    {
      if (productId == 0)
        return BadRequest(ModelState);

      var product = _productRepository.GetProduct(productId);

      if (product == null)
        return NotFound($"El producto no existe");

      if (!_productRepository.DeleteProduct(product))
      {
        ModelState.AddModelError("CustomError", $"Algo salió mal al eliminar el producto {product.Name}");
        return StatusCode(500, ModelState);
      }
      return NoContent();
    }

  }
}
