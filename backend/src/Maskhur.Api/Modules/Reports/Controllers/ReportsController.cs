using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Reports.Dtos;
using Maskhur.Api.Modules.Reports.Services;

namespace Maskhur.Api.Modules.Reports.Controllers;

public class ReportsController : BaseApiController
{
    private readonly ReportsService _service;

    public ReportsController(ReportsService service) => _service = service;

    [HttpGet("business/reports/sales")]
    [RequirePermission(Permissions.BusinessReportsView)]
    public async Task<ActionResult<ApiResponse<SalesReportDto>>> BusinessSalesReport([FromQuery] ReportQuery query, CancellationToken ct)
    {
        var result = await _service.BusinessSalesReport(query, ct);
        return Success(result);
    }

    [HttpGet("business/reports/points")]
    [RequirePermission(Permissions.BusinessReportsView)]
    public async Task<ActionResult<ApiResponse<PointsReportDto>>> BusinessPointsReport([FromQuery] ReportQuery query, CancellationToken ct)
    {
        var result = await _service.BusinessPointsReport(query, ct);
        return Success(result);
    }

    [HttpGet("admin/reports/members")]
    [RequirePermission(Permissions.ReportsMembers)]
    public async Task<ActionResult<ApiResponse<MembersReportDto>>> MembersReport([FromQuery] ReportQuery query, CancellationToken ct)
    {
        var result = await _service.MembersReport(query, ct);
        return Success(result);
    }

    [HttpGet("admin/reports/points")]
    [RequirePermission(Permissions.ReportsPoints)]
    public async Task<ActionResult<ApiResponse<PointsReportDto>>> PointsReport([FromQuery] ReportQuery query, CancellationToken ct)
    {
        var result = await _service.PointsReport(query, ct);
        return Success(result);
    }

    [HttpGet("admin/reports/settlements")]
    [RequirePermission(Permissions.ReportsSettlements)]
    public async Task<ActionResult<ApiResponse<SettlementsReportDto>>> SettlementsReport([FromQuery] ReportQuery query, CancellationToken ct)
    {
        var result = await _service.SettlementsReport(query, ct);
        return Success(result);
    }
}
