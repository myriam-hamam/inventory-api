using FluentValidation;
using Inventory.Application.DTOs;
using Inventory.Domain.Enums;

namespace Inventory.Application.Validators;

public class CreateMovementRequestValidator : AbstractValidator<CreateMovementRequest>
{
    private const int MaxQuantity = 1_000_000;

    public CreateMovementRequestValidator()
    {
        RuleFor(x => x.ProductId).GreaterThan(0);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(250);

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than zero.")
            .When(x => x.Type is MovementType.In or MovementType.Out);

        RuleFor(x => x.Quantity)
            .GreaterThanOrEqualTo(0).WithMessage("The target balance of an adjustment cannot be negative.")
            .When(x => x.Type == MovementType.Adjust);

        RuleFor(x => x.Quantity).LessThanOrEqualTo(MaxQuantity);
    }
}
