using System.Collections.Generic;
using System.Linq;
using FluentValidation.Results;

namespace MediHub.Application.Common
{
    public class ErrorDeValidacion
    {
        public ErrorDeValidacion(string propiedad, string mensaje)
        {
            Propiedad = propiedad;
            Mensaje = mensaje;
        }

        public string Propiedad { get; }
        public string Mensaje { get; }
    }

    // Motivo de un resultado fallido. La capa web lo traduce a un código HTTP (400, 403, 404 o 409).
    public enum TipoDeFallo
    {
        Ninguno,
        General,
        Validacion,
        NoEncontrado,
        Prohibido,
        Conflicto
    }

    public class Resultado
    {
        protected Resultado(bool exito, string mensaje, IReadOnlyList<ErrorDeValidacion> errores, TipoDeFallo fallo)
        {
            Exito = exito;
            Mensaje = mensaje;
            Errores = errores;
            Fallo = fallo;
        }

        public bool Exito { get; }
        public string Mensaje { get; }
        public IReadOnlyList<ErrorDeValidacion> Errores { get; }
        public TipoDeFallo Fallo { get; }
        public bool TieneErroresDeValidacion => Errores.Count > 0;

        protected static readonly IReadOnlyList<ErrorDeValidacion> SinErrores = new List<ErrorDeValidacion>();

        public static Resultado Correcto(string mensaje)
        {
            return new Resultado(true, mensaje, SinErrores, TipoDeFallo.Ninguno);
        }

        public static Resultado Fallido(string mensaje)
        {
            return new Resultado(false, mensaje, SinErrores, TipoDeFallo.General);
        }

        public static Resultado NoEncontrado(string mensaje)
        {
            return new Resultado(false, mensaje, SinErrores, TipoDeFallo.NoEncontrado);
        }

        public static Resultado Prohibido(string mensaje)
        {
            return new Resultado(false, mensaje, SinErrores, TipoDeFallo.Prohibido);
        }

        public static Resultado Conflicto(string mensaje)
        {
            return new Resultado(false, mensaje, SinErrores, TipoDeFallo.Conflicto);
        }

        public static Resultado Invalido(ValidationResult validacion)
        {
            return new Resultado(false, "Revise los datos ingresados.", Convertir(validacion), TipoDeFallo.Validacion);
        }

        protected static IReadOnlyList<ErrorDeValidacion> Convertir(ValidationResult validacion)
        {
            return validacion.Errors
                .Select(e => new ErrorDeValidacion(e.PropertyName, e.ErrorMessage))
                .ToList();
        }
    }

    // Resultado que además devuelve un valor (por ejemplo, la orden creada o consultada).
    public class Resultado<T> : Resultado
    {
        private Resultado(bool exito, string mensaje, IReadOnlyList<ErrorDeValidacion> errores, TipoDeFallo fallo, T valor)
            : base(exito, mensaje, errores, fallo)
        {
            Valor = valor;
        }

        public T Valor { get; }

        public static Resultado<T> Correcto(T valor, string mensaje = null)
        {
            return new Resultado<T>(true, mensaje, SinErrores, TipoDeFallo.Ninguno, valor);
        }

        // Convierte un fallo sin valor en un Resultado<T> conservando su motivo y errores.
        public static Resultado<T> Desde(Resultado fallo)
        {
            return new Resultado<T>(false, fallo.Mensaje, fallo.Errores, fallo.Fallo, default(T));
        }
    }
}
