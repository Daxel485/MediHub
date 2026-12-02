namespace MediHub.Domain.Enums
{
    // Estados de una orden de compra. Se persiste como entero.
    public enum EstadoOrden
    {
        Emitida = 1,
        Confirmada = 2,
        EnTransito = 3,
        Entregada = 4,
        Cancelada = 5
    }
}
