using System;
using System.Collections.Generic;
using FluentAssertions;
using MediHub.Application.Evaluacion;
using Xunit;

namespace MediHub.Tests.Application
{

    public class EstrategiasEvaluacionTests
    {
        private static readonly DateTime Entrega = new DateTime(2027, 1, 1);

     

        [Fact]
        public void MenorPrecio_ElMasBaratoObtiene100YLosDemasProporcional()
        {
            var lineas = Lineas(Linea(100m), Linea(125m), Linea(200m));

            var puntajes = new EstrategiaMenorPrecio().Calcular(lineas, 0);

            puntajes.Should().Equal(100m, 80m, 50m);
        }

        [Fact]
        public void MenorPrecio_RedondeaADosDecimales()
        {
            var puntajes = new EstrategiaMenorPrecio().Calcular(Lineas(Linea(100m), Linea(300m)), 0);

            puntajes.Should().Equal(100m, 33.33m);
        }

        [Fact]
        public void MenorPrecio_UnaSolaOferta_Obtiene100()
        {
            new EstrategiaMenorPrecio().Calcular(Lineas(Linea(4500m)), 0).Should().Equal(100m);
        }

        [Fact]
        public void MenorPrecio_SinLineas_DevuelveListaVacia()
        {
            new EstrategiaMenorPrecio().Calcular(new List<LineaParaEvaluar>(), 0).Should().BeEmpty();
        }

  

        [Fact]
        public void PrecioPlazo_CombinaSetentaPorPrecioYTreintaPorPlazo()
        {
           
            var lineas = Lineas(
                Linea(100m, plazo: 10),   
                Linea(80m, plazo: 20),   
                Linea(160m, plazo: 5));   

            var puntajes = new EstrategiaPrecioPlazo().Calcular(lineas, 0);

            puntajes.Should().Equal(71m, 77.5m, 65m);
        }

        [Fact]
        public void PrecioPlazo_MejorPrecioYMejorPlazo_Obtiene100()
        {
            var puntajes = new EstrategiaPrecioPlazo().Calcular(Lineas(Linea(50m, plazo: 3), Linea(90m, plazo: 9)), 0);

            puntajes[0].Should().Be(100m);
        }

        [Fact]
        public void PrecioPlazo_OfertaSinPlazo_NoSumaPuntosDePlazo()
        {
            var puntajes = new EstrategiaPrecioPlazo().Calcular(Lineas(Linea(100m, plazo: null), Linea(100m, plazo: 10)), 0);

            puntajes.Should().Equal(70m, 100m);
        }

        

        [Fact]
        public void TecnicoEconomica_DescalificaLotesSinVidaUtilMinimaYPuntuaLosDemas()
        {
            
            var lineas = Lineas(
                Linea(100m, vence: new DateTime(2028, 1, 1)),   
                Linea(80m, vence: new DateTime(2027, 5, 1)),    
                Linea(120m, vence: new DateTime(2029, 1, 1)));  

            var puntajes = new EstrategiaTecnicoEconomica().Calcular(lineas, 6);

            puntajes.Should().Equal(79.97m, 0m, 90m);
        }

        [Fact]
        public void TecnicoEconomica_VencimientoJustoEnElMinimo_Cumple()
        {
            var linea = Linea(100m, vence: Entrega.AddMonths(6));

            EstrategiaTecnicoEconomica.CumpleVidaUtil(linea, 6).Should().BeTrue();
            EstrategiaTecnicoEconomica.CumpleVidaUtil(Linea(100m, vence: Entrega.AddMonths(6).AddDays(-1)), 6)
                .Should().BeFalse();
        }

        [Fact]
        public void TecnicoEconomica_LoteQueVenceAntesDeLaEntrega_NoCumpleAunqueNoHayaMinimo()
        {
            EstrategiaTecnicoEconomica.CumpleVidaUtil(Linea(100m, vence: Entrega), 0).Should().BeFalse();
        }

        [Fact]
        public void TecnicoEconomica_NingunLoteCumple_TodosObtienenCero()
        {
            var lineas = Lineas(Linea(100m, vence: Entrega.AddMonths(1)), Linea(90m, vence: Entrega.AddMonths(2)));

            new EstrategiaTecnicoEconomica().Calcular(lineas, 12).Should().Equal(0m, 0m);
        }

        [Fact]
        public void Estrategias_TienenTipoYNombreDistintos()
        {
            var estrategias = new IEstrategiaEvaluacion[]
            {
                new EstrategiaMenorPrecio(), new EstrategiaPrecioPlazo(), new EstrategiaTecnicoEconomica()
            };

            estrategias.Should().OnlyHaveUniqueItems(e => e.Tipo);
            estrategias.Should().OnlyHaveUniqueItems(e => e.Nombre);
            estrategias.Should().OnlyContain(e => !string.IsNullOrWhiteSpace(e.Nombre));
        }

        private static IReadOnlyList<LineaParaEvaluar> Lineas(params LineaParaEvaluar[] lineas) => lineas;

        private static LineaParaEvaluar Linea(decimal precio, int? plazo = 10, DateTime? vence = null)
        {
            return new LineaParaEvaluar
            {
                PrecioUnitario = precio,
                PlazoEntregaDias = plazo,
                FechaEntrega = Entrega,
                FechaVencimientoLote = vence ?? Entrega.AddYears(2)









            };
        }
    }
}