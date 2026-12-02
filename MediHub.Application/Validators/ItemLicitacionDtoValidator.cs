using FluentValidation;
using MediHub.Application.DTOs;

namespace MediHub.Application.Validators
{
    public class ItemLicitacionDtoValidator : AbstractValidator<ItemLicitacionDto>
    {
        public ItemLicitacionDtoValidator()
        {
            RuleFor(i => i.Descripcion)
                .NotEmpty().WithMessage("La descripción del ítem es obligatoria.")
                .MaximumLength(500).WithMessage("La descripción del ítem admite máximo 500 caracteres.");

            RuleFor(i => i.Cantidad)
                .GreaterThan(0).WithMessage("La cantidad debe ser mayor a cero.");

            RuleFor(i => i.Unidad)
                .NotEmpty().WithMessage("La unidad es obligatoria.")
                .MaximumLength(50).WithMessage("La unidad admite máximo 50 caracteres.");

            RuleFor(i => i.VidaUtilMinimaMeses)
                .GreaterThanOrEqualTo(0).WithMessage("La vida útil mínima no puede ser negativa.");
        }
    }
}
