using System;
using FluentAssertions;
using MediHub.Domain.Entities;
using MediHub.Domain.Enums;
using Xunit;

namespace MediHub.Tests.Domain
{
    public class OrdenTests
    {
        private static readonly DateTime Hoy = new DateTime(2026, 12, 2, 10, 0, 0);

        [Fact]
        public void Emitir_TomaProveedorYMontoDeLaOfertaGanadora()
        {
            var orden = Orden.Emitir(Adjudicacion(), "Bodega central", null, Hoy.AddDays(10), Hoy);

            orden.Estado.Should().Be(EstadoOrden.Emitida);
            orden.IdProveedor.Should().Be(9);
            orden.Monto.Should().Be(870000m);
            orden.IdOferta.Should().Be(11);
            orden.CodigoDeRastreo.Should().NotBe(Guid.Empty);
            orden.FechaDeRegistro.Should().Be(Hoy);
        }

        [Fact]
        public void Emitir_DosOrdenes_TienenCodigosDistintos()
        {
            var a = Orden.Emitir(Adjudicacion(), "Bodega", null, Hoy.AddDays(5), Hoy);
            var b = Orden.Emitir(Adjudicacion(), "Bodega", null, Hoy.AddDays(5), Hoy);

            a.CodigoDeRastreo.Should().NotBe(b.CodigoDeRastreo);
        }

        [Fact]
        public void Emitir_FechaDeEntregaHoy_LanzaExcepcion()
        {
            Action accion = () => Orden.Emitir(Adjudicacion(), "Bodega", null, Hoy, Hoy);

            accion.Should().Throw<InvalidOperationException>();
        }

        [Fact]
        public void FlujoCompleto_EmitidaConfirmadaEnTransitoEntregada()
        {
            var orden = Orden.Emitir(Adjudicacion(), "Bodega", null, Hoy.AddDays(5), Hoy);

            orden.Confirmar(Hoy);
            orden.Despachar(Hoy.AddDays(1));
            orden.Entregar(Hoy.AddDays(2));

            orden.Estado.Should().Be(EstadoOrden.Entregada);
            orden.FechaDeModificacion.Should().Be(Hoy.AddDays(2));
        }

        [Fact]
        public void Despachar_SinConfirmar_LanzaExcepcion()
        {
            var orden = new Orden { Estado = EstadoOrden.Emitida };

            Action accion = () => orden.Despachar(Hoy);

            accion.Should().Throw<InvalidOperationException>()
                .WithMessage("No se puede despachar una orden en estado Emitida.");
        }

        [Theory]
        [InlineData(EstadoOrden.Emitida)]
        [InlineData(EstadoOrden.Confirmada)]
        public void Cancelar_AntesDelDespacho_GuardaElMotivo(EstadoOrden estado)
        {
            var orden = new Orden { Estado = estado };

            orden.Cancelar("  Presupuesto congelado ", Hoy);

            orden.Estado.Should().Be(EstadoOrden.Cancelada);
            orden.MotivoDeCancelacion.Should().Be("Presupuesto congelado");
        }

        [Theory]
        [InlineData(EstadoOrden.EnTransito)]
        [InlineData(EstadoOrden.Entregada)]
        [InlineData(EstadoOrden.Cancelada)]
        public void Cancelar_DespuesDelDespacho_LanzaExcepcion(EstadoOrden estado)
        {
            var orden = new Orden { Estado = estado };

            Action accion = () => orden.Cancelar("Motivo", Hoy);

            accion.Should().Throw<InvalidOperationException>();
            orden.Estado.Should().Be(estado);
        }

        [Fact]
        public void Cancelar_SinMotivo_LanzaExcepcion()
        {
            Action accion = () => new Orden().Cancelar(" ", Hoy);

            accion.Should().Throw<ArgumentException>();
        }

        private static Adjudicacion Adjudicacion()
        {
            return new Adjudicacion
            {
                IdLicitacion = 7,
                IdOferta = 11,
                Oferta = new Oferta { IdOferta = 11, IdLicitacion = 7, IdProveedor = 9, Monto = 870000m }
            };
        }
    }
}
