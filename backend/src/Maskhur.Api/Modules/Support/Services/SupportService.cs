using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Audit.Services;
using Maskhur.Api.Modules.CardNotifications.Models;
using Maskhur.Api.Modules.Support.Dtos;
using Maskhur.Api.Modules.Support.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Support.Services;

/// <summary>
/// Support tickets. A member sees only their own tickets. Staff with support.manage see all; other staff see the tickets they opened.
/// </summary>
public class SupportService
{
    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;
    private readonly AuditService _audit;

    public SupportService(AppDbContext db, CurrentUser currentUser, AuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    private bool IsAgent => _currentUser.IsStaff && _currentUser.HasPermission(Permissions.SupportManage);

    private static TicketDto ToDto(SupportTicket t) => new() { Id = t.Id, Subject = t.Subject, Category = t.Category, Status = t.Status, CreatedAt = t.CreatedAt, UpdatedAt = t.UpdatedAt };

    private async Task<SupportTicket> LoadAllowed(Guid id, CancellationToken ct)
    {
        var t = await _db.SupportTickets.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Ticket not found.");
        var me = _currentUser.UserId;
        var mine = _currentUser.IsMember ? t.MemberId == me : t.StaffUserId == me;
        if (!mine && !IsAgent) throw new NotFoundException("Ticket not found."); // do not reveal that it exists
        return t;
    }


    private static string RefOf(Guid id) => "MSK-T-" + id.ToString("N")[..8].ToUpperInvariant();

    // POST /api/v1/contact  (anonymous, rate limited)
    public async Task<ContactReceiptDto> CreateContactTicket(ContactRequestDto request, CancellationToken ct)
    {
        var name = request.Name.Trim(); var contact = request.Contact.Trim(); var msg = request.Message.Trim();
        if (name.Length < 2 || contact.Length < 5 || msg.Length < 5) throw new BadRequestException("Name, a way to reach you and a message are required.");
        var open = await _db.SupportTickets.CountAsync(t => t.ContactInfo == contact && (t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress), ct);
        if (open >= 5) throw new ConflictException("You already have several open requests. Please wait for our reply.");
        var t = new SupportTicket
        {
            Subject = msg.Length > 80 ? msg[..80] + "…" : msg, Category = request.Topic.Trim(), Status = TicketStatus.Open,
            ContactName = name, ContactInfo = contact
        };
        _db.SupportTickets.Add(t);
        _db.SupportTicketMessages.Add(new SupportTicketMessage { SupportTicketId = t.Id, SenderType = "visitor", SenderId = Guid.Empty, Body = msg });
        await _db.SaveChangesAsync(ct);
        return new ContactReceiptDto { Reference = RefOf(t.Id) };
    }

    // POST /api/v1/contact/track  (anonymous): reference + the contact used when sending
    public async Task<ContactStatusDto> TrackContactTicket(ContactTrackDto request, CancellationToken ct)
    {
        var r = request.Reference.Trim().ToUpperInvariant(); var c = request.Contact.Trim();
        const string prefix = "MSK-T-";
        if (!r.StartsWith(prefix) || r.Length != prefix.Length + 8) throw new NotFoundException("No request found with these details.");
        var hex = r[prefix.Length..];
        var candidates = await _db.SupportTickets.AsNoTracking().Where(t => t.ContactInfo == c).ToListAsync(ct);
        var t = candidates.FirstOrDefault(x => x.Id.ToString("N").StartsWith(hex, StringComparison.OrdinalIgnoreCase))
            ?? throw new NotFoundException("No request found with these details.");
        return new ContactStatusDto { Reference = RefOf(t.Id), Status = t.Status, CreatedAt = t.CreatedAt, UpdatedAt = t.UpdatedAt };
    }

    // POST /api/v1/support/tickets
    public async Task<TicketDto> CreateTicket(CreateTicketDto request, CancellationToken ct)
    {
        var me = _currentUser.UserId;
        var subject = request.Subject.Trim(); var body = request.Body.Trim();
        if (subject.Length == 0 || body.Length == 0) throw new BadRequestException("Subject and message are required.");
        // Stop a flood: at most 5 open tickets per person.
        var open = await _db.SupportTickets.CountAsync(t => (_currentUser.IsMember ? t.MemberId == me : t.StaffUserId == me) && (t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress), ct);
        if (open >= 5) throw new ConflictException("You already have 5 open tickets. Please wait for a reply or close one.");
        var t = new SupportTicket
        {
            MemberId = _currentUser.IsMember ? me : null, StaffUserId = _currentUser.IsMember ? null : me,
            Subject = subject, Category = request.Category.Trim(), Status = TicketStatus.Open
        };
        _db.SupportTickets.Add(t);
        _db.SupportTicketMessages.Add(new SupportTicketMessage { SupportTicketId = t.Id, SenderType = _currentUser.IsMember ? "member" : "staff", SenderId = me, Body = body });
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("support.ticket.create", nameof(SupportTicket), t.Id, null, new { t.Subject, t.Category }, ct);
        return ToDto(t);
    }

    // GET /api/v1/support/tickets
    public Task<PagedResult<TicketDto>> ListTickets(PagedQuery query, CancellationToken ct)
    {
        var me = _currentUser.UserId;
        var q = _db.SupportTickets.AsNoTracking().AsQueryable();
        if (_currentUser.IsMember) q = q.Where(t => t.MemberId == me);
        else if (!IsAgent) q = q.Where(t => t.StaffUserId == me);
        if (!string.IsNullOrWhiteSpace(query.Search)) { var s = query.Search.Trim(); q = q.Where(t => t.Subject.Contains(s)); }
        return q.OrderBy(t => t.Status == TicketStatus.Closed || t.Status == TicketStatus.Resolved).ThenByDescending(t => t.UpdatedAt ?? t.CreatedAt)
            .Select(t => new TicketDto { Id = t.Id, Subject = t.Subject, Category = t.Category, Status = t.Status, CreatedAt = t.CreatedAt, UpdatedAt = t.UpdatedAt })
            .ToPagedAsync(query, ct);
    }

    // GET /api/v1/support/tickets/{id}
    public async Task<TicketDetailDto> GetTicket(Guid id, CancellationToken ct)
    {
        var t = await LoadAllowed(id, ct);
        var msgs = await _db.SupportTicketMessages.AsNoTracking().Where(m => m.SupportTicketId == id).OrderBy(m => m.CreatedAt)
            .Select(m => new TicketMessageDto { Id = m.Id, SenderType = m.SenderType, SenderId = m.SenderId, Body = m.Body, CreatedAt = m.CreatedAt }).ToListAsync(ct);
        return new TicketDetailDto { Id = t.Id, Subject = t.Subject, Category = t.Category, Status = t.Status, Messages = msgs, CreatedAt = t.CreatedAt };
    }

    // POST /api/v1/support/tickets/{id}/messages
    public async Task<TicketMessageDto> AddMessage(Guid id, AddTicketMessageDto request, CancellationToken ct)
    {
        var t = await LoadAllowed(id, ct);
        if (t.Status == TicketStatus.Closed) throw new ConflictException("This ticket is closed. Please open a new one.");
        var body = request.Body.Trim();
        if (body.Length == 0) throw new BadRequestException("The message is empty.");
        var me = _currentUser.UserId;
        var fromAgent = !_currentUser.IsMember && (IsAgent && t.StaffUserId != me);
        var m = new SupportTicketMessage { SupportTicketId = id, SenderType = _currentUser.IsMember ? "member" : "staff", SenderId = me, Body = body };
        _db.SupportTicketMessages.Add(m);
        if (fromAgent)
        {
            if (t.Status == TicketStatus.Open) t.Status = TicketStatus.InProgress;
            t.AssignedTo ??= me;
            if (t.MemberId.HasValue)
                _db.Notifications.Add(new Notification { MemberId = t.MemberId.Value, Channel = NotificationChannel.InApp, Title = "Support replied", Body = $"There is a new reply on \"{t.Subject}\"." });
        }
        else if (t.Status == TicketStatus.Resolved) t.Status = TicketStatus.Open; // the person answered, so it is not resolved
        t.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return new TicketMessageDto { Id = m.Id, SenderType = m.SenderType, SenderId = m.SenderId, Body = m.Body, CreatedAt = m.CreatedAt };
    }

    // PATCH /api/v1/admin/support/tickets/{id}/status
    public async Task SetTicketStatus(Guid id, UpdateTicketStatusDto request, CancellationToken ct)
    {
        var t = await _db.SupportTickets.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Ticket not found.");
        if (!Enum.IsDefined(request.Status)) throw new BadRequestException("Unknown status.");
        var before = t.Status;
        t.Status = request.Status; t.UpdatedAt = DateTime.UtcNow;
        if (request.Status == TicketStatus.InProgress) t.AssignedTo ??= _currentUser.UserIdOrNull;
        if (t.MemberId.HasValue && before != request.Status && request.Status is TicketStatus.Resolved or TicketStatus.Closed)
            _db.Notifications.Add(new Notification { MemberId = t.MemberId.Value, Channel = NotificationChannel.InApp, Title = "Ticket " + request.Status.ToString().ToLowerInvariant(), Body = $"Your ticket \"{t.Subject}\" is now {request.Status.ToString().ToLowerInvariant()}." });
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("support.ticket.status", nameof(SupportTicket), t.Id, new { Status = before }, new { t.Status }, ct);
    }
}
