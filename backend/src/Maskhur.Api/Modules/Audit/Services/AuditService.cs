using System.Text.Json;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Audit.Dtos;
using Maskhur.Api.Modules.Audit.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Audit.Services;

public class AuditService
{
    private readonly AppDbContext _db;
    private readonly CurrentUser _user;
    private readonly IHttpContextAccessor _http;

    public AuditService(AppDbContext db, CurrentUser user, IHttpContextAccessor http)
    {
        _db = db;
        _user = user;
        _http = http;
    }

    /// <summary>Call from any service after a sensitive operation (login, status change, refund, approval...).</summary>
    public async Task LogAsync(string action, string entityType, Guid? entityId,
        object? oldValues = null, object? newValues = null, CancellationToken ct = default)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            StaffUserId = _user.IsStaff ? _user.UserIdOrNull : null,
            MemberId = _user.IsMember ? _user.UserIdOrNull : null,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            OldValues = oldValues is null ? null : JsonSerializer.Serialize(oldValues),
            NewValues = newValues is null ? null : JsonSerializer.Serialize(newValues),
            IpAddress = _http.HttpContext?.Connection.RemoteIpAddress?.ToString()
        });
        await _db.SaveChangesAsync(ct);
    }

    public Task<PagedResult<AuditLogDto>> ListAuditLogs(AuditQuery query, CancellationToken ct)
    {
        var q = _db.AuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Action)) q = q.Where(a => a.Action == query.Action);
        if (!string.IsNullOrWhiteSpace(query.EntityType)) q = q.Where(a => a.EntityType == query.EntityType);
        if (query.StaffUserId.HasValue) q = q.Where(a => a.StaffUserId == query.StaffUserId);
        if (query.From.HasValue) q = q.Where(a => a.CreatedAt >= query.From);
        if (query.To.HasValue) q = q.Where(a => a.CreatedAt <= query.To);

        return q.OrderByDescending(a => a.CreatedAt)
            .Select(a => new AuditLogDto
            {
                Id = a.Id, StaffUserId = a.StaffUserId, MemberId = a.MemberId, Action = a.Action,
                EntityType = a.EntityType, EntityId = a.EntityId, OldValues = a.OldValues,
                NewValues = a.NewValues, IpAddress = a.IpAddress, CreatedAt = a.CreatedAt
            })
            .ToPagedAsync(query, ct);
    }

    public async Task<AuditLogDto> GetAuditLog(Guid id, CancellationToken ct)
    {
        var a = await _db.AuditLogs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new NotFoundException("Audit log not found.");
        return new AuditLogDto
        {
            Id = a.Id, StaffUserId = a.StaffUserId, MemberId = a.MemberId, Action = a.Action,
            EntityType = a.EntityType, EntityId = a.EntityId, OldValues = a.OldValues,
            NewValues = a.NewValues, IpAddress = a.IpAddress, CreatedAt = a.CreatedAt
        };
    }
}
