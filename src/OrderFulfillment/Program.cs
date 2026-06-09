using Microsoft.EntityFrameworkCore;
using OrderFulfillment.Data;
using OrderFulfillment.Jobs;
using OrderFulfillment.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddSingleton<OrderFulfillmentService>();
builder.Services.AddHostedService<ProcessPendingOrdersJob>();

var app = builder.Build();

app.MapControllers();
app.Run();
