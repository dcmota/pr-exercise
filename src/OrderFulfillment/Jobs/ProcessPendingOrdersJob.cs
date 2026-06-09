using OrderFulfillment.Services;

namespace OrderFulfillment.Jobs;

public class ProcessPendingOrdersJob : BackgroundService
{
    private readonly OrderFulfillmentService _service;

    public ProcessPendingOrdersJob(OrderFulfillmentService service)
    {
        _service = service;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            if (OrderFulfillmentService.PendingOrders.Count > 0)
            {
                await _service.ProcessOrders();
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}
