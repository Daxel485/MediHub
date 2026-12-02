using System;
using System.Collections.Generic;
using System.Web.Mvc;
using MediHub.Domain.Enums;
using MediHub.Web.FormModels;

namespace MediHub.Web.ViewModels
{
    // Fila del listado de órdenes.
    public class OrdenFilaViewModel
    {
        public int IdOrden { get; set; }
        public Guid CodigoDeRastreo { get; set; }
        public string TituloLicitacion { get; set; }
        public string NombreProveedor { get; set; }
        public decimal Monto { get; set; }
        public DateTime FechaDeEntregaEstimada { get; set; }
        public DateTime FechaDeRegistro { get; set; }
        public EstadoOrden Estado { get; set; }
        public string EstadoDescripcion { get; set; }
    }

    public class OrdenDetalleViewModel
    {
        public int IdOrden { get; set; }
        public Guid CodigoDeRastreo { get; set; }
        public int IdLicitacion { get; set; }
        public string TituloLicitacion { get; set; }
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

        // Botones visibles: los permite el estado de la orden y el rol de quien la consulta.
        public bool MostrarConfirmar { get; set; }
        public bool MostrarDespachar { get; set; }
        public bool MostrarEntregar { get; set; }
        public bool MostrarCancelar { get; set; }

        // Formulario de cambio de estado (conserva el motivo si la cancelación falla).
        public CambioEstadoOrdenFormModel CambioEstado { get; set; } = new CambioEstadoOrdenFormModel();
    }

    public class CrearOrdenViewModel
    {
        public CrearOrdenFormModel Formulario { get; set; } = new CrearOrdenFormModel();
        public IEnumerable<SelectListItem> Licitaciones { get; set; } = new List<SelectListItem>();
    }

    // Resultado público del rastreo: sin montos ni dirección de entrega.
    public class OrdenRastreoViewModel
    {
        public Guid CodigoDeRastreo { get; set; }
        public string TituloLicitacion { get; set; }
        public string NombreProveedor { get; set; }
        public EstadoOrden Estado { get; set; }
        public string EstadoDescripcion { get; set; }
        public DateTime FechaDeEntregaEstimada { get; set; }
        public DateTime FechaDeRegistro { get; set; }
        public DateTime? FechaDeModificacion { get; set; }
    }

    public class RastreoViewModel
    {
        public RastreoFormModel Formulario { get; set; } = new RastreoFormModel();
        public OrdenRastreoViewModel Resultado { get; set; }
        public bool Buscado { get; set; }
    }
}
