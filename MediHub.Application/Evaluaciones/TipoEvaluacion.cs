using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MediHub.Application.Evaluacion
{

    public enum TipoEvaluacion
    {
        MenorPrecio = 1,
        PrecioPlazo = 2,
        TecnicoEconomica = 3
    }

    public static class TipoEvaluacionExtensions
    {
        public static string Nombre(this TipoEvaluacion tipo)
        {
            switch (tipo)
            {
                case TipoEvaluacion.MenorPrecio: return "Menor precio";
                case TipoEvaluacion.PrecioPlazo: return "Precio y plazo de entrega";
                case TipoEvaluacion.TecnicoEconomica: return "Técnico-económica (precio y vida útil del lote)";
                default: return tipo.ToString();
            }
        }
    }
}