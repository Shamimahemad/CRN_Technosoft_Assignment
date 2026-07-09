using System.Collections.Generic;
using System.Threading.Tasks;
using AutoMapper;
using Application.DTOs;
using Application.DTOs.Common;
using Application.Interfaces;
using Domain.Entities;
using Domain.Exceptions;

namespace Application.Services;

public class ItemService : IItemService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public ItemService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<ItemDto> GetItemByIdAsync(int id)
    {
        var item = await _unitOfWork.Items.GetByIdAsync(id);
        if (item == null)
            throw new NotFoundException(nameof(Item), id);

        return _mapper.Map<ItemDto>(item);
    }

    public async Task<PagedResult<ItemDto>> GetPagedItemsAsync(PageRequest pageRequest)
    {
        var totalCount = await _unitOfWork.Items.CountAsync();
        var items = await _unitOfWork.Items.GetPagedAsync(pageRequest.PageNumber, pageRequest.PageSize);
        var itemDtos = _mapper.Map<IEnumerable<ItemDto>>(items);

        return new PagedResult<ItemDto>
        {
            Items = itemDtos,
            PageNumber = pageRequest.PageNumber,
            PageSize = pageRequest.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<IEnumerable<ItemDto>> GetItemsByProductIdAsync(int productId)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(productId);
        if (product == null)
            throw new NotFoundException(nameof(Product), productId);

        var items = await _unitOfWork.Items.GetItemsByProductIdAsync(productId);
        return _mapper.Map<IEnumerable<ItemDto>>(items);
    }

    public async Task<ItemDto> CreateItemAsync(CreateItemDto createItemDto)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(createItemDto.ProductId);
        if (product == null)
            throw new NotFoundException(nameof(Product), createItemDto.ProductId);

        var item = _mapper.Map<Item>(createItemDto);
        await _unitOfWork.Items.AddAsync(item);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<ItemDto>(item);
    }

    public async Task UpdateItemAsync(int id, UpdateItemDto updateItemDto)
    {
        var item = await _unitOfWork.Items.GetByIdAsync(id);
        if (item == null)
            throw new NotFoundException(nameof(Item), id);

        _mapper.Map(updateItemDto, item);
        _unitOfWork.Items.Update(item);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteItemAsync(int id)
    {
        var item = await _unitOfWork.Items.GetByIdAsync(id);
        if (item == null)
            throw new NotFoundException(nameof(Item), id);

        _unitOfWork.Items.Delete(item);
        await _unitOfWork.SaveChangesAsync();
    }
}
