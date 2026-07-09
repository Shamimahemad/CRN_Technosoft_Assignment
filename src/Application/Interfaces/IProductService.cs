using System.Threading.Tasks;
using Application.DTOs;
using Application.DTOs.Common;

namespace Application.Interfaces;

public interface IProductService
{
    Task<ProductDto> GetProductByIdAsync(int id);
    Task<PagedResult<ProductDto>> GetPagedProductsAsync(PageRequest pageRequest);
    Task<ProductDto> CreateProductAsync(CreateProductDto createProductDto);
    Task UpdateProductAsync(int id, UpdateProductDto updateProductDto);
    Task DeleteProductAsync(int id);
}
