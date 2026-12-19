using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Integrations.Models;

/// <summary>
/// One shop (Odoo "POS configuration") of a billing system that serves several businesses and branches, and the Maskhur business and branch it belongs to.
/// When a connection has no rows here, it works exactly as before: everything goes to the connection's own business.
/// </summary>
public class PosShop : BaseEntity
{
    public Guid PosIntegrationId { get; set; }
    /// <summary>Odoo: the id of the POS configuration (pos.config).</summary>
    [MaxLength(100)]
    public string ExternalId { get; set; } = string.Empty;
    [MaxLength(200)]
    public string ExternalName { get; set; } = string.Empty;
    /// <summary>Odoo company the shop belongs to. Products of that company are imported into the mapped business.</summary>
    public int? ExternalCompanyId { get; set; }
    [MaxLength(200)]
    public string? ExternalCompanyName { get; set; }
    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
}