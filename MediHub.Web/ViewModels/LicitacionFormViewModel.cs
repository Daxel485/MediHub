using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web;

namespace MediHub.Web.ViewModels
{
    public class LicitacionFormViewModel
    {
        [Display(Name = "Título")]
        public string Titulo { get; set; }

        [Display(Name = "Descripción")]
        public string Descripcion { get; set; }

        [Display(Name = "Fecha de cierre")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime FechaDeCierre { get; set; }

        [Display(Name = "Términos de referencia (PDF)")]
        public HttpPostedFileBase ArchivoTerminos { get; set; }

        public List<ItemLicitacionViewModel> Items { get; set; } = new List<ItemLicitacionViewModel>();
    }
}
