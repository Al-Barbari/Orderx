using FoodItem.Application.DTOs;
using FoodItem.Application.DTOs.Conversions;
using FoodItem.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedLibrary.Responses;

namespace FoodItem.API.Controllers
{
    [Route("api/fooditems")]
    [ApiController]
    [Authorize]
    public class FoodItemsController(IFoodItem foodItemRepo) : ControllerBase
    {
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<FoodItemDTO>>> GetFoodItems()
        {
            var items = await foodItemRepo.GetAllAsync();
            var (_, list) = FoodItemConversions.FromEntity(null, items);
            return Ok(list ?? Enumerable.Empty<FoodItemDTO>());
        }

        [HttpGet("{id:int}")]
        [AllowAnonymous]
        public async Task<ActionResult<FoodItemDTO>> GetFoodItem(int id)
        {
            var item = await foodItemRepo.FindByIdAsync(id);
            if (item is null)
                return NotFound(new Response("Error", $"Food item {id} not found"));

            var (dto, _) = FoodItemConversions.FromEntity(item, null);
            return Ok(dto);
        }

        [HttpPost]
        public async Task<ActionResult<FoodItemDTO>> CreateFoodItem([FromBody] FoodItemDTO foodItemDto)
        {
            var entity = FoodItemConversions.ToEntity(foodItemDto);
            var response = await foodItemRepo.CreateAsync(entity);

            if (response.Status != "Success")
                return MapErrorResponse(response);

            var (createdDto, _) = FoodItemConversions.FromEntity(entity, null);
            return CreatedAtAction(nameof(GetFoodItem), new { id = entity.Id }, createdDto);
        }

        [HttpPut]
        public async Task<ActionResult<Response>> UpdateFoodItem([FromBody] FoodItemDTO foodItemDto)
        {
            var entity = FoodItemConversions.ToEntity(foodItemDto);
            var response = await foodItemRepo.UpdateAsync(entity);

            if (response.Status != "Success")
                return MapErrorResponse(response);

            return Ok(response);
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult<Response>> DeleteFoodItem(int id)
        {
            var response = await foodItemRepo.DeleteAsync(id);

            if (response.Status != "Success")
                return MapErrorResponse(response);

            return Ok(response);
        }

        private ActionResult MapErrorResponse(Response response)
        {
            if (response.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
                return NotFound(response);

            if (response.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
                return Conflict(response);

            if (response.Message.Contains("required", StringComparison.OrdinalIgnoreCase))
                return BadRequest(response);

            return StatusCode(StatusCodes.Status500InternalServerError, response);
        }
    }
}
