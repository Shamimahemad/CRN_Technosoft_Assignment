using System.Collections.Generic;
using System.Threading.Tasks;
using AutoMapper;
using Application.DTOs;
using Application.DTOs.Common;
using Application.Interfaces;
using Domain.Entities;
using Domain.Exceptions;

namespace Application.Services;

public class ProductService : IProductService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public ProductService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<ProductDto> GetProductByIdAsync(int id)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id);
        if (product == null)
            throw new NotFoundException(nameof(Product), id);

        return _mapper.Map<ProductDto>(product);
    }

    public async Task<PagedResult<ProductDto>> GetPagedProductsAsync(PageRequest pageRequest)
    {
        var totalCount = await _unitOfWork.Products.CountAsync();
        var products = await _unitOfWork.Products.GetPagedAsync(pageRequest.PageNumber, pageRequest.PageSize);
        var productDtos = _mapper.Map<IEnumerable<ProductDto>>(products);

        return new PagedResult<ProductDto>
        {
            Items = productDtos,
            PageNumber = pageRequest.PageNumber,
            PageSize = pageRequest.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductDto createProductDto)
    {
        var exists = await _unitOfWork.Products.ExistsAsync(createProductDto.ProductName);
        if (exists)
            throw new ValidationException($"Product with name '{createProductDto.ProductName}' already exists.");

        var product = _mapper.Map<Product>(createProductDto);
        await _unitOfWork.Products.AddAsync(product);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<ProductDto>(product);
    }

    public async Task UpdateProductAsync(int id, UpdateProductDto updateProductDto)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id);
        if (product == null)
            throw new NotFoundException(nameof(Product), id);

        if (product.ProductName != updateProductDto.ProductName)
        {
            var exists = await _unitOfWork.Products.ExistsAsync(updateProductDto.ProductName);
            if (exists)
                throw new ValidationException($"Product with name '{updateProductDto.ProductName}' already exists.");
        }

        _mapper.Map(updateProductDto, product);
        _unitOfWork.Products.Update(product);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteProductAsync(int id)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id);
        if (product == null)
            throw new NotFoundException(nameof(Product), id);

        _unitOfWork.Products.Delete(product);
        await _unitOfWork.SaveChangesAsync();
    }
}
