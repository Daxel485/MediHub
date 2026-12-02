using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using MediHub.Domain.Entities;
using MediHub.Domain.Interfaces;
using MediHub.Infrastructure.Data;

namespace MediHub.Infrastructure.Repositories
{
    public class OrdenRepository : IOrdenRepository
    {
        private readonly MediHubContext _contexto;

        public OrdenRepository(MediHubContext contexto)
        {
            _contexto = contexto;
        }

        public IReadOnlyList<Orden> ObtenerTodas(int? idProveedor = null)
        {
            var consulta = _contexto.Ordenes.AsNoTracking()
                .Include(o => o.Licitacion)
                .Include(o => o.Proveedor);
            if (idProveedor.HasValue)
                consulta = consulta.Where(o => o.IdProveedor == idProveedor.Value);
            return consulta.OrderByDescending(o => o.FechaDeRegistro).ToList();
        }

        // Con seguimiento de cambios, para las transiciones de estado.
        public Orden ObtenerPorId(int idOrden)
        {
            return _contexto.Ordenes
                .Include(o => o.Licitacion)
                .Include(o => o.Proveedor)
                .SingleOrDefault(o => o.IdOrden == idOrden);
        }

        public Orden ObtenerPorCodigo(Guid codigoDeRastreo)
        {
            return _contexto.Ordenes.AsNoTracking()
                .Include(o => o.Licitacion)
                .Include(o => o.Proveedor)
                .SingleOrDefault(o => o.CodigoDeRastreo == codigoDeRastreo);
        }

        public bool ExisteParaLicitacion(int idLicitacion)
        {
            return _contexto.Ordenes.Any(o => o.IdLicitacion == idLicitacion);
        }

        public Adjudicacion ObtenerAdjudicacion(int idLicitacion)
        {
            return _contexto.Adjudicaciones.AsNoTracking()
                .Include(a => a.Licitacion)
                .Include(a => a.Oferta.Proveedor)
                .SingleOrDefault(a => a.IdLicitacion == idLicitacion);
        }

        public IReadOnlyList<Adjudicacion> ObtenerAdjudicacionesSinOrden()
        {
            return _contexto.Adjudicaciones.AsNoTracking()
                .Include(a => a.Licitacion)
                .Include(a => a.Oferta.Proveedor)
                .Where(a => !_contexto.Ordenes.Any(o => o.IdLicitacion == a.IdLicitacion))
                .OrderByDescending(a => a.FechaDeAdjudicacion)
                .ToList();
        }

        public void Agregar(Orden orden)
        {
            _contexto.Ordenes.Add(orden);
            _contexto.SaveChanges();
        }

        public void Actualizar(Orden orden)
        {
            _contexto.SaveChanges();
        }
    }
}
