using System.Collections.Generic;
using System.IO;
using MediHub.Application.DTOs;
using MediHub.Application.Evaluacion;
using MediHub.Application.Interfaces;
using MediHub.Application.Services;
using MediHub.Domain.Entities;

namespace MediHub.Tests.Comun
{
    
    internal static class Evaluador
    {
        public static EvaluacionOfertasService Crear(ITerminosLicitacion terminos = null)
        {
            return new EvaluacionOfertasService(new IEstrategiaEvaluacion[]
            {
                new EstrategiaMenorPrecio(),
                new EstrategiaPrecioPlazo(),
                new EstrategiaTecnicoEconomica()
            }, terminos ?? new TerminosSinItems());
        }

        private sealed class TerminosSinItems : ITerminosLicitacion
        {
            public IReadOnlyList<ItemParaOfertarDto> ObtenerItems(Licitacion licitacion) => new ItemParaOfertarDto[0];
            public bool TienePdf(int idLicitacion) => false;
            public Stream AbrirPdf(int idLicitacion) => null;






        }
    }
}