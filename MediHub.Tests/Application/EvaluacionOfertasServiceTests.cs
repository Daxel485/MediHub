using System;
using System.Collections.Generic;
using FluentAssertions;
using MediHub.Application.DTOs;
using MediHub.Application.Evaluacion;
using MediHub.Application.Interfaces;
using MediHub.Domain.Entities;
using MediHub.Tests.Comun;
using Moq;
using Xunit;

namespace MediHub.Tests.Application
{
    public class EvaluacionOfertasServiceTests
    {
        private static readonly DateTime Envio = new DateTime(2026, 12, 1, 9, 30, 0);
        private readonly Mock<ITerminosLicitacion> _terminos = new Mock<ITerminosLicitacion>();

        public EvaluacionOfertasServiceTests()
        {
            _terminos.Setup(t => t.ObtenerItems(It.IsAny<Licitacion>())).Returns(new[]
            {
                new ItemParaOfertarDto { IdItemLicitacion = 1, Descripcion = "Guantes", Cantidad = 100m, VidaUtilMinimaMeses = 0 },
                new ItemParaOfertarDto { IdItemLicitacion = 2, Descripcion = "Vacuna", Cantidad = 10m, VidaUtilMinimaMeses = 12 }
            });
        }

        [Fact]
        public void Evaluar_CalculaYAsignaElPuntajeDeCadaItemPorSeparado()
        {
            DetalleOferta a1 = Detalle(1, 10m), a2 = Detalle(2, 600m);
            DetalleOferta b1 = Detalle(1, 20m), b2 = Detalle(2, 500m);
            var licitacion = Licitacion(Oferta(1, 5, a1, a2), Oferta(2, 5, b1, b2));

            var resultado = Evaluador.Crear(_terminos.Object).Evaluar(licitacion, TipoEvaluacion.MenorPrecio);

           
            a1.Puntaje.Should().Be(100m);
            b1.Puntaje.Should().Be(50m);
            a2.Puntaje.Should().Be(83.33m);
            b2.Puntaje.Should().Be(100m);
            resultado.LineasEvaluadas.Should().Be(4);
            resultado.LineasSinPuntaje.Should().Be(0);
            resultado.Formula.Should().Be(TipoEvaluacion.MenorPrecio.Nombre());
        }

        [Fact]
        public void Evaluar_TecnicoEconomica_UsaLaVidaUtilMinimaDeCadaItemYLaFechaDeEntrega()
        {
            
            var cumple = Detalle(2, 500m, new DateTime(2027, 12, 11));
            var noCumple = Detalle(2, 400m, new DateTime(2027, 12, 10));

            var resultado = Evaluador.Crear(_terminos.Object)
                .Evaluar(Licitacion(Oferta(1, 10, cumple), Oferta(2, 10, noCumple)), TipoEvaluacion.TecnicoEconomica);

            cumple.Puntaje.Should().Be(100m);
            noCumple.Puntaje.Should().Be(0m);
            resultado.LineasSinPuntaje.Should().Be(1);
        }

        [Fact]
        public void Evaluar_OfertasSinDetalle_NoCalculaNada()
        {
            var historica = new Oferta { IdOferta = 7, Monto = 870000m, FechaDeEnvio = Envio };

            var resultado = Evaluador.Crear(_terminos.Object).Evaluar(Licitacion(historica), TipoEvaluacion.PrecioPlazo);

            resultado.LineasEvaluadas.Should().Be(0);
            resultado.Describir().Should().Contain("No hay líneas");
        }

        [Fact]
        public void Evaluar_ItemSinTerminos_UsaVidaUtilCero()
        {
            
            var a = Detalle(null, 100m);
            var b = Detalle(null, 200m);

            Evaluador.Crear(_terminos.Object).Evaluar(Licitacion(Oferta(1, 5, a), Oferta(2, 5, b)), TipoEvaluacion.TecnicoEconomica);

            a.Puntaje.Should().Be(100m);
            b.Puntaje.Should().Be(70m);   
        }

        [Fact]
        public void Evaluar_FormulaInexistente_LanzaExcepcion()
        {
            Action accion = () => Evaluador.Crear(_terminos.Object).Evaluar(Licitacion(), (TipoEvaluacion)99);

            accion.Should().Throw<InvalidOperationException>();
        }

        private static Licitacion Licitacion(params Oferta[] ofertas)
        {
            return new Licitacion { IdLicitacion = 1, Titulo = "Insumos", Ofertas = new List<Oferta>(ofertas) };
        }

        private static Oferta Oferta(int id, int plazo, params DetalleOferta[] detalles)
        {
            return new Oferta
            {
                IdOferta = id,
                IdLicitacion = 1,
                PlazoEntregaDias = plazo,
                FechaDeEnvio = Envio,
                Detalles = new List<DetalleOferta>(detalles)
            };
        }

        private static DetalleOferta Detalle(int? idItem, decimal precio, DateTime? vence = null)
        {
            return new DetalleOferta
            {
                IdItemLicitacion = idItem,
                Cantidad = 1m,
                PrecioUnitario = precio,
                FechaVencimientoLote = vence ?? new DateTime(2029, 1, 1)






            };
        }
    }
}