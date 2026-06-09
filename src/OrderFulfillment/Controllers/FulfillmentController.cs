using Microsoft.AspNetCore.Mvc;
using OrderFulfillment.Models;
using OrderFulfillment.Services;

namespace OrderFulfillment.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FulfillmentController : ControllerBase
{
    private readonly OrderFulfillmentService _service;

    public FulfillmentController(OrderFulfillmentService service)
    {
        _service = service;
    }

    [HttpPost("queue/{orderId}")]
    public IActionResult QueueOrder(int orderId)
    {
        _service.QueueOrder(orderId);
        return Ok(new { message = "Order queued for fulfillment" });
    }

    [HttpGet("pending")]
    public IActionResult GetPendingOrders()
    {
        var pending = OrderFulfillmentService.PendingOrders;
        return Ok(pending);
    }

    [HttpGet("status/{id}")]
    public IActionResult GetOrderStatus(int id)
    {
        var result = _service.GetStatus(id);
        return Ok(result);
    }

    [HttpPost("process")]
    public async Task<IActionResult> TriggerProcessing()
    {
        await _service.ProcessOrders();
        return Ok(new { message = "Processing complete" });
    }
}
