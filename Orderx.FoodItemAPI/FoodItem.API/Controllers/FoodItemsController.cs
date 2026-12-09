using FoodItem.Application.DTOs;
using FoodItem.Application.DTOs.Conversions;
using FoodItem.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using SharedLibrary.Responses;

namespace FoodItem.API.Controllers
{
    [Route("api/fooditems")]
    [ApiController]
    public class FoodItemsController(IFoodItem foodItemRepo) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IEnumerable<FoodItemDTO>>> GetFoodItems()
        {
            var items = await foodItemRepo.GetAllAsync();
            var (_, list) = FoodItemConversions.FromEntity(null, items);
            return Ok(list ?? Enumerable.Empty<FoodItemDTO>());
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<FoodItemDTO>> GetFoodItem(int id)
        {
            var item = await foodItemRepo.FindByIdAsync(id);
            if (item is null)
                return NotFound(new Response("Error", $"Food item {id} not found"));

            var (dto, _) = FoodItemConversions.FromEntity(item, null);
            return Ok(dto);
        }

        [HttpPost]
        public async Task<ActionResult<Response>> CreateFoodItem([FromBody] FoodItemDTO foodItemDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var entity = FoodItemConversions.ToEntity(foodItemDto);
            var response = await foodItemRepo.CreateAsync(entity);

            if (response.Status != "Success")
                return BadRequest(response);

            return CreatedAtAction(nameof(GetFoodItem), new { id = entity.Id }, response);
        }

        [HttpPut]
        public async Task<ActionResult<Response>> UpdateFoodItem([FromBody] FoodItemDTO foodItemDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var entity = FoodItemConversions.ToEntity(foodItemDto);
            var response = await foodItemRepo.UpdateAsync(entity);

            if (response.Status != "Success")
                return NotFound(response);

            return Ok(response);
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult<Response>> DeleteFoodItem(int id)
        {
            var response = await foodItemRepo.DeleteAsync(id);

            if (response.Status != "Success")
                return NotFound(response);

            return Ok(response);
        }
    }
}
