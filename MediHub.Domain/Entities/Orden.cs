using System;
using MediHub.Domain.Enums;

namespace MediHub.Domain.Entities
{
    // Orden de compra que el comprador emite al proveedor ganador de una licitación adjudicada.
    // Flujo: Emitida → Confirmada (proveedor) → En tránsito (proveedor) → Entregada (comprador).
    // Se puede cancelar mientras no haya salido a entrega.
    public class Orden
    {
        public int IdOrden { get; set; }
        public Guid CodigoDeRastreo { get; set; }
        public int IdLicitacion { get; set; }
        public int IdOferta { get; set; }
        public int IdProveedor { get; set; }
        public decimal Monto { get; set; }
        public string DireccionDeEntrega { get; set; }
        public string Observaciones { get; set; }
        public DateTime FechaDeEntregaEstimada { get; set; }
        public EstadoOrden Estado { get; set; } = EstadoOrden.Emitida;
        public string MotivoDeCancelacion { get; set; }
        public DateTime FechaDeRegistro { get; set; }
        public DateTime? FechaDeModificacion { get; set; }

        public virtual Licitacion Licitacion { get; set; }
        public virtual Oferta Oferta { get; set; }
        public virtual Proveedor Proveedor { get; set; }

        public bool PuedeConfirmar => Estado == EstadoOrden.Emitida;
        public bool PuedeDespachar => Estado == EstadoOrden.Confirmada;
        public bool PuedeEntregar => Estado == EstadoOrden.EnTransito;
        public bool PuedeCancelar => Estado == EstadoOrden.Emitida || Estado == EstadoOrden.Confirmada;

        // Crea la orden a partir de la adjudicación: el proveedor y el monto salen de la oferta ganadora.
        public static Orden Emitir(Adjudicacion adjudicacion, string direccionDeEntrega, string observaciones,
            DateTime fechaDeEntregaEstimada, DateTime ahora)
        {
            if (adjudicacion == null) throw new ArgumentNullException(nameof(adjudicacion));
            if (adjudicacion.Oferta == null)
                throw new ArgumentException("La adjudicación debe incluir la oferta ganadora.", nameof(adjudicacion));
            if (fechaDeEntregaEstimada.Date <= ahora.Date)
                throw new InvalidOperationException("La fecha de entrega estimada debe ser posterior a hoy.");

            return new Orden
            {
                CodigoDeRastreo = Guid.NewGuid(),
                IdLicitacion = adjudicacion.IdLicitacion,
                IdOferta = adjudicacion.IdOferta,
                IdProveedor = adjudicacion.Oferta.IdProveedor,
                Monto = adjudicacion.Oferta.Monto,
                DireccionDeEntrega = direccionDeEntrega,
                Observaciones = observaciones,
                FechaDeEntregaEstimada = fechaDeEntregaEstimada.Date,
                Estado = EstadoOrden.Emitida,
                FechaDeRegistro = ahora
            };
        }

        public void Confirmar(DateTime ahora)
        {
            Validar(PuedeConfirmar, "confirmar");
            CambiarA(EstadoOrden.Confirmada, ahora);
        }

        public void Despachar(DateTime ahora)
        {
            Validar(PuedeDespachar, "despachar");
            CambiarA(EstadoOrden.EnTransito, ahora);
        }

        public void Entregar(DateTime ahora)
        {
            Validar(PuedeEntregar, "marcar como entregada");
            CambiarA(EstadoOrden.Entregada, ahora);
        }

        public void Cancelar(string motivo, DateTime ahora)
        {
            if (string.IsNullOrWhiteSpace(motivo))
                throw new ArgumentException("El motivo de cancelación es obligatorio.", nameof(motivo));
            Validar(PuedeCancelar, "cancelar");
            MotivoDeCancelacion = motivo.Trim();
            CambiarA(EstadoOrden.Cancelada, ahora);
        }

        public static string Describir(EstadoOrden estado)
        {
            switch (estado)
            {
                case EstadoOrden.Emitida: return "Emitida";
                case EstadoOrden.Confirmada: return "Confirmada";
                case EstadoOrden.EnTransito: return "En tránsito";
                case EstadoOrden.Entregada: return "Entregada";
                case EstadoOrden.Cancelada: return "Cancelada";
                default: return estado.ToString();
            }
        }

        private void Validar(bool permitido, string accion)
        {
            if (!permitido)
                throw new InvalidOperationException(
                    "No se puede " + accion + " una orden en estado " + Describir(Estado) + ".");
        }

        private void CambiarA(EstadoOrden estado, DateTime ahora)
        {
            Estado = estado;
            FechaDeModificacion = ahora;
        }
    }
}
