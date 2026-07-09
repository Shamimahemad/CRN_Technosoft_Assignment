using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;
using Application.DTOs;
using Application.DTOs.Common;
using Application.Interfaces;
using API.Filters;

namespace API.Controllers.v1;

[Authorize]
[ApiVersion("1.0")]
[TypeFilter(typeof(ApiExceptionFilterAttribute))]
public class ItemsController : BaseApiController
{
    private readonly IItemService _itemService;

    public ItemsController(IItemService itemService)
    {
        _itemService = itemService;
    }

    [HttpGet]
    public async Task<IActionResult> GetPaged([FromQuery] PageRequest pageRequest)
    {
        var result = await _itemService.GetPagedItemsAsync(pageRequest);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _itemService.GetItemByIdAsync(id);
        return Ok(item);
    }

    [HttpGet("product/{productId:int}")]
    public async Task<IActionResult> GetByProductId(int productId)
    {
        var items = await _itemService.GetItemsByProductIdAsync(productId);
        return Ok(items);
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    [TypeFilter(typeof(ValidationFilterAttribute))]
    public async Task<IActionResult> Create([FromBody] CreateItemDto createItemDto)
    {
        var item = await _itemService.CreateItemAsync(createItemDto);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Administrator")]
    [TypeFilter(typeof(ValidationFilterAttribute))]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateItemDto updateItemDto)
    {
        await _itemService.UpdateItemAsync(id, updateItemDto);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Delete(int id)
    {
        await _itemService.DeleteItemAsync(id);
        return NoContent();
    }
}
