using System.ComponentModel.DataAnnotations;

namespace MediHub.Web.ViewModels
{
    public class ItemLicitacionViewModel
    {
        public int IdItemLicitacion { get; set; }
        public int IdLicitacion { get; set; }

        [Required(ErrorMessage = "La descripción del ítem es obligatoria.")]
        [StringLength(500, ErrorMessage = "La descripción admite máximo 500 caracteres.")]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; }

        [Required(ErrorMessage = "La cantidad es obligatoria.")]
        [Range(typeof(decimal), "0.0001", "99999999999999", ErrorMessage = "La cantidad debe ser mayor a cero.")]
        [Display(Name = "Cantidad")]
        public decimal Cantidad { get; set; }

        [Required(ErrorMessage = "La unidad es obligatoria.")]
        [StringLength(50, ErrorMessage = "La unidad admite máximo 50 caracteres.")]
        [Display(Name = "Unidad")]
        public string Unidad { get; set; }

        [Range(0, 600, ErrorMessage = "La vida útil mínima no puede ser negativa.")]
        [Display(Name = "Vida útil mínima (meses)")]
        public int VidaUtilMinimaMeses { get; set; }

        [Display(Name = "Requiere cadena de frío")]
        public bool RequiereCadenaDeFrio { get; set; }
    }
}
