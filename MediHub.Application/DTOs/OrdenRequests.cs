using System;

namespace MediHub.Application.DTOs
{
    public class CrearOrdenRequest
    {
        public int IdLicitacion { get; set; }
        public string DireccionDeEntrega { get; set; }
        public string Observaciones { get; set; }
        public DateTime FechaDeEntregaEstimada { get; set; }
    }

    public enum AccionOrden
    {
        Confirmar = 1,
        Despachar = 2,
        Entregar = 3,
        Cancelar = 4
    }

    public class CambiarEstadoOrdenRequest
    {
        public int IdOrden { get; set; }
        public AccionOrden Accion { get; set; }

        // Solo se usa al cancelar.
        public string Motivo { get; set; }
    }
}
