using System;
using FluentValidation;
using MediHub.Application.DTOs;
using MediHub.Application.Interfaces;

namespace MediHub.Application.Validators
{
    public class CrearOrdenRequestValidator : AbstractValidator<CrearOrdenRequest>
    {
        public CrearOrdenRequestValidator(IClock clock)
        {
            RuleFor(r => r.IdLicitacion)
                .GreaterThan(0).WithMessage("Seleccione una licitación adjudicada.");

            RuleFor(r => r.DireccionDeEntrega)
                .NotEmpty().WithMessage("La dirección de entrega es obligatoria.")
                .MaximumLength(300).WithMessage("La dirección de entrega admite máximo 300 caracteres.");

            RuleFor(r => r.Observaciones)
                .MaximumLength(500).WithMessage("Las observaciones admiten máximo 500 caracteres.");

            RuleFor(r => r.FechaDeEntregaEstimada)
                .Must(fecha => fecha.Date > clock.Ahora.Date)
                .WithMessage("La fecha de entrega estimada debe ser posterior a hoy.");
        }
    }

    public class CambiarEstadoOrdenRequestValidator : AbstractValidator<CambiarEstadoOrdenRequest>
    {
        public CambiarEstadoOrdenRequestValidator()
        {
            RuleFor(r => r.IdOrden).GreaterThan(0);

            RuleFor(r => r.Accion)
                .Must(a => Enum.IsDefined(typeof(AccionOrden), a)).WithMessage("La acción solicitada no existe.");

            RuleFor(r => r.Motivo)
                .NotEmpty().WithMessage("Indique el motivo de la cancelación.")
                .MaximumLength(300).WithMessage("El motivo admite máximo 300 caracteres.")
                .When(r => r.Accion == AccionOrden.Cancelar);
        }
    }
}
