using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Reports.Dtos;

public class ReportQuery
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public Guid? BusinessId { get; set; }
    public Guid? BranchId { get; set; }
}

public class ReportRowDto
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
}

public class SalesReportDto
{
    public decimal TotalSales { get; set; }
    public int TransactionCount { get; set; }
    public List<ReportRowDto> Rows { get; set; } = new();
}

public class PointsReportDto
{
    public long Earned { get; set; }
    public long Redeemed { get; set; }
    public long Expired { get; set; }
    public List<ReportRowDto> Rows { get; set; } = new();
}

public class MembersReportDto
{
    public int TotalMembers { get; set; }
    public int NewMembers { get; set; }
    public int ActiveMembers { get; set; }
    public List<ReportRowDto> Rows { get; set; } = new();
}

public class SettlementsReportDto
{
    public decimal TotalPayable { get; set; }
    public decimal TotalPaid { get; set; }
    public List<ReportRowDto> Rows { get; set; } = new();
}

