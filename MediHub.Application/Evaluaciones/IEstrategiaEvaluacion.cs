using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;



namespace MediHub.Application.Evaluacion
{
    
    public interface IEstrategiaEvaluacion
    {
        TipoEvaluacion Tipo { get; }
        string Nombre { get; }

        
        IReadOnlyList<decimal> Calcular(IReadOnlyList<LineaParaEvaluar> lineas, int vidaUtilMinimaMeses);
    }
}
