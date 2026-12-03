using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MediHub.Application.Evaluacion
{

    public sealed class LineaParaEvaluar
    {
        public int IdOferta { get; set; }
        public decimal PrecioUnitario { get; set; }
        public int? PlazoEntregaDias { get; set; }

       
        public DateTime FechaEntrega { get; set; }
        public DateTime FechaVencimientoLote { get; set; }
    }
}