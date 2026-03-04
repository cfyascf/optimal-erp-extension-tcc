using HotChocolate.Data;
using ProductionOrderService.Data;
using ProductionOrderService.Entities;

namespace ProductionOrderService.GraphQL;

public class Query
{
    // Tell HotChocolate to translate Frontend queries directly into SQL
    [UsePaging]
    [UseProjection] 
    [UseFiltering]
    [UseSorting]
    public IQueryable<ProductionOrder> GetOrders([Service] AppDbContext context)
    {
        // Giving HotChocolate the "pipe" to the database providing an IQueryable.
        return context.ProductionOrders;
    }
}