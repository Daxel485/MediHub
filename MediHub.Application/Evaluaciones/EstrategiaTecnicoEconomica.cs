using System.Collections.Generic;
using System.Linq;

namespace MediHub.Application.Evaluacion
{
  
    public sealed class EstrategiaTecnicoEconomica : EstrategiaEvaluacionBase
    {
        public const decimal PesoPrecio = 60m;
        public const decimal PesoVidaUtil = 40m;

        public override TipoEvaluacion Tipo => TipoEvaluacion.TecnicoEconomica;

        protected override IEnumerable<decimal> CalcularPuntajes(IReadOnlyList<LineaParaEvaluar> lineas,
            int vidaUtilMinimaMeses)
        {
            var aptas = lineas.Where(l => CumpleVidaUtil(l, vidaUtilMinimaMeses)).ToList();
            if (aptas.Count == 0) return lineas.Select(l => 0m);

            var precioMinimo = PrecioMinimo(aptas);
            var vidaUtilMaxima = aptas.Max(l => (decimal)DiasDeVidaUtil(l));

            return lineas.Select(l => !aptas.Contains(l)
                ? 0m
                : PesoPrecio * ProporcionMenorEsMejor(l.PrecioUnitario, precioMinimo) +
                  PesoVidaUtil * ProporcionMayorEsMejor(DiasDeVidaUtil(l), vidaUtilMaxima));
        }

      
        
        public static bool CumpleVidaUtil(LineaParaEvaluar linea, int vidaUtilMinimaMeses)
        {
            var entrega = linea.FechaEntrega.Date;
            var vencimiento = linea.FechaVencimientoLote.Date;
            return vencimiento > entrega && vencimiento >= entrega.AddMonths(vidaUtilMinimaMeses);
        }

        private static int DiasDeVidaUtil(LineaParaEvaluar linea)
        {
            return (linea.FechaVencimientoLote.Date - linea.FechaEntrega.Date).Days;







        }
    }
}