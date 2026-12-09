using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.CardNotifications.Dtos;
using Maskhur.Api.Modules.CardNotifications.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.CardNotifications.Services;

/// <summary>Member notifications (the in-app inbox) and the phone push-token registry.</summary>
public class NotificationsService
{
    private static readonly string[] Platforms = { "android", "ios", "web" };

    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;

    public NotificationsService(AppDbContext db, CurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    private Guid MemberId() => _currentUser.IsMember ? _currentUser.UserId : throw new ForbiddenException("This is for members only.");

    // POST /api/v1/notifications/devices  (the same token is moved to the newest signed-in member)
    public async Task<DeviceDto> RegisterDevice(RegisterDeviceDto request, CancellationToken ct)
    {
        var me = MemberId();
        var platform = request.Platform.Trim().ToLowerInvariant();
        if (!Platforms.Contains(platform)) throw new BadRequestException("Platform must be android, ios or web.");
        var token = request.PushToken.Trim();
        if (token.Length < 8 || token.Length > 1024) throw new BadRequestException("The push token is not valid.");

        var existing = await _db.DeviceRegistrations.FirstOrDefaultAsync(d => d.PushToken == token, ct);
        if (existing is null)
        {
            existing = new DeviceRegistration { MemberId = me, Platform = platform, PushToken = token, IsActive = true };
            _db.DeviceRegistrations.Add(existing);
        }
        else
        {
            existing.MemberId = me; existing.Platform = platform; existing.IsActive = true; existing.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync(ct);
        return new DeviceDto { Id = existing.Id, Platform = existing.Platform, RegisteredAt = existing.CreatedAt };
    }

    // DELETE /api/v1/notifications/devices/{id}
    public async Task RemoveDevice(Guid id, CancellationToken ct)
    {
        var me = MemberId();
        var d = await _db.DeviceRegistrations.FirstOrDefaultAsync(x => x.Id == id && x.MemberId == me, ct) ?? throw new NotFoundException("Device not found.");
        _db.DeviceRegistrations.Remove(d);
        await _db.SaveChangesAsync(ct);
    }

    // GET /api/v1/me/notifications
    public Task<PagedResult<NotificationDto>> ListMyNotifications(PagedQuery query, CancellationToken ct)
    {
        var me = MemberId();
        return _db.Notifications.AsNoTracking().Where(n => n.MemberId == me)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new NotificationDto { Id = n.Id, Title = n.Title, Body = n.Body, Channel = n.Channel, IsRead = n.IsRead, CreatedAt = n.CreatedAt })
            .ToPagedAsync(query, ct);
    }

    // PATCH /api/v1/me/notifications/{id}/read
    public async Task MarkRead(Guid id, CancellationToken ct)
    {
        var me = MemberId();
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.MemberId == me, ct) ?? throw new NotFoundException("Notification not found.");
        if (n.IsRead) return;
        n.IsRead = true; n.ReadAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    // POST /api/v1/me/notifications/read-all
    public async Task<int> MarkAllRead(CancellationToken ct)
    {
        var me = MemberId();
        var unread = await _db.Notifications.Where(n => n.MemberId == me && !n.IsRead).ToListAsync(ct);
        foreach (var n in unread) { n.IsRead = true; n.ReadAt = DateTime.UtcNow; }
        await _db.SaveChangesAsync(ct);
        return unread.Count;
    }
}
