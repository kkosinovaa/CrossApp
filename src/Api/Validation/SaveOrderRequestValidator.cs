using System.Globalization;
using Api.Contracts;
using FluentValidation;

namespace Api.Validation;

public sealed class SaveOrderRequestValidator : AbstractValidator<SaveOrderRequest>
{
    public SaveOrderRequestValidator()
    {
        RuleFor(x => x.Customer)
            .Must(value => !string.IsNullOrWhiteSpace(value) && value.Length <= 100)
            .WithMessage("ID клієнта обов'язковий, до 100 символів.")
            .OverridePropertyName("customer");

        RuleFor(x => x.CreatedAt)
            .Must(value => DateOnly.TryParseExact(value, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            .WithMessage("Вкажіть дату у форматі yyyy-MM-dd.")
            .OverridePropertyName("createdAt");

        RuleFor(x => x.Lines)
            .Must(lines => lines is { Count: >= 1 and <= 1000 })
            .WithMessage("Замовлення має містити від 1 до 1000 позицій.")
            .OverridePropertyName("lines");

        When(x => x.Lines is { Count: >= 1 and <= 1000 }, () =>
        {
            RuleForEach(x => x.Lines!)
                .NotNull().WithMessage("Позиція не може бути порожньою.")
                .SetValidator(new SaveOrderLineRequestValidator())
                .OverridePropertyName("lines");
        });
    }
}

public sealed class SaveOrderLineRequestValidator : AbstractValidator<SaveOrderLineRequest>
{
    public SaveOrderLineRequestValidator()
    {
        RuleFor(x => x.ProductId)
            .Must(value => !string.IsNullOrWhiteSpace(value) && value.Length <= 100)
            .WithMessage("ID товару обов'язковий, до 100 символів.")
            .OverridePropertyName("productId");
        RuleFor(x => x.ProductName)
            .Must(value => !string.IsNullOrWhiteSpace(value) && value.Length <= 200)
            .WithMessage("Назва товару обов'язкова, до 200 символів.")
            .OverridePropertyName("productName");
        RuleFor(x => x.Quantity)
            .Must(value => value is >= 1 and <= 1000000)
            .WithMessage("Кількість має бути від 1 до 1000000.")
            .OverridePropertyName("quantity");
        RuleFor(x => x.Price)
            .Must(value => value is > 0 and <= 1000000000m)
            .WithMessage("Ціна має бути більшою за 0 і не перевищувати 1000000000.")
            .OverridePropertyName("price");
    }
}
