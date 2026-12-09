using Maskhur.Api.Modules.Loyalty.Models;

namespace Maskhur.Api.Modules.Loyalty.Services;

/// <summary>
/// Finds a product's category from its code and name, using the rules the Super Admin keeps on each category.
/// 1. Code prefix: the longest prefix that the product code starts with.
/// 2. Name keyword: categories are checked in Sort order; the first category with any keyword found in the name wins.
///    (Put Services and Accessories before Devices, so "IPHONE 15 CASE" is an accessory, not a device.)
/// </summary>
public static class CategoryMatcher
{
    private static readonly char[] Separators = { ',', ';', '\n', '\r', '|' };

    public static IEnumerable<string> Split(string? list) =>
        (list ?? string.Empty).Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase);

    public static LoyaltyCategory? Match(string? code, string? name, IEnumerable<LoyaltyCategory> categories)
    {
        var list = categories.Where(c => c.IsActive).OrderBy(c => c.SortOrder).ToList();
        var trimmedCode = code?.Trim();
        if (!string.IsNullOrEmpty(trimmedCode))
        {
            LoyaltyCategory? best = null; var bestLen = 0;
            foreach (var c in list)
                foreach (var prefix in Split(c.CodePrefixes))
                    if (prefix.Length > bestLen && trimmedCode.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) { best = c; bestLen = prefix.Length; }
            if (best is not null) return best;
        }

        var text = name?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        foreach (var c in list)
            foreach (var word in Split(c.NameKeywords))
                if (text.Contains(word, StringComparison.OrdinalIgnoreCase)) return c;
        return null;
    }
}
