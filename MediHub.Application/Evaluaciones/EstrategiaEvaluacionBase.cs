
using System;
using System.Collections.Generic;
using System.Linq;

namespace MediHub.Application.Evaluacion
{

    public abstract class EstrategiaEvaluacionBase : IEstrategiaEvaluacion
    {
        protected const decimal PuntajeMaximo = 100m;

        public abstract TipoEvaluacion Tipo { get; }
        public string Nombre => Tipo.Nombre();

        public IReadOnlyList<decimal> Calcular(IReadOnlyList<LineaParaEvaluar> lineas, int vidaUtilMinimaMeses)
        {
            if (lineas == null || lineas.Count == 0) return new decimal[0];
            return CalcularPuntajes(lineas, vidaUtilMinimaMeses)
                .Select(Redondear)
                .ToList();
        }

        protected abstract IEnumerable<decimal> CalcularPuntajes(IReadOnlyList<LineaParaEvaluar> lineas,
            int vidaUtilMinimaMeses);

        
        protected static decimal ProporcionMenorEsMejor(decimal valor, decimal mejor)
        {
            if (valor <= 0 || mejor <= 0) return 0m;
            return mejor / valor;
        }

        
        protected static decimal ProporcionMayorEsMejor(decimal valor, decimal mejor)
        {
            if (valor <= 0 || mejor <= 0) return 0m;
            return valor / mejor;
        }

        protected static decimal PrecioMinimo(IEnumerable<LineaParaEvaluar> lineas)
        {
            var precios = lineas.Where(l => l.PrecioUnitario > 0).Select(l => l.PrecioUnitario).ToList();
            return precios.Count == 0 ? 0m : precios.Min();
        }

        private static decimal Redondear(decimal puntaje)
        {
            return Math.Round(puntaje, 2, MidpointRounding.AwayFromZero);
        }
    }
}