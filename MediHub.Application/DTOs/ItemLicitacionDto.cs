namespace MediHub.Application.DTOs
{
    public class ItemLicitacionDto
    {
        public int IdItemLicitacion { get; set; }
        public int IdLicitacion { get; set; }
        public string Descripcion { get; set; }
        public decimal Cantidad { get; set; }
        public string Unidad { get; set; }
        public int VidaUtilMinimaMeses { get; set; }
        public bool RequiereCadenaDeFrio { get; set; }
    }
}
