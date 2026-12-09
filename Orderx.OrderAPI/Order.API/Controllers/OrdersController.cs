using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Order.Application.DTOs;
using Order.Application.DTOs.Conversions;
using Order.Application.Interfaces;
using SharedLibrary.Responses;

namespace Order.API.Controllers
{
    [Route("api/orders")]
    [ApiController]
    [Authorize]
    public class OrdersController(IOrder orderRepo, IOrderService orderService) : ControllerBase
    {
        [HttpGet]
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

            var (dto, _) = OrderConversions.FromEntity(order, null);
            return Ok(dto);
        }

        [HttpGet("client/{clientId:int}")]
        public async Task<ActionResult<IEnumerable<OrderDTO>>> GetOrdersByClient(int clientId)
        {
            var orders = await orderService.GetOrdersByClientIdAsync(clientId);
            return Ok(orders);
        }

        [HttpGet("details/{orderId:int}")]
        public async Task<ActionResult<OrderDetailsDTO>> GetOrderDetails(int orderId, CancellationToken cancellationToken)
        {
            var details = await orderService.GetOrderDetailsAsync(orderId, cancellationToken);
            if (details is null)
                return NotFound(new Response("Error", $"Order {orderId} not found"));

            return Ok(details);
        }

        [HttpPost]
        public async Task<ActionResult<Response>> CreateOrder([FromBody] OrderDTO orderDto, CancellationToken cancellationToken)
        {
            var response = await orderService.PlaceOrderAsync(orderDto, cancellationToken);
            if (response.Status != "Success")
                return BadRequest(response);

            return StatusCode(StatusCodes.Status201Created, response);
        }

        [HttpPut]
        public async Task<ActionResult<Response>> UpdateOrder([FromBody] OrderDTO orderDto)
        {
            var entity = OrderConversions.ToEntity(orderDto);
            var response = await orderRepo.UpdateAsync(entity);

            if (response.Status != "Success")
                return NotFound(response);

            return Ok(response);
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult<Response>> DeleteOrder(int id)
        {
            var response = await orderRepo.DeleteAsync(id);
            if (response.Status != "Success")
                return NotFound(response);

            return Ok(response);
        }
    }
}
