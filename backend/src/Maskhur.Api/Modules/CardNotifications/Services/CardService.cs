using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Config;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.CardNotifications.Dtos;
using Maskhur.Api.Modules.CardNotifications.Models;
using Maskhur.Api.Modules.Loyalty.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Maskhur.Api.Modules.CardNotifications.Services;

/// <summary>The member's digital card: a barcode with the customer number, a short-lived QR code, and the card level.</summary>
public class CardService
{
    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;
    private readonly LoyaltyEngine _engine;
    private readonly LoyaltyRuntimeSettings _runtime;

    public CardService(AppDbContext db, CurrentUser currentUser, LoyaltyEngine engine, IOptions<LoyaltyRuntimeSettings> runtime)
    {
        _db = db;
        _currentUser = currentUser;
        _engine = engine;
        _runtime = runtime.Value;
    }

    // POST /api/v1/me/card-token
    /// <summary>A one-time code for the QR. Only its hash is stored; it works once and expires after CardTokenSeconds.</summary>
    public async Task<CardTokenDto> IssueCardToken(CancellationToken ct)
    {
        var memberId = _currentUser.UserId;
        var raw = TokenHelper.GenerateSecureToken(18);
        var token = new CardToken { MemberId = memberId, TokenHash = TokenHelper.Sha256(raw), ExpiresAt = DateTime.UtcNow.AddSeconds(_runtime.CardTokenSeconds) };
        _db.CardTokens.Add(token);
        await _db.SaveChangesAsync(ct);
        return new CardTokenDto { Token = raw, ExpiresAt = token.ExpiresAt };
    }

    // GET /api/v1/me/card
    public async Task<CardDto> GetCard(CancellationToken ct)
    {
        var member = await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == _currentUser.UserId, ct) ?? throw new NotFoundException("Member not found.");
        var tier = await _engine.TierOfAsync(member, ct);
        return new CardDto
        {
            MembershipNumber = member.MembershipNumber, FullName = member.FullName,
            BarcodeValue = MembershipNumberHelper.ToBarcode(member.MembershipNumber),
            TierCode = tier.Code, TierName = tier.NameEn, TierNameAr = tier.NameAr, TierColor = tier.ColorHex, EarnMultiplier = tier.EarnMultiplier
        };
    }
}
