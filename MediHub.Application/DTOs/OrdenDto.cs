using System;
using MediHub.Domain.Enums;

namespace MediHub.Application.DTOs
{
    public class OrdenDto
    {
        public int IdOrden { get; set; }
        public Guid CodigoDeRastreo { get; set; }
        public int IdLicitacion { get; set; }
        public string TituloLicitacion { get; set; }
        public int IdProveedor { get; set; }
        public string NombreProveedor { get; set; }
        public decimal Monto { get; set; }
        public string DireccionDeEntrega { get; set; }
        public string Observaciones { get; set; }
        public DateTime FechaDeEntregaEstimada { get; set; }
        public EstadoOrden Estado { get; set; }
        public string EstadoDescripcion { get; set; }
        public string MotivoDeCancelacion { get; set; }
        public DateTime FechaDeRegistro { get; set; }
        public DateTime? FechaDeModificacion { get; set; }

        // Transiciones que permite el estado actual (sin considerar el rol de quien consulta).
        public bool PuedeConfirmar { get; set; }
        public bool PuedeDespachar { get; set; }
        public bool PuedeEntregar { get; set; }
        public bool PuedeCancelar { get; set; }
    }

    // Licitación adjudicada disponible para emitir su orden de compra.
    public class LicitacionParaOrdenDto
    {
        public int IdLicitacion { get; set; }
        public string Titulo { get; set; }
        public string NombreProveedor { get; set; }
        public decimal Monto { get; set; }
    }
}
