using System;
using System.Collections.Generic;
using MediHub.Domain.Entities;

namespace MediHub.Domain.Interfaces
{
    public interface IOrdenRepository
    {
        // Con idProveedor devuelve solo las órdenes de ese proveedor.
        IReadOnlyList<Orden> ObtenerTodas(int? idProveedor = null);
        Orden ObtenerPorId(int idOrden);
        Orden ObtenerPorCodigo(Guid codigoDeRastreo);
        bool ExisteParaLicitacion(int idLicitacion);

        // Adjudicación con su oferta ganadora, proveedor y licitación.
        Adjudicacion ObtenerAdjudicacion(int idLicitacion);

        // Licitaciones adjudicadas que todavía no tienen orden de compra.
        IReadOnlyList<Adjudicacion> ObtenerAdjudicacionesSinOrden();
        void Agregar(Orden orden);
        void Actualizar(Orden orden);
    }
}
