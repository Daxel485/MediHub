using System;
using System.Collections.Generic;
using System.Linq;
using MediHub.Application.Evaluacion;
using MediHub.Application.Interfaces;
using MediHub.Domain.Entities;

namespace MediHub.Application.Services
{

    public class EvaluacionOfertasService : IEvaluacionOfertasService
    {
        private readonly IReadOnlyList<IEstrategiaEvaluacion> _estrategias;
        private readonly ITerminosLicitacion _terminos;

        public EvaluacionOfertasService(IEnumerable<IEstrategiaEvaluacion> estrategias, ITerminosLicitacion terminos)
        {
            _estrategias = estrategias.ToList();
            _terminos = terminos;
        }

        public ResultadoEvaluacion Evaluar(Licitacion licitacion, TipoEvaluacion tipo)
        {
            if (licitacion == null) throw new ArgumentNullException(nameof(licitacion));

            var estrategia = _estrategias.FirstOrDefault(e => e.Tipo == tipo);
            if (estrategia == null)
                throw new InvalidOperationException("Seleccione una fórmula de evaluación válida.");

            
            var items = _terminos.ObtenerItems(licitacion) ?? new List<DTOs.ItemParaOfertarDto>();

            var lineas = licitacion.Ofertas
                .Where(o => o.Detalles != null)
                .SelectMany(o => o.Detalles.Select(d => new { Oferta = o, Detalle = d }))
                .ToList();

            var sinPuntaje = 0;
            foreach (var grupo in lineas.GroupBy(x => x.Detalle.IdItemLicitacion))
            {
                var delItem = grupo.ToList();
                var entradas = delItem.Select(x => new LineaParaEvaluar
                {
                    IdOferta = x.Oferta.IdOferta,
                    PrecioUnitario = x.Detalle.PrecioUnitario,
                    PlazoEntregaDias = x.Oferta.PlazoEntregaDias,
                    FechaEntrega = x.Oferta.FechaDeEnvio.Date.AddDays(x.Oferta.PlazoEntregaDias ?? 0),
                    FechaVencimientoLote = x.Detalle.FechaVencimientoLote
                }).ToList();

                var item = items.FirstOrDefault(i => i.IdItemLicitacion == grupo.Key);
                var vidaUtilMinima = item == null ? 0 : item.VidaUtilMinimaMeses;

                var puntajes = estrategia.Calcular(entradas, vidaUtilMinima);
                for (var i = 0; i < delItem.Count; i++)
                {
                    delItem[i].Detalle.Puntaje = puntajes[i];
                    if (puntajes[i] == 0m) sinPuntaje++;
                }
            }

            return new ResultadoEvaluacion(estrategia.Nombre, lineas.Count, sinPuntaje);








        }
    }
}