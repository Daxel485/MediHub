using System.Collections.Generic;
using System.Linq;

namespace MediHub.Application.Evaluacion
{
    
    public sealed class EstrategiaPrecioPlazo : EstrategiaEvaluacionBase
    {
        public const decimal PesoPrecio = 70m;
        public const decimal PesoPlazo = 30m;

        public override TipoEvaluacion Tipo => TipoEvaluacion.PrecioPlazo;

        protected override IEnumerable<decimal> CalcularPuntajes(IReadOnlyList<LineaParaEvaluar> lineas,
            int vidaUtilMinimaMeses)
        {
            var precioMinimo = PrecioMinimo(lineas);
            var plazos = lineas.Where(l => l.PlazoEntregaDias > 0).Select(l => l.PlazoEntregaDias.Value).ToList();
            var plazoMinimo = plazos.Count == 0 ? 0 : plazos.Min();

           
            return lineas.Select(l =>
                PesoPrecio * ProporcionMenorEsMejor(l.PrecioUnitario, precioMinimo) +
                PesoPlazo * ProporcionMenorEsMejor(l.PlazoEntregaDias ?? 0, plazoMinimo));
        }
    }
}