using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Authentication.Services;
using Maskhur.Api.Modules.Members.Dtos;
using Maskhur.Api.Modules.Loyalty.Models;
using Maskhur.Api.Modules.Members.Models;
using Maskhur.Api.Modules.Wallet.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Members.Services;

public class MembersService
{
    private const string TermsVersion = "1.0";

    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;
    private readonly TokenService _tokens;
    private readonly IHttpContextAccessor _http;

    public MembersService(AppDbContext db, CurrentUser currentUser, TokenService tokens, IHttpContextAccessor http)
    {
        _db = db;
        _currentUser = currentUser;
        _tokens = tokens;
        _http = http;
    }

    // POST /api/v1/members/register  (anonymous; needs the RegistrationToken returned by POST /auth/otp/verify)
    public async Task<RegisterMemberResultDto> RegisterMember(RegisterMemberDto request, CancellationToken ct)
    {
        var phone = _tokens.ValidateShortLivedToken(request.RegistrationToken, "registration")
                    ?? throw new UnauthorizedException("Phone verification expired. Please verify your number again.");

        if (!request.AcceptTerms) throw new BadRequestException("You must accept the terms to register.");
        if (string.IsNullOrWhiteSpace(request.FullName)) throw new BadRequestException("Full name is required.");

        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim().ToLowerInvariant();
        if (email is not null && !System.Net.Mail.MailAddress.TryCreate(email, out _))
            throw new BadRequestException("Invalid email address.");

        if (await _db.Members.AnyAsync(m => m.PhoneNumber == phone, ct))
            throw new ConflictException("An account with this phone number already exists. Please log in.");
        if (email is not null && await _db.Members.AnyAsync(m => m.Email == email, ct))
            throw new ConflictException("This email address is already used by another member.");

        var member = new Member
        {
            MembershipNumber = await NextMembershipNumber(ct),
            FullName = request.FullName.Trim(),
            PhoneNumber = phone,
            Email = email,
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender,
            Status = MemberStatus.Active,
            // Every new member starts on the first card level (Blue).
            MembershipTierId = await _db.MembershipTiers.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.Rank).Select(t => (Guid?)t.Id).FirstOrDefaultAsync(ct)
        };
        _db.Members.Add(member);
        _db.PointsWallets.Add(new PointsWallet { MemberId = member.Id });

        var now = DateTime.UtcNow;
        var ip = _http.HttpContext?.Connection.RemoteIpAddress?.ToString();
        _db.ConsentRecords.Add(new ConsentRecord { MemberId = member.Id, ConsentType = "terms", IsGranted = true, Version = TermsVersion, GrantedAt = now, IpAddress = ip });
        _db.ConsentRecords.Add(new ConsentRecord { MemberId = member.Id, ConsentType = "marketing", IsGranted = request.AcceptMarketing, Version = TermsVersion, GrantedAt = now, IpAddress = ip });

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Unique index on PhoneNumber: two simultaneous registrations for the same phone.
            throw new ConflictException("An account with this phone number already exists. Please log in.");
        }

        var tokens = await _tokens.IssueForMemberAsync(member, null, ct);
        return new RegisterMemberResultDto { Member = ToDto(member, await TierMap(ct)), Tokens = tokens };
    }

    // GET /api/v1/members
    public async Task<PagedResult<MemberDto>> ListMembers(PagedQuery query, CancellationToken ct)
    {
        var q = _db.Members.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(m => m.FullName.Contains(s) || m.PhoneNumber.Contains(s) || m.MembershipNumber.Contains(s));
        }
        var page = await q.OrderByDescending(m => m.CreatedAt).ToPagedAsync(query, ct);
        var tiers = await TierMap(ct);
        return new PagedResult<MemberDto> { Page = page.Page, PageSize = page.PageSize, TotalCount = page.TotalCount, Items = page.Items.Select(m => ToDto(m, tiers)).ToList() };
    }

    // GET /api/v1/members/{id}
    public async Task<MemberDto> GetMember(Guid id, CancellationToken ct) =>
        ToDto(await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, ct)
              ?? throw new NotFoundException("Member not found."), await TierMap(ct));

    // GET /api/v1/me
    public async Task<MemberDto> GetMyProfile(CancellationToken ct) =>
        ToDto(await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == _currentUser.UserId, ct)
              ?? throw new NotFoundException("Member not found."), await TierMap(ct));

    // PATCH /api/v1/me
    public async Task<MemberDto> UpdateMyProfile(UpdateProfileDto request, CancellationToken ct)
    {
        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == _currentUser.UserId, ct)
                     ?? throw new NotFoundException("Member not found.");

        if (!string.IsNullOrWhiteSpace(request.FullName)) member.FullName = request.FullName.Trim();
        if (request.Email is not null)
        {
            var email = request.Email.Trim().ToLowerInvariant();
            if (email.Length > 0 && !System.Net.Mail.MailAddress.TryCreate(email, out _))
                throw new BadRequestException("Invalid email address.");
            if (email.Length > 0 && await _db.Members.AnyAsync(m => m.Email == email && m.Id != member.Id, ct))
                throw new ConflictException("This email address is already used by another member.");
            member.Email = email.Length == 0 ? null : email;
        }
        if (request.DateOfBirth.HasValue) member.DateOfBirth = request.DateOfBirth;

        await _db.SaveChangesAsync(ct);
        return ToDto(member, await TierMap(ct));
    }

    // GET /api/v1/me/consents
    public async Task<List<ConsentDto>> GetMyConsents(CancellationToken ct) =>
        await _db.ConsentRecords.AsNoTracking()
            .Where(c => c.MemberId == _currentUser.UserId)
            .OrderByDescending(c => c.GrantedAt)
            .Select(c => new ConsentDto { Id = c.Id, ConsentType = c.ConsentType, IsGranted = c.IsGranted, Version = c.Version, GrantedAt = c.GrantedAt })
            .ToListAsync(ct);

    // POST /api/v1/me/consents
    public async Task<ConsentDto> RecordConsent(RecordConsentDto request, CancellationToken ct)
    {
        var c = new ConsentRecord
        {
            MemberId = _currentUser.UserId,
            ConsentType = request.ConsentType.Trim().ToLowerInvariant(),
            IsGranted = request.IsGranted,
            Version = request.Version,
            GrantedAt = DateTime.UtcNow,
            IpAddress = _http.HttpContext?.Connection.RemoteIpAddress?.ToString()
        };
        _db.ConsentRecords.Add(c);
        await _db.SaveChangesAsync(ct);
        return new ConsentDto { Id = c.Id, ConsentType = c.ConsentType, IsGranted = c.IsGranted, Version = c.Version, GrantedAt = c.GrantedAt };
    }

    // POST /api/v1/me/account-deletion-requests
    public async Task<AccountDeletionResultDto> RequestAccountDeletion(AccountDeletionRequestDto request, CancellationToken ct)
    {
        var memberId = _currentUser.UserId;
        var existing = await _db.AccountDeletionRequests
            .FirstOrDefaultAsync(r => r.MemberId == memberId && r.Status == "Pending", ct);
        if (existing is not null)
            return new AccountDeletionResultDto { Id = existing.Id, Status = existing.Status, RequestedAt = existing.RequestedAt };

        var member = await _db.Members.FirstAsync(m => m.Id == memberId, ct);
        member.Status = MemberStatus.PendingDeletion;
        var r = new AccountDeletionRequest { MemberId = memberId, Reason = request.Reason, Status = "Pending", RequestedAt = DateTime.UtcNow };
        _db.AccountDeletionRequests.Add(r);
        await _db.SaveChangesAsync(ct);
        return new AccountDeletionResultDto { Id = r.Id, Status = r.Status, RequestedAt = r.RequestedAt };
    }

    // PATCH /api/v1/admin/members/{id}/status
    public async Task SetMemberStatus(Guid id, MemberStatusDto request, CancellationToken ct)
    {
        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == id, ct)
                     ?? throw new NotFoundException("Member not found.");
        member.Status = request.Status;
        if (request.Status != MemberStatus.Active)
        {
            // Kill existing sessions so a suspended/blocked member is logged out everywhere.
            var tokens = await _db.RefreshTokens.Where(t => t.SubjectId == id && t.RevokedAt == null).ToListAsync(ct);
            foreach (var t in tokens) t.RevokedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync(ct);
    }

    private async Task<string> NextMembershipNumber(CancellationToken ct)
    {
        for (var i = 0; i < 10; i++)
        {
            var n = MembershipNumberHelper.Generate();
            if (!await _db.Members.AnyAsync(m => m.MembershipNumber == n, ct)) return n;
        }
        throw new ConflictException("Could not allocate a membership number. Please retry.");
    }

    private async Task<Dictionary<Guid, MembershipTier>> TierMap(CancellationToken ct) =>
        await _db.MembershipTiers.AsNoTracking().ToDictionaryAsync(t => t.Id, ct);

    private static MemberDto ToDto(Member m, IReadOnlyDictionary<Guid, MembershipTier> tiers)
    {
        // A member who has never been evaluated counts as the lowest level.
        var tier = m.MembershipTierId.HasValue && tiers.TryGetValue(m.MembershipTierId.Value, out var own)
            ? own
            : tiers.Values.Where(t => t.IsActive).OrderBy(t => t.Rank).FirstOrDefault();
        return new MemberDto
        {
            Id = m.Id, MembershipNumber = m.MembershipNumber, FullName = m.FullName, PhoneNumber = m.PhoneNumber,
            Email = m.Email, DateOfBirth = m.DateOfBirth, Status = m.Status, CreatedAt = m.CreatedAt,
            Barcode = MembershipNumberHelper.ToBarcode(m.MembershipNumber),
            TierCode = tier?.Code, TierName = tier?.NameEn, TierColor = tier?.ColorHex
        };
    }
}
