using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionOrderService.Data;
using ProductionOrderService.Entities;

namespace ProductionOrderService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _context;

    public OrdersController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/orders
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductionOrder>>> GetOrders()
    {
        // Returns all orders from SQL (Fast read!)
        return await _context.ProductionOrders
                             .OrderByDescending(o => o.LastChangedAt)
                             .ToListAsync();
    }

    // GET: api/orders/5
    [HttpGet("{id}")]
    public async Task<ActionResult<ProductionOrder>> GetOrder(string id)
    {
        var order = await _context.ProductionOrders.FindAsync(id);

        if (order == null)
        {
            return NotFound();
        }

        return order;
    }
}