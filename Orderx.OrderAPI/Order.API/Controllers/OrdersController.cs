using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Order.Application.DTOs;
using Order.Application.DTOs.Conversions;
using Order.Application.Interfaces;
using SharedLibrary.Responses;
using System.Security.Claims;

namespace Order.API.Controllers
{
    [Route("api/orders")]
    [ApiController]
    [Authorize]
    public class OrdersController(IOrder orderRepo, IOrderService orderService) : ControllerBase
    {
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<OrderDTO>>> GetOrders()
        {
            var orders = await orderRepo.GetAllAsync();
            var (_, list) = OrderConversions.FromEntity(null, orders);
            return Ok(list ?? Enumerable.Empty<OrderDTO>());
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<OrderDTO>> GetOrder(int id)
        {
            var order = await orderRepo.FindByIdAsync(id);
            if (order is null)
                return NotFound(new Response("Error", $"Order {id} not found"));

            if (!IsOwnerOrAdmin(order.ClientId))
                return Forbid();

            var (dto, _) = OrderConversions.FromEntity(order, null);
            return Ok(dto);
        }

        [HttpGet("client/{clientId:int}")]
        public async Task<ActionResult<IEnumerable<OrderDTO>>> GetOrdersByClient(int clientId)
        {
            if (!IsOwnerOrAdmin(clientId))
                return Forbid();

            var orders = await orderService.GetOrdersByClientIdAsync(clientId);
            return Ok(orders);
        }

        [HttpGet("details/{orderId:int}")]
        public async Task<ActionResult<OrderDetailsDTO>> GetOrderDetails(int orderId, CancellationToken cancellationToken)
        {
            var details = await orderService.GetOrderDetailsAsync(orderId, cancellationToken);
            if (details is null)
                return NotFound(new Response("Error", $"Order {orderId} not found"));

            if (!IsOwnerOrAdmin(details.ClientId))
                return Forbid();

            return Ok(details);
        }

        [HttpPost]
        public async Task<ActionResult<Response>> CreateOrder([FromBody] OrderDTO orderDto, CancellationToken cancellationToken)
        {
            if (!IsOwnerOrAdmin(orderDto.ClientId))
                return Forbid();

            var response = await orderService.PlaceOrderAsync(orderDto, cancellationToken);
            if (response.Status != "Success")
                return MapErrorResponse(response);

            return StatusCode(StatusCodes.Status201Created, response);
        }

        [HttpPut]
        public async Task<ActionResult<Response>> UpdateOrder([FromBody] OrderDTO orderDto, CancellationToken cancellationToken)
        {
            var existing = await orderRepo.FindByIdAsync(orderDto.Id);
            if (existing is null)
                return NotFound(new Response("Error", $"Order {orderDto.Id} not found"));

            if (!IsOwnerOrAdmin(existing.ClientId))
                return Forbid();

            var response = await orderService.UpdateOrderAsync(orderDto, cancellationToken);
            if (response.Status != "Success")
                return MapErrorResponse(response);

            return Ok(response);
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult<Response>> DeleteOrder(int id)
        {
            var existing = await orderRepo.FindByIdAsync(id);
            if (existing is null)
                return NotFound(new Response("Error", $"Order {id} not found"));

            if (!IsOwnerOrAdmin(existing.ClientId))
                return Forbid();

            var response = await orderRepo.DeleteAsync(id);
            if (response.Status != "Success")
                return MapErrorResponse(response);

            return Ok(response);
        }

        private bool IsOwnerOrAdmin(int clientId)
        {
            if (User.IsInRole("Admin"))
                return true;

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(userIdClaim, out var userId) && userId == clientId;
        }

        private ActionResult MapErrorResponse(Response response)
        {
            if (response.Message.Contains("not found", StringComparison.OrdinalIgnoreCase) &&
                !response.Message.Contains("Food item", StringComparison.OrdinalIgnoreCase))
                return NotFound(response);

            if (response.Message.Contains("Food item", StringComparison.OrdinalIgnoreCase) ||
                response.Message.Contains("Insufficient stock", StringComparison.OrdinalIgnoreCase))
                return BadRequest(response);

            return StatusCode(StatusCodes.Status500InternalServerError, response);
        }
    }
}
