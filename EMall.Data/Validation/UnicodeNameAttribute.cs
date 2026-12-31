using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace EMall.Data.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class UnicodeNameAttribute(string pattern) : ValidationAttribute
{
    private readonly Regex _regex = new(pattern, RegexOptions.CultureInvariant);

    public override bool IsValid(object? value)
    {
        return value is null || value is string text && _regex.IsMatch(text);
    }
}
