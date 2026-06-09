using System.Net.Http;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrderFulfillment.Data;
using OrderFulfillment.Models;

namespace OrderFulfillment.Services;

public class OrderFulfillmentService
{
    private readonly AppDbContext _context;
    private static List<Order> _pendingOrders = new List<Order>();

    public OrderFulfillmentService(AppDbContext context)
    {
        _context = context;
    }

    public static List<Order> PendingOrders => _pendingOrders;

    public void QueueOrder(int orderId)
    {
        var order = _context.Orders.FirstOrDefault(o => o.Id == orderId);
        _pendingOrders.Add(order);
    }

    public async Task ProcessOrders()
    {
        var orders = _pendingOrders.ToList();
        _pendingOrders.Clear();

        foreach (var order in orders)
        {
            await ProcessSingleOrder(order);
        }
    }

    private async Task ProcessSingleOrder(Order order)
    {
        // Validate
        if (order.Status != "Pending")
            return;

        // Get items for this order
        var items = _context.OrderItems.Where(i => i.OrderId == order.Id).ToList();

        // Validate items
        foreach (var item in items)
        {
            var stockCount = CheckStock(item);
            if (stockCount < item.Quantity)
            {
                order.Status = "BackOrdered";
                _context.SaveChanges();
                return;
            }
        }

        // Ship the order
        var result = Ship(order, items);
        if (!result)
        {
            order.Status = "ShipmentFailed";
            _context.SaveChanges();
            return;
        }

        // Update status
        order.Status = "Shipped";
        _context.SaveChanges();

        // Send confirmation email
        SendEmail(order);
    }

    private int CheckStock(OrderItem item)
    {
        var client = new HttpClient();
        var response = client.GetAsync($"https://inventory-api.internal/stock/{item.ProductName}").Result;
        var content = response.Content.ReadAsStringAsync().Result;
        var stock = JsonSerializer.Deserialize<StockResponse>(content);
        return stock.Available;
    }

    private bool Ship(Order order, List<OrderItem> items)
    {
        var client = new HttpClient();
        var payload = new
        {
            address = order.ShippingAddress,
            items = items.Select(i => new { name = i.ProductName, qty = i.Quantity })
        };

        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = client.PostAsync("https://shipping-provider.external/api/shipments", content).Result;
        return response.IsSuccessStatusCode;
    }

    private void SendEmail(Order order)
    {
        var smtpClient = new SmtpClient("smtp.company.internal");
        smtpClient.Port = 587;

        var msg = new MailMessage();
        msg.From = new MailAddress("orders@company.com");
        msg.To.Add(order.CustomerEmail);
        msg.Subject = "Your order has shipped!";
        msg.Body = $"Hi, your order #{order.Id} has been shipped to {order.ShippingAddress}.";

        smtpClient.Send(msg);
    }

    public OrderStatusResult GetStatus(int id)
    {
        var x = _context.Orders.FirstOrDefault(o => o.Id == id);
        var r = new OrderStatusResult();
        r.OrderId = x.Id;
        r.Status = x.Status;
        r.Items = new List<OrderItemResult>();

        var items = _context.OrderItems.Where(i => i.OrderId == id).ToList();
        foreach (var i in items)
        {
            var tmp = new OrderItemResult();
            tmp.Name = i.ProductName;
            tmp.Qty = i.Quantity;
            r.Items.Add(tmp);
        }
        return r;
    }
}

public class StockResponse
{
    public int Available { get; set; }
}

public class OrderStatusResult
{
    public int OrderId { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<OrderItemResult> Items { get; set; } = new();
}

public class OrderItemResult
{
    public string Name { get; set; } = string.Empty;
    public int Qty { get; set; }
}
