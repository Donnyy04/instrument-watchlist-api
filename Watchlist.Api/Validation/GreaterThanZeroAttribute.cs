using System.ComponentModel.DataAnnotations;

namespace Watchlist.Api.Validation;

// Validates that a decimal value is greater than zero.
// A null value is treated as valid here.
public sealed class GreaterThanZeroAttribute : ValidationAttribute
{
    public GreaterThanZeroAttribute()
        : base("{0} must be greater than zero.")
    {
    }

    public override bool IsValid(object? value) =>
        value is null || (value is decimal number && number > 0);
}