using FluentValidation;
using Inventory.Application.DTOs;

namespace Inventory.Application.Validators;

public class ProductRequestValidator : AbstractValidator<ProductRequest>
{
    public ProductRequestValidator()
    {
        RuleFor(x => x.Sku)
            .NotEmpty().MaximumLength(50)
            .Matches(@"^[A-Za-z0-9\-_.]+$").WithMessage("SKU may only contain letters, digits, '-', '_' and '.'.");

        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Price).GreaterThan(0).PrecisionScale(18, 2, true);
        RuleFor(x => x.ReorderLevel).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CategoryId).GreaterThan(0);
        RuleFor(x => x.SupplierId).GreaterThan(0);
    }
}

public abstract class PagingQueryValidator<T> : AbstractValidator<T> where T : PagingQuery
{
    protected PagingQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public class PagingQueryValidator : PagingQueryValidator<PagingQuery>;

public class ProductQueryValidator : PagingQueryValidator<ProductQuery>
{
    public static readonly string[] SortFields = ["name", "sku", "price", "stock", "created"];

    public ProductQueryValidator()
    {
        RuleFor(x => x.SortBy)
            .Must(s => SortFields.Contains(s!.ToLowerInvariant()))
            .WithMessage($"SortBy must be one of: {string.Join(", ", SortFields)}.")
            .When(x => !string.IsNullOrWhiteSpace(x.SortBy));
    }
}
