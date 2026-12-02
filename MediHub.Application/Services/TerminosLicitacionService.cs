using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MediHub.Application.DTOs;
using MediHub.Application.Interfaces;
using MediHub.Domain.Entities;
using MediHub.Domain.Interfaces;

namespace MediHub.Application.Services
{
    public class TerminosLicitacionService : ITerminosLicitacion
    {
        private readonly ILicitacionRepository _repositorio;

        public TerminosLicitacionService(ILicitacionRepository repositorio)
        {
            _repositorio = repositorio;
        }

        public IReadOnlyList<ItemParaOfertarDto> ObtenerItems(Licitacion licitacion)
        {
            if (licitacion == null) return Array.Empty<ItemParaOfertarDto>();

            var items = licitacion.Items;
            if ((items == null || items.Count == 0) && licitacion.IdLicitacion > 0)
                items = _repositorio.ObtenerPorId(licitacion.IdLicitacion)?.Items;

            if (items != null && items.Count > 0)
            {
                return items.OrderBy(i => i.IdItemLicitacion)
                    .Select(i => new ItemParaOfertarDto
                    {
                        IdItemLicitacion = i.IdItemLicitacion,
                        Descripcion = i.Descripcion,
                        Cantidad = i.Cantidad,
                        Unidad = i.Unidad,
                        VidaUtilMinimaMeses = i.VidaUtilMinimaMeses,
                        RequiereCadenaDeFrio = i.RequiereCadenaDeFrio
                    })
                    .ToList();
            }

            // Respaldo para licitaciones creadas antes del catálogo de ítems.
            return new[]
            {
                new ItemParaOfertarDto { Descripcion = licitacion.Titulo, Cantidad = 1m, Unidad = "oferta" }
            };
        }

        public bool TienePdf(int idLicitacion)
        {
            var ruta = ResolverRutaPdf(idLicitacion);
            return ruta != null && File.Exists(ruta);
        }

        public Stream AbrirPdf(int idLicitacion)
        {
            var ruta = ResolverRutaPdf(idLicitacion);
            if (ruta == null || !File.Exists(ruta)) return null;
            return new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read);
        }

        private string ResolverRutaPdf(int idLicitacion)
        {
            var licitacion = _repositorio.ObtenerPorId(idLicitacion);
            if (licitacion == null || string.IsNullOrWhiteSpace(licitacion.RutaTerminos)) return null;

            var ruta = licitacion.RutaTerminos;
            if (!Path.IsPathRooted(ruta))
                ruta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ruta.TrimStart('~', '/', '\\'));

            return ruta;
        }
    }
}
