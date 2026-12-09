using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Staff.Models;

public class StaffBranchAssignment : BaseEntity
{
    public Guid StaffUserId { get; set; }
    public Guid BranchId { get; set; }
}
