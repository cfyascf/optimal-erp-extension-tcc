using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProductionOrderService.Entities;

public class ProductionOrder
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)] // The ID comes from SAP, we don't generate it
    public string OrderId { get; set; } = string.Empty;

    public string Material { get; set; } = string.Empty;
    
    public string BillOfMaterial { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public double ScheduledBasicStartTime { get; set; } // Unix Timestamp

    public DateTime CreatedAt { get; set; }

    public DateTime LastChangedAt { get; set; }

    // This field tracks when OUR microservice updated this record
    public DateTime LastSyncedAt { get; set; } = DateTime.UtcNow;
}