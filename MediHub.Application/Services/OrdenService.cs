using System;
using System.Collections.Generic;
using System.Linq;
using AutoMapper;
using FluentValidation;
using MediHub.Application.Common;
using MediHub.Application.DTOs;
using MediHub.Application.Interfaces;
using MediHub.Domain.Entities;
using MediHub.Domain.Enums;
using MediHub.Domain.Interfaces;

namespace MediHub.Application.Services
{
    public class OrdenService : ServicioBase, IOrdenService
    {
        private const string TablaOrden = "Orden";

        private readonly IOrdenRepository _repositorio;
        private readonly IUsuarioRepository _usuarios;
        private readonly IValidator<CrearOrdenRequest> _validadorCrear;
        private readonly IValidator<CambiarEstadoOrdenRequest> _validadorCambio;
        private readonly IMapper _mapper;
        private readonly IClock _clock;

        public OrdenService(IOrdenRepository repositorio, IUsuarioRepository usuarios,
            IValidator<CrearOrdenRequest> validadorCrear, IValidator<CambiarEstadoOrdenRequest> validadorCambio,
            IMapper mapper, IClock clock, IBitacoraService bitacora) : base(bitacora)
        {
            _repositorio = repositorio;
            _usuarios = usuarios;
            _validadorCrear = validadorCrear;
            _validadorCambio = validadorCambio;
            _mapper = mapper;
            _clock = clock;
        }

        public Resultado<IReadOnlyList<OrdenDto>> ObtenerTodas(UsuarioActual usuario)
        {
            if (usuario.EsComprador)
                return Resultado<IReadOnlyList<OrdenDto>>.Correcto(Mapear(_repositorio.ObtenerTodas()));

            var idProveedor = ProveedorDe(usuario);
            if (!idProveedor.HasValue)
                return Resultado<IReadOnlyList<OrdenDto>>.Desde(
                    Resultado.Prohibido("Su cuenta no está asociada a un proveedor activo."));
            return Resultado<IReadOnlyList<OrdenDto>>.Correcto(Mapear(_repositorio.ObtenerTodas(idProveedor)));
        }

        public Resultado<OrdenDto> ObtenerDetalle(int idOrden, UsuarioActual usuario)
        {
            var orden = _repositorio.ObtenerPorId(idOrden);
            if (orden == null)
                return Resultado<OrdenDto>.Desde(Resultado.NoEncontrado("La orden no existe."));

            var acceso = VerificarAcceso(orden, usuario);
            return acceso != null
                ? Resultado<OrdenDto>.Desde(acceso)
                : Resultado<OrdenDto>.Correcto(_mapper.Map<OrdenDto>(orden));
        }

        public OrdenDto Rastrear(Guid codigoDeRastreo)
        {
            if (codigoDeRastreo == Guid.Empty) return null;
            var orden = _repositorio.ObtenerPorCodigo(codigoDeRastreo);
            return orden == null ? null : _mapper.Map<OrdenDto>(orden);
        }

        public IReadOnlyList<LicitacionParaOrdenDto> ObtenerLicitacionesParaOrden()
        {
            return _mapper.Map<List<LicitacionParaOrdenDto>>(_repositorio.ObtenerAdjudicacionesSinOrden());
        }

        public Resultado<OrdenDto> Crear(CrearOrdenRequest request, UsuarioActual usuario)
        {
            if (!usuario.EsComprador)
                return Resultado<OrdenDto>.Desde(Resultado.Prohibido("Solo un comprador puede emitir órdenes de compra."));

            OrdenDto creada = null;
            var resultado = Ejecutar(TablaOrden, () =>
            {
                var validacion = _validadorCrear.Validate(request);
                if (!validacion.IsValid) return Resultado.Invalido(validacion);

                var adjudicacion = _repositorio.ObtenerAdjudicacion(request.IdLicitacion);
                if (adjudicacion == null)
                    return Resultado.NoEncontrado("La licitación no existe o todavía no está adjudicada.");
                if (_repositorio.ExisteParaLicitacion(request.IdLicitacion))
                    return Resultado.Conflicto("Esta licitación ya tiene una orden de compra.");

                Orden orden;
                try
                {
                    orden = Orden.Emitir(adjudicacion, request.DireccionDeEntrega.Trim(),
                        string.IsNullOrWhiteSpace(request.Observaciones) ? null : request.Observaciones.Trim(),
                        request.FechaDeEntregaEstimada, _clock.Ahora);
                }
                catch (InvalidOperationException ex)
                {
                    return Resultado.Conflicto(ex.Message);
                }

                _repositorio.Agregar(orden);
                Bitacora.RegistrarEvento(TablaOrden, TipoEvento.Registrar,
                    "Se emitió la orden de compra " + orden.IdOrden + " para la licitación " + orden.IdLicitacion + ".",
                    datosPosteriores: new
                    {
                        orden.IdOrden,
                        orden.CodigoDeRastreo,
                        orden.IdLicitacion,
                        orden.IdOferta,
                        orden.IdProveedor,
                        orden.Monto,
                        orden.FechaDeEntregaEstimada,
                        Estado = orden.Estado.ToString()
                    });

                orden.Licitacion = adjudicacion.Licitacion;
                orden.Proveedor = adjudicacion.Oferta.Proveedor;
                creada = _mapper.Map<OrdenDto>(orden);
                return Resultado.Correcto("Orden de compra emitida. Código de rastreo: " + orden.CodigoDeRastreo + ".");
            });

            return resultado.Exito ? Resultado<OrdenDto>.Correcto(creada, resultado.Mensaje) : Resultado<OrdenDto>.Desde(resultado);
        }

        public Resultado CambiarEstado(CambiarEstadoOrdenRequest request, UsuarioActual usuario)
        {
            return Ejecutar(TablaOrden, () =>
            {
                var validacion = _validadorCambio.Validate(request);
                if (!validacion.IsValid) return Resultado.Invalido(validacion);

                var orden = _repositorio.ObtenerPorId(request.IdOrden);
                if (orden == null) return Resultado.NoEncontrado("La orden no existe.");

                var acceso = VerificarAcceso(orden, usuario) ?? VerificarPermisoDeAccion(request.Accion, usuario);
                if (acceso != null) return acceso;

                var estadoAnterior = orden.Estado;
                try
                {
                    Aplicar(orden, request);
                }
                catch (InvalidOperationException ex)
                {
                    return Resultado.Conflicto(ex.Message);
                }

                _repositorio.Actualizar(orden);
                Bitacora.RegistrarEvento(TablaOrden, TipoEvento.Editar,
                    "La orden " + orden.IdOrden + " pasó a " + Orden.Describir(orden.Estado) + ".",
                    new { orden.IdOrden, Estado = estadoAnterior.ToString() },
                    new { orden.IdOrden, Estado = orden.Estado.ToString(), orden.MotivoDeCancelacion, orden.FechaDeModificacion });
                return Resultado.Correcto("La orden quedó " + Orden.Describir(orden.Estado).ToLowerInvariant() + ".");
            });
        }

        private void Aplicar(Orden orden, CambiarEstadoOrdenRequest request)
        {
            var ahora = _clock.Ahora;
            switch (request.Accion)
            {
                case AccionOrden.Confirmar: orden.Confirmar(ahora); break;
                case AccionOrden.Despachar: orden.Despachar(ahora); break;
                case AccionOrden.Entregar: orden.Entregar(ahora); break;
                case AccionOrden.Cancelar: orden.Cancelar(request.Motivo, ahora); break;
                default: throw new ArgumentOutOfRangeException(nameof(request));
            }
        }

        // El proveedor confirma y despacha; el comprador recibe la entrega o cancela.
        private static Resultado VerificarPermisoDeAccion(AccionOrden accion, UsuarioActual usuario)
        {
            var delProveedor = accion == AccionOrden.Confirmar || accion == AccionOrden.Despachar;
            if (delProveedor && !usuario.EsProveedor)
                return Resultado.Prohibido("Solo el proveedor de la orden puede confirmarla o despacharla.");
            if (!delProveedor && !usuario.EsComprador)
                return Resultado.Prohibido("Solo un comprador puede recibir o cancelar la orden.");
            return null;
        }

        // null si puede ver la orden; si no, el fallo que corresponde.
        private Resultado VerificarAcceso(Orden orden, UsuarioActual usuario)
        {
            if (usuario.EsComprador) return null;
            var idProveedor = ProveedorDe(usuario);
            return idProveedor.HasValue && idProveedor.Value == orden.IdProveedor
                ? null
                : Resultado.Prohibido("No tiene acceso a esta orden.");
        }

        private int? ProveedorDe(UsuarioActual usuario)
        {
            if (!usuario.EsProveedor || usuario.IdNetUser == Guid.Empty) return null;
            var cuenta = _usuarios.ObtenerPorIdNetUser(usuario.IdNetUser);
            return cuenta != null && cuenta.Estado ? cuenta.IdProveedor : (int?)null;
        }

        private IReadOnlyList<OrdenDto> Mapear(IEnumerable<Orden> ordenes)
        {
            return _mapper.Map<List<OrdenDto>>(ordenes.ToList());
        }
    }
}
