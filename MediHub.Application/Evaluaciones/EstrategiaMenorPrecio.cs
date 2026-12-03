

using System.Collections.Generic;
using System.Linq;

namespace MediHub.Application.Evaluacion
{

    public sealed class EstrategiaMenorPrecio : EstrategiaEvaluacionBase
    {
        public override TipoEvaluacion Tipo => TipoEvaluacion.MenorPrecio;

        protected override IEnumerable<decimal> CalcularPuntajes(IReadOnlyList<LineaParaEvaluar> lineas,
            int vidaUtilMinimaMeses)
        {
            var precioMinimo = PrecioMinimo(lineas);
            return lineas.Select(l => PuntajeMaximo * ProporcionMenorEsMejor(l.PrecioUnitario, precioMinimo));
        }
    }
}