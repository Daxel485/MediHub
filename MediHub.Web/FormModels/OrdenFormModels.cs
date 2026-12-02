using System;
using System.ComponentModel.DataAnnotations;
using MediHub.Application.DTOs;

namespace MediHub.Web.FormModels
{
    // Datos que envía el formulario de nueva orden. Nunca se enlaza la entidad Orden directamente.
    public class CrearOrdenFormModel
    {
        [Display(Name = "Licitación adjudicada")]
        [Required(ErrorMessage = "Seleccione una licitación adjudicada.")]
        public int? IdLicitacion { get; set; }

        [Display(Name = "Dirección de entrega")]
        [Required(ErrorMessage = "La dirección de entrega es obligatoria.")]
        [StringLength(300, ErrorMessage = "La dirección de entrega admite máximo 300 caracteres.")]
        public string DireccionDeEntrega { get; set; }

        [Display(Name = "Observaciones")]
        [StringLength(500, ErrorMessage = "Las observaciones admiten máximo 500 caracteres.")]
        public string Observaciones { get; set; }

        [Display(Name = "Fecha de entrega estimada")]
        [Required(ErrorMessage = "Indique la fecha de entrega estimada.")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? FechaDeEntregaEstimada { get; set; }
    }

    public class CambioEstadoOrdenFormModel
    {
        [Required(ErrorMessage = "Indique la acción.")]
        public AccionOrden? Accion { get; set; }

        [Display(Name = "Motivo de cancelación")]
        [StringLength(300, ErrorMessage = "El motivo admite máximo 300 caracteres.")]
        public string Motivo { get; set; }
    }

    public class RastreoFormModel
    {
        [Display(Name = "Código de rastreo")]
        public string Codigo { get; set; }
    }
}
