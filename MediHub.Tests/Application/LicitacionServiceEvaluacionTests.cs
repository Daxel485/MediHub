using System;
using System.Collections.Generic;
using FluentAssertions;
using MediHub.Application.Evaluacion;
using MediHub.Application.Interfaces;
using MediHub.Application.Services;
using MediHub.Application.Validators;
using MediHub.Domain.Entities;
using MediHub.Domain.Enums;
using MediHub.Domain.Interfaces;
using MediHub.Tests.Comun;
using Moq;
using Xunit;

namespace MediHub.Tests.Application
{
    
    public class LicitacionServiceEvaluacionTests
    {
        private static readonly DateTime Hoy = new DateTime(2026, 12, 10, 10, 0, 0);

        private readonly Mock<ILicitacionRepository> _repositorio = new Mock<ILicitacionRepository>();
        private readonly Mock<IBitacoraService> _bitacora = new Mock<IBitacoraService>();
        private readonly LicitacionService _servicio;

        public LicitacionServiceEvaluacionTests()
        {
            var proveedores = new Mock<IProveedorRepository>();
            proveedores.Setup(p => p.ObtenerTodos()).Returns(new Proveedor[0]);
            var correo = new Mock<IServicioCorreo>();

            _servicio = new LicitacionService(_repositorio.Object, proveedores.Object,
                new LicitacionDtoValidator(new RelojFijo(Hoy)), Mapeador.Crear(), new RelojFijo(Hoy), _bitacora.Object,
                Notificador.Crear(correo.Object, _bitacora.Object), Evaluador.Crear());
        }

        [Fact]
        public void IniciarEvaluacion_CalculaPuntajesYGuardaJuntoConLaTransicion()
        {
            DetalleOferta barata = Detalle(1000m), cara = Detalle(1250m);
            var licitacion = Licitacion(EstadoLicitacion.Publicada, Oferta(10, barata), Oferta(11, cara));
            _repositorio.Setup(r => r.ObtenerParaActualizar(1)).Returns(licitacion);

            var resultado = _servicio.IniciarEvaluacion(1, TipoEvaluacion.MenorPrecio);

            resultado.Exito.Should().BeTrue();
            resultado.Mensaje.Should().Contain("Menor precio").And.Contain("2 puntajes");
            licitacion.EstadoDelProceso.Should().Be(EstadoLicitacion.EnEvaluacion);
            barata.Puntaje.Should().Be(100m);
            cara.Puntaje.Should().Be(80m);
            _repositorio.Verify(r => r.Actualizar(licitacion), Times.Once);
            _bitacora.Verify(b => b.RegistrarEvento("DetalleOferta", TipoEvento.Editar,
                It.Is<string>(d => d.Contains("Menor precio")), null, It.IsAny<object>()), Times.Once);
        }

        [Fact]
        public void IniciarEvaluacion_TransicionNoPermitida_NoCalculaNiGuarda()
        {
            var detalle = Detalle(1000m);
            _repositorio.Setup(r => r.ObtenerParaActualizar(1))
                .Returns(Licitacion(EstadoLicitacion.Borrador, Oferta(10, detalle)));

            var resultado = _servicio.IniciarEvaluacion(1, TipoEvaluacion.PrecioPlazo);

            resultado.Exito.Should().BeFalse();
            detalle.Puntaje.Should().BeNull();
            _repositorio.Verify(r => r.Actualizar(It.IsAny<Licitacion>()), Times.Never);
        }

        [Fact]
        public void IniciarEvaluacion_FormulaInvalida_NoCambiaElEstado()
        {
            var licitacion = Licitacion(EstadoLicitacion.Publicada, Oferta(10, Detalle(1000m)));
            _repositorio.Setup(r => r.ObtenerParaActualizar(1)).Returns(licitacion);

            var resultado = _servicio.IniciarEvaluacion(1, (TipoEvaluacion)99);

            resultado.Exito.Should().BeFalse();
            licitacion.EstadoDelProceso.Should().Be(EstadoLicitacion.Publicada);
            _repositorio.Verify(r => r.Actualizar(It.IsAny<Licitacion>()), Times.Never);
        }

        private static Licitacion Licitacion(EstadoLicitacion estado, params Oferta[] ofertas)
        {
            return new Licitacion
            {
                IdLicitacion = 1,
                Titulo = "Guantes de nitrilo talla M",
                FechaDeCierre = Hoy.AddDays(-1),
                Estado = true,
                EstadoDelProceso = estado,
                Ofertas = new List<Oferta>(ofertas)
            };
        }

        private static Oferta Oferta(int id, params DetalleOferta[] detalles)
        {
            return new Oferta
            {
                IdOferta = id,
                IdLicitacion = 1,
                PlazoEntregaDias = 7,
                FechaDeEnvio = Hoy.AddDays(-3),
                Sincronizada = true,
                Detalles = new List<DetalleOferta>(detalles)
            };
        }

        private static DetalleOferta Detalle(decimal precio)
        {
            return new DetalleOferta { Cantidad = 1m, PrecioUnitario = precio, FechaVencimientoLote = Hoy.AddYears(2) };













        }
    }
}