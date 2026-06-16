using FluentValidation;

namespace ShipmentTracker.Application.Commands.IngestEvent;

public class IngestShipmentEventValidator : AbstractValidator<IngestShipmentEventCommand>
{
    private static readonly string[] ValidStatuses =
    {
        "LABEL_CREATED", "HANDED_TO_CARRIER", "IN_TRANSIT",
        "OUT_FOR_DELIVERY", "DELIVERED", "DELIVERY_EXCEPTION", "RETURNED"
    };

    public IngestShipmentEventValidator()
    {
        RuleFor(x => x.Partner)
            .NotEmpty().WithMessage("Partner is required.");

        RuleFor(x => x.ShipmentId)
            .NotEmpty().WithMessage("ShipmentId is required.");

        RuleFor(x => x.Status)
            .NotEmpty().WithMessage("Status is required.")
            .Must(s => ValidStatuses.Contains(s?.ToUpperInvariant()))
            .WithMessage($"Status must be one of: {string.Join(", ", ValidStatuses)}");

        RuleFor(x => x.OccurredAt)
            .NotEqual(default(DateTimeOffset)).WithMessage("OccurredAt is required.");
    }
}