using System.Collections.Generic;
using System.Threading.Tasks;
using Application.DTOs;
using Application.DTOs.Common;

namespace Application.Interfaces;

public interface IItemService
{
    Task<ItemDto> GetItemByIdAsync(int id);
    Task<PagedResult<ItemDto>> GetPagedItemsAsync(PageRequest pageRequest);
    Task<IEnumerable<ItemDto>> GetItemsByProductIdAsync(int productId);
    Task<ItemDto> CreateItemAsync(CreateItemDto createItemDto);
    Task UpdateItemAsync(int id, UpdateItemDto updateItemDto);
    Task DeleteItemAsync(int id);
}
