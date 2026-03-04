using Microsoft.EntityFrameworkCore;
using ProductionOrderService.Data;
using ProductionOrderService.Services;
using ProductionOrderService.GraphQL; 

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddHostedService<KafkaConsumerService>();

builder.Services
    .AddGraphQLServer()
    .AddQueryType<Query>()
    .AddProjections() // Enables SELECT optimization
    .AddFiltering()   // Enables WHERE clauses
    .AddSorting();    // Enables ORDER BY

builder.Services.AddControllers();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.UseCors("AllowAll");

app.MapGraphQL("/graphql");

app.Run();