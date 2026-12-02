using System;
using System.Collections.Generic;
using MediHub.Application.Common;
using MediHub.Application.DTOs;

namespace MediHub.Application.Interfaces
{
    public interface IOrdenService
    {
        // El proveedor solo recibe sus órdenes; el comprador y el administrador, todas.
        Resultado<IReadOnlyList<OrdenDto>> ObtenerTodas(UsuarioActual usuario);
        Resultado<OrdenDto> ObtenerDetalle(int idOrden, UsuarioActual usuario);

        // Consulta pública por el código de rastreo; null si no existe.
        OrdenDto Rastrear(Guid codigoDeRastreo);
        IReadOnlyList<LicitacionParaOrdenDto> ObtenerLicitacionesParaOrden();
        Resultado<OrdenDto> Crear(CrearOrdenRequest request, UsuarioActual usuario);
        Resultado CambiarEstado(CambiarEstadoOrdenRequest request, UsuarioActual usuario);
    }
}
