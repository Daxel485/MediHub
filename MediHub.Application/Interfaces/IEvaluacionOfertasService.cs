using MediHub.Application.Evaluacion;
using MediHub.Domain.Entities;

namespace MediHub.Application.Interfaces
{
    public interface IEvaluacionOfertasService
    {
        
        ResultadoEvaluacion Evaluar(Licitacion licitacion, TipoEvaluacion tipo);
    }

    public sealed class ResultadoEvaluacion
    {
        public ResultadoEvaluacion(string formula, int lineasEvaluadas, int lineasSinPuntaje)
        {
            Formula = formula;
            LineasEvaluadas = lineasEvaluadas;
            LineasSinPuntaje = lineasSinPuntaje;
        }

        public string Formula { get; }
        public int LineasEvaluadas { get; }
        public int LineasSinPuntaje { get; }

        public string Describir()
        {
            if (LineasEvaluadas == 0)
                return " No hay líneas de oferta por ítem para calcular puntajes.";

            var texto = " Se calcularon " + LineasEvaluadas + " puntajes con la fórmula «" + Formula + "».";
            if (LineasSinPuntaje > 0)
                texto += " " + LineasSinPuntaje + " línea(s) obtuvieron 0 por no cumplir los requisitos.";
            return texto;


        }


    }
}