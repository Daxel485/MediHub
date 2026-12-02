using System;
using System.Collections.Generic;
using FluentAssertions;
using MediHub.Application.Common;
using MediHub.Application.DTOs;
using MediHub.Application.Interfaces;
using MediHub.Application.Services;
using MediHub.Application.Validators;
using MediHub.Domain.Constants;
using MediHub.Domain.Entities;
using MediHub.Domain.Enums;
using MediHub.Domain.Interfaces;
using MediHub.Tests.Comun;
using Moq;
using Xunit;

namespace MediHub.Tests.Application
{
    public class OrdenServiceTests
    {
        private static readonly DateTime Hoy = new DateTime(2026, 12, 2, 10, 0, 0);
        private static readonly Guid CuentaProveedor = Guid.Parse("0A7F3C2E-5B9D-4C11-8E6A-2F4D9B1C7E30");
        private static readonly Guid CuentaOtroProveedor = Guid.Parse("6D2B8E41-93AF-4F0C-A7D5-1C8E6B3F9A24");

        private static readonly UsuarioActual Comprador = new UsuarioActual(Guid.NewGuid(), Roles.Comprador);
        private static readonly UsuarioActual Proveedor = new UsuarioActual(CuentaProveedor, Roles.Proveedor);
        private static readonly UsuarioActual OtroProveedor = new UsuarioActual(CuentaOtroProveedor, Roles.Proveedor);

        private readonly Mock<IOrdenRepository> _repositorio = new Mock<IOrdenRepository>();
        private readonly Mock<IUsuarioRepository> _usuarios = new Mock<IUsuarioRepository>();
        private readonly Mock<IBitacoraService> _bitacora = new Mock<IBitacoraService>();
        private readonly OrdenService _servicio;

        public OrdenServiceTests()
        {
            _usuarios.Setup(u => u.ObtenerPorIdNetUser(CuentaProveedor)).Returns(new Usuario { IdProveedor = 9, Estado = true });
            _usuarios.Setup(u => u.ObtenerPorIdNetUser(CuentaOtroProveedor)).Returns(new Usuario { IdProveedor = 4, Estado = true });
            var reloj = new RelojFijo(Hoy);
            _servicio = new OrdenService(_repositorio.Object, _usuarios.Object, new CrearOrdenRequestValidator(reloj),
                new CambiarEstadoOrdenRequestValidator(), Mapeador.Crear(), reloj, _bitacora.Object);
        }

        [Fact]
        public void Crear_DatosValidos_EmiteLaOrdenYLaRegistraEnLaBitacora()
        {
            _repositorio.Setup(r => r.ObtenerAdjudicacion(7)).Returns(Adjudicacion());
            Orden guardada = null;
            _repositorio.Setup(r => r.Agregar(It.IsAny<Orden>())).Callback<Orden>(o => { o.IdOrden = 3; guardada = o; });

            var resultado = _servicio.Crear(Solicitud(), Comprador);

            resultado.Exito.Should().BeTrue();
            resultado.Valor.IdOrden.Should().Be(3);
            resultado.Valor.NombreProveedor.Should().Be("Droguería Central S.A.");
            resultado.Valor.TituloLicitacion.Should().Be("Guantes de nitrilo");
            resultado.Valor.EstadoDescripcion.Should().Be("Emitida");
            resultado.Mensaje.Should().Contain(guardada.CodigoDeRastreo.ToString());
            guardada.DireccionDeEntrega.Should().Be("Bodega central");
            _bitacora.Verify(b => b.RegistrarEvento("Orden", TipoEvento.Registrar, It.IsAny<string>(), null, It.IsAny<object>()), Times.Once);
        }

        [Fact]
        public void Crear_LicitacionConOrden_DevuelveConflicto()
        {
            _repositorio.Setup(r => r.ObtenerAdjudicacion(7)).Returns(Adjudicacion());
            _repositorio.Setup(r => r.ExisteParaLicitacion(7)).Returns(true);

            var resultado = _servicio.Crear(Solicitud(), Comprador);

            resultado.Fallo.Should().Be(TipoDeFallo.Conflicto);
            _repositorio.Verify(r => r.Agregar(It.IsAny<Orden>()), Times.Never);
        }

        [Fact]
        public void Crear_LicitacionSinAdjudicar_DevuelveNoEncontrado()
        {
            _servicio.Crear(Solicitud(), Comprador).Fallo.Should().Be(TipoDeFallo.NoEncontrado);
        }

        [Fact]
        public void Crear_DatosInvalidos_DevuelveErroresPorCampo()
        {
            var solicitud = Solicitud();
            solicitud.DireccionDeEntrega = "";
            solicitud.FechaDeEntregaEstimada = Hoy;

            var resultado = _servicio.Crear(solicitud, Comprador);

            resultado.Fallo.Should().Be(TipoDeFallo.Validacion);
            resultado.Errores.Should().Contain(e => e.Propiedad == "DireccionDeEntrega")
                .And.Contain(e => e.Propiedad == "FechaDeEntregaEstimada");
        }

        [Fact]
        public void Crear_ComoProveedor_DevuelveProhibido()
        {
            _servicio.Crear(Solicitud(), Proveedor).Fallo.Should().Be(TipoDeFallo.Prohibido);
            _repositorio.Verify(r => r.ObtenerAdjudicacion(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ObtenerTodas_Proveedor_SoloVeSusOrdenes()
        {
            _repositorio.Setup(r => r.ObtenerTodas(9)).Returns(new[] { Orden(EstadoOrden.Emitida) });

            var resultado = _servicio.ObtenerTodas(Proveedor);

            resultado.Valor.Should().ContainSingle();
            _repositorio.Verify(r => r.ObtenerTodas(null), Times.Never);
        }

        [Fact]
        public void ObtenerTodas_ProveedorSinCuentaVinculada_DevuelveProhibido()
        {
            var sinVincular = new UsuarioActual(Guid.NewGuid(), Roles.Proveedor);

            _servicio.ObtenerTodas(sinVincular).Fallo.Should().Be(TipoDeFallo.Prohibido);
        }

        [Fact]
        public void ObtenerDetalle_OrdenDeOtroProveedor_DevuelveProhibido()
        {
            _repositorio.Setup(r => r.ObtenerPorId(3)).Returns(Orden(EstadoOrden.Emitida));

            _servicio.ObtenerDetalle(3, OtroProveedor).Fallo.Should().Be(TipoDeFallo.Prohibido);
            _servicio.ObtenerDetalle(3, Proveedor).Exito.Should().BeTrue();
        }

        [Fact]
        public void ObtenerDetalle_Inexistente_DevuelveNoEncontrado()
        {
            _servicio.ObtenerDetalle(404, Comprador).Fallo.Should().Be(TipoDeFallo.NoEncontrado);
        }

        [Fact]
        public void CambiarEstado_ProveedorConfirma_GuardaYRegistra()
        {
            var orden = Orden(EstadoOrden.Emitida);
            _repositorio.Setup(r => r.ObtenerPorId(3)).Returns(orden);

            var resultado = _servicio.CambiarEstado(Cambio(AccionOrden.Confirmar), Proveedor);

            resultado.Exito.Should().BeTrue();
            orden.Estado.Should().Be(EstadoOrden.Confirmada);
            _repositorio.Verify(r => r.Actualizar(orden), Times.Once);
            _bitacora.Verify(b => b.RegistrarEvento("Orden", TipoEvento.Editar, It.IsAny<string>(), It.IsAny<object>(), It.IsAny<object>()), Times.Once);
        }

        [Fact]
        public void CambiarEstado_CompradorIntentaConfirmar_DevuelveProhibido()
        {
            var orden = Orden(EstadoOrden.Emitida);
            _repositorio.Setup(r => r.ObtenerPorId(3)).Returns(orden);

            _servicio.CambiarEstado(Cambio(AccionOrden.Confirmar), Comprador).Fallo.Should().Be(TipoDeFallo.Prohibido);
            orden.Estado.Should().Be(EstadoOrden.Emitida);
        }

        [Fact]
        public void CambiarEstado_TransicionNoPermitida_DevuelveConflicto()
        {
            var orden = Orden(EstadoOrden.Emitida);
            _repositorio.Setup(r => r.ObtenerPorId(3)).Returns(orden);

            var resultado = _servicio.CambiarEstado(Cambio(AccionOrden.Entregar), Comprador);

            resultado.Fallo.Should().Be(TipoDeFallo.Conflicto);
            _repositorio.Verify(r => r.Actualizar(It.IsAny<Orden>()), Times.Never);
        }

        [Fact]
        public void CambiarEstado_CancelarSinMotivo_DevuelveErrorDeValidacion()
        {
            _repositorio.Setup(r => r.ObtenerPorId(3)).Returns(Orden(EstadoOrden.Emitida));

            var resultado = _servicio.CambiarEstado(Cambio(AccionOrden.Cancelar), Comprador);

            resultado.Fallo.Should().Be(TipoDeFallo.Validacion);
            resultado.Errores.Should().Contain(e => e.Propiedad == "Motivo");
        }

        [Fact]
        public void Rastrear_CodigoVacioOInexistente_DevuelveNull()
        {
            _servicio.Rastrear(Guid.Empty).Should().BeNull();
            _servicio.Rastrear(Guid.NewGuid()).Should().BeNull();
            _repositorio.Verify(r => r.ObtenerPorCodigo(Guid.Empty), Times.Never);
        }

        private static CrearOrdenRequest Solicitud() => new CrearOrdenRequest
        {
            IdLicitacion = 7,
            DireccionDeEntrega = "  Bodega central ",
            FechaDeEntregaEstimada = Hoy.AddDays(10)
        };

        private static CambiarEstadoOrdenRequest Cambio(AccionOrden accion) =>
            new CambiarEstadoOrdenRequest { IdOrden = 3, Accion = accion };

        private static Orden Orden(EstadoOrden estado) => new Orden
        {
            IdOrden = 3,
            IdProveedor = 9,
            Estado = estado,
            Licitacion = new Licitacion { Titulo = "Guantes de nitrilo" },
            Proveedor = new Proveedor { Nombre = "Droguería Central S.A." }
        };

        private static Adjudicacion Adjudicacion() => new Adjudicacion
        {
            IdLicitacion = 7,
            IdOferta = 11,
            Licitacion = new Licitacion { IdLicitacion = 7, Titulo = "Guantes de nitrilo" },
            Oferta = new Oferta
            {
                IdOferta = 11, IdLicitacion = 7, IdProveedor = 9, Monto = 870000m,
                Proveedor = new Proveedor { IdProveedor = 9, Nombre = "Droguería Central S.A." }
            }
        };
    }
}
