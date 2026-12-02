using System;
using System.Collections.Generic;
using System.Linq;
using AutoMapper;
using FluentValidation;
using MediHub.Application.Common;
using MediHub.Application.DTOs;
using MediHub.Application.Interfaces;
using MediHub.Application.Notificaciones;
using MediHub.Application.Validators;
using MediHub.Domain.Entities;
using MediHub.Domain.Enums;
using MediHub.Domain.Interfaces;

namespace MediHub.Application.Services
{
    public class LicitacionService : ServicioBase, ILicitacionService
    {
        private const string TablaLicitacion = "Licitacion";
        private const string TablaOferta = "Oferta";
        private const string TablaItem = "ItemLicitacion";

        private readonly ILicitacionRepository _repositorio;
        private readonly IProveedorRepository _proveedores;
        private readonly IValidator<LicitacionDto> _validador;
        private readonly IValidator<ItemLicitacionDto> _validadorItem;
        private readonly IMapper _mapper;
        private readonly IClock _clock;
        private readonly NotificadorLicitacion _notificador;

        public LicitacionService(ILicitacionRepository repositorio, IProveedorRepository proveedores,
            IValidator<LicitacionDto> validador, IMapper mapper, IClock clock, IBitacoraService bitacora,
            NotificadorLicitacion notificador, IValidator<ItemLicitacionDto> validadorItem = null) : base(bitacora)
        {
            _repositorio = repositorio;
            _proveedores = proveedores;
            _validador = validador;
            _validadorItem = validadorItem ?? new ItemLicitacionDtoValidator();
            _mapper = mapper;
            _clock = clock;
            _notificador = notificador;
        }

        public IReadOnlyList<LicitacionDto> ObtenerTodas()
        {
            return _mapper.Map<List<LicitacionDto>>(_repositorio.ObtenerTodas());
        }

        public LicitacionDto ObtenerPorId(int idLicitacion)
        {
            var licitacion = _repositorio.ObtenerPorId(idLicitacion);
            return licitacion == null ? null : _mapper.Map<LicitacionDto>(licitacion);
        }

        public Resultado Registrar(LicitacionDto dto)
        {
            return Ejecutar(TablaLicitacion, () =>
            {
                var validacion = _validador.Validate(dto);
                if (!validacion.IsValid) return Resultado.Invalido(validacion);

                if (dto.Items != null)
                {
                    foreach (var itemDto in dto.Items)
                    {
                        var validacionItem = _validadorItem.Validate(itemDto);
                        if (!validacionItem.IsValid) return Resultado.Invalido(validacionItem);
                    }
                }

                if (_repositorio.ExisteTitulo(dto.Titulo))
                    return Resultado.Fallido("Ya existe una licitación con el título \"" + dto.Titulo + "\".");

                var licitacion = _mapper.Map<Licitacion>(dto);
                licitacion.FechaDeRegistro = _clock.Ahora;
                licitacion.Estado = true;
                licitacion.EstadoDelProceso = EstadoLicitacion.Borrador;

                if (dto.Items != null)
                {
                    foreach (var itemDto in dto.Items)
                    {
                        var item = _mapper.Map<ItemLicitacion>(itemDto);
                        item.IdItemLicitacion = 0;
                        licitacion.Items.Add(item);
                    }
                }

                _repositorio.Agregar(licitacion);

                Bitacora.RegistrarEvento(TablaLicitacion, TipoEvento.Registrar,
                    "Se registró la licitación " + licitacion.Titulo + ".",
                    datosPosteriores: new
                    {
                        licitacion.IdLicitacion,
                        licitacion.Titulo,
                        licitacion.Descripcion,
                        licitacion.FechaDeCierre,
                        licitacion.FechaDeRegistro,
                        licitacion.Estado,
                        licitacion.EstadoDelProceso,
                        licitacion.RutaTerminos,
                        CantidadDeItems = licitacion.Items.Count
                    });
                return Resultado.Correcto("Licitación registrada como borrador. Publíquela para notificar a los proveedores.");
            });
        }

        public Resultado ActualizarTerminos(int idLicitacion, string rutaTerminos)
        {
            return Ejecutar(TablaLicitacion, () =>
            {
                var licitacion = _repositorio.ObtenerParaActualizar(idLicitacion);
                if (licitacion == null)
                    return Resultado.Fallido("La licitación no existe.");

                if (licitacion.EstadoDelProceso != EstadoLicitacion.Borrador)
                    return Resultado.Fallido("Solo se pueden actualizar los términos en estado Borrador.");

                var rutaAnterior = licitacion.RutaTerminos;
                licitacion.RutaTerminos = rutaTerminos;
                licitacion.FechaDeModificacion = _clock.Ahora;
                _repositorio.Actualizar(licitacion);

                Bitacora.RegistrarEvento(TablaLicitacion, TipoEvento.Editar,
                    "Se actualizaron los términos PDF de la licitación " + licitacion.Titulo + ".",
                    new { licitacion.IdLicitacion, RutaTerminos = rutaAnterior },
                    new { licitacion.IdLicitacion, licitacion.RutaTerminos });
                return Resultado.Correcto("Términos de referencia actualizados correctamente.");
            });
        }

        public Resultado AgregarItem(ItemLicitacionDto dto)
        {
            return Ejecutar(TablaItem, () =>
            {
                var validacion = _validadorItem.Validate(dto);
                if (!validacion.IsValid) return Resultado.Invalido(validacion);

                var licitacion = _repositorio.ObtenerParaActualizar(dto.IdLicitacion);
                if (licitacion == null)
                    return Resultado.Fallido("La licitación no existe.");

                if (licitacion.EstadoDelProceso != EstadoLicitacion.Borrador)
                    return Resultado.Fallido("Solo se pueden agregar ítems cuando la licitación está en Borrador.");

                var item = _mapper.Map<ItemLicitacion>(dto);
                item.IdItemLicitacion = 0;
                _repositorio.AgregarItem(item);

                Bitacora.RegistrarEvento(TablaItem, TipoEvento.Registrar,
                    "Se agregó el ítem \"" + item.Descripcion + "\" a la licitación " + dto.IdLicitacion + ".",
                    datosPosteriores: new { item.IdItemLicitacion, item.IdLicitacion, item.Descripcion, item.Cantidad });
                return Resultado.Correcto("Ítem agregado correctamente.");
            });
        }

        public Resultado ActualizarItem(ItemLicitacionDto dto)
        {
            return Ejecutar(TablaItem, () =>
            {
                var validacion = _validadorItem.Validate(dto);
                if (!validacion.IsValid) return Resultado.Invalido(validacion);

                var item = _repositorio.ObtenerItem(dto.IdItemLicitacion);
                if (item == null)
                    return Resultado.Fallido("El ítem no existe.");

                var licitacion = _repositorio.ObtenerParaActualizar(item.IdLicitacion);
                if (licitacion == null || licitacion.EstadoDelProceso != EstadoLicitacion.Borrador)
                    return Resultado.Fallido("Solo se pueden editar ítems cuando la licitación está en Borrador.");

                var anterior = new { item.Descripcion, item.Cantidad, item.Unidad, item.VidaUtilMinimaMeses, item.RequiereCadenaDeFrio };
                item.Descripcion = dto.Descripcion;
                item.Cantidad = dto.Cantidad;
                item.Unidad = dto.Unidad;
                item.VidaUtilMinimaMeses = dto.VidaUtilMinimaMeses;
                item.RequiereCadenaDeFrio = dto.RequiereCadenaDeFrio;
                _repositorio.ActualizarItem(item);

                Bitacora.RegistrarEvento(TablaItem, TipoEvento.Editar,
                    "Se actualizó el ítem \"" + item.Descripcion + "\".",
                    anterior,
                    new { item.Descripcion, item.Cantidad, item.Unidad, item.VidaUtilMinimaMeses, item.RequiereCadenaDeFrio });
                return Resultado.Correcto("Ítem actualizado correctamente.");
            });
        }

        public Resultado EliminarItem(int idItemLicitacion)
        {
            return Ejecutar(TablaItem, () =>
            {
                var item = _repositorio.ObtenerItem(idItemLicitacion);
                if (item == null)
                    return Resultado.Fallido("El ítem no existe.");

                var licitacion = _repositorio.ObtenerParaActualizar(item.IdLicitacion);
                if (licitacion == null || licitacion.EstadoDelProceso != EstadoLicitacion.Borrador)
                    return Resultado.Fallido("Solo se pueden eliminar ítems cuando la licitación está en Borrador.");

                Bitacora.RegistrarEvento(TablaItem, TipoEvento.Eliminar,
                    "Se eliminó el ítem \"" + item.Descripcion + "\" (id=" + idItemLicitacion + ").",
                    datosAnteriores: new { item.IdItemLicitacion, item.IdLicitacion, item.Descripcion });
                _repositorio.EliminarItem(item);
                return Resultado.Correcto("Ítem eliminado correctamente.");
            });
        }

        public Resultado Publicar(int idLicitacion)
        {
            return CambiarEstado(idLicitacion, "publicó",
                licitacion => licitacion.Publicar(_clock.Ahora),
                (licitacion, estadoAnterior) =>
                    _notificador.NotificarPublicacion(licitacion, _proveedores.ObtenerTodos()));
        }

        public Resultado IniciarEvaluacion(int idLicitacion)
        {
            return CambiarEstado(idLicitacion, "pasó a evaluación",
                licitacion => licitacion.IniciarEvaluacion(_clock.Ahora),
                (licitacion, estadoAnterior) => ResumenDeEnvio.Vacio);
        }

        // La adjudicación la registra PortalOfertasService.Adjudicar, que también pasa por el estado.
        public Resultado Cerrar(int idLicitacion)
        {
            return CambiarEstado(idLicitacion, "cerró",
                licitacion => licitacion.Cerrar(_clock.Ahora),
                (licitacion, estadoAnterior) =>
                {
                    // Si se cierra sin adjudicar mientras recibía o evaluaba ofertas, la licitación queda desierta
                    // y se avisa a todos los oferentes. Cerrar un borrador o una adjudicada no genera correos.
                    var quedoDesierta = estadoAnterior == EstadoLicitacion.Publicada
                                        || estadoAnterior == EstadoLicitacion.EnEvaluacion;
                    return quedoDesierta
                        ? _notificador.NotificarDesierta(licitacion, licitacion.Ofertas)
                        : ResumenDeEnvio.Vacio;
                });
        }

        public IReadOnlyList<OfertaDto> ObtenerOfertas(int idLicitacion)
        {
            return _mapper.Map<List<OfertaDto>>(_repositorio.ObtenerOfertas(idLicitacion));
        }

        public Resultado SincronizarOferta(int idOferta)
        {
            return Ejecutar(TablaOferta, () =>
            {
                var oferta = _repositorio.ObtenerOferta(idOferta);
                if (oferta == null)
                    return Resultado.Fallido("La oferta no existe.");

                if (oferta.Licitacion != null && !oferta.Licitacion.EstadoActual.PermiteSincronizarOfertas)
                    return Resultado.Fallido("No se pueden sincronizar ofertas de una licitación en estado "
                                             + oferta.Licitacion.EstadoActual.Nombre + ".");

                try
                {
                    oferta.Sincronizar();
                }
                catch (InvalidOperationException ex)
                {
                    return Resultado.Fallido(ex.Message);
                }

                _repositorio.ActualizarOferta(oferta);
                Bitacora.RegistrarEvento(TablaOferta, TipoEvento.Editar,
                    "Se sincronizó la oferta " + oferta.IdOferta + ".",
                    new { oferta.IdOferta, Sincronizada = false },
                    new { oferta.IdOferta, Sincronizada = true });
                return Resultado.Correcto("Oferta sincronizada correctamente.");
            });
        }

        // Plantilla común de las transiciones: cargar, delegar al estado (patrón State), guardar,
        // registrar en la bitácora y enviar las notificaciones que correspondan.
        private Resultado CambiarEstado(int idLicitacion, string verbo, Action<Licitacion> transicion,
            Func<Licitacion, EstadoLicitacion, ResumenDeEnvio> notificar)
        {
            return Ejecutar(TablaLicitacion, () =>
            {
                var licitacion = _repositorio.ObtenerParaActualizar(idLicitacion);
                if (licitacion == null)
                    return Resultado.Fallido("La licitación no existe.");

                var estadoAnterior = licitacion.EstadoDelProceso;
                try
                {
                    transicion(licitacion);
                }
                catch (InvalidOperationException ex)
                {
                    return Resultado.Fallido(ex.Message);
                }

                _repositorio.Actualizar(licitacion);
                Bitacora.RegistrarEvento(TablaLicitacion, TipoEvento.Editar,
                    "Se " + verbo + " la licitación " + licitacion.Titulo + ".",
                    new { licitacion.IdLicitacion, EstadoDelProceso = estadoAnterior.ToString() },
                    new
                    {
                        licitacion.IdLicitacion,
                        EstadoDelProceso = licitacion.EstadoDelProceso.ToString(),
                        licitacion.FechaDeModificacion
                    });

                var envio = notificar(licitacion, estadoAnterior);
                return Resultado.Correcto("La licitación quedó en estado " + licitacion.EstadoActual.Nombre + "."
                                          + envio.Describir());
            });
        }
    }
}
