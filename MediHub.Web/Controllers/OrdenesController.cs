using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using AutoMapper;
using MediHub.Application.Common;
using MediHub.Application.DTOs;
using MediHub.Application.Interfaces;
using MediHub.Domain.Constants;
using MediHub.Web.Extensions;
using MediHub.Web.FormModels;
using MediHub.Web.ViewModels;

namespace MediHub.Web.Controllers
{
    // Órdenes de compra. Escrituras con PRG (POST → Redirect → GET) y el mensaje en TempData.
    // Códigos: 400 datos inválidos, 403 sin permiso, 404 no existe, 409 el estado no permite la acción.
    [Authorize(Roles = Roles.Administrador + "," + Roles.Comprador + "," + Roles.Proveedor)]
    [OutputCache(NoStore = true, Duration = 0, VaryByParam = "*")]
    public class OrdenesController : Controller
    {
        private readonly IOrdenService _servicio;
        private readonly IMapper _mapper;

        public OrdenesController(IOrdenService servicio, IMapper mapper)
        {
            _servicio = servicio;
            _mapper = mapper;
        }

        private UsuarioActual Usuario => new UsuarioActual(User.ObtenerIdNetUser(), User.ObtenerRol());

        [HttpGet]
        public ActionResult Index()
        {
            var resultado = _servicio.ObtenerTodas(Usuario);
            if (!resultado.Exito) return Fallo(resultado);
            return View(_mapper.Map<List<OrdenFilaViewModel>>(resultado.Valor));
        }

        [HttpGet]
        public ActionResult Detalle(int id)
        {
            var resultado = _servicio.ObtenerDetalle(id, Usuario);
            if (!resultado.Exito) return Fallo(resultado);
            return View(ConstruirDetalle(resultado.Valor));
        }

        [HttpGet]
        [Authorize(Roles = Roles.AdministradorOComprador)]
        public ActionResult Crear(int? idLicitacion)
        {
            return View(ConstruirCrear(new CrearOrdenFormModel { IdLicitacion = idLicitacion }));
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.AdministradorOComprador)]
        public ActionResult Crear([Bind(Prefix = "Formulario")] CrearOrdenFormModel formulario)
        {
            if (!ModelState.IsValid)
                return ConEstado(HttpStatusCode.BadRequest, View(ConstruirCrear(formulario)));

            var resultado = _servicio.Crear(_mapper.Map<CrearOrdenRequest>(formulario), Usuario);
            if (resultado.Exito)
            {
                TempData.MostrarResultado(resultado);
                return RedirectToAction("Detalle", new { id = resultado.Valor.IdOrden });
            }

            switch (resultado.Fallo)
            {
                case TipoDeFallo.Validacion:
                    AgregarErrores(resultado, "Formulario.");
                    return ConEstado(HttpStatusCode.BadRequest, View(ConstruirCrear(formulario)));
                case TipoDeFallo.NoEncontrado:
                case TipoDeFallo.Conflicto:
                    // La licitación dejó de estar disponible (ya tiene orden o no está adjudicada): se avisa en el formulario.
                    ModelState.AddModelError("Formulario.IdLicitacion", resultado.Mensaje);
                    return ConEstado(Codigo(resultado.Fallo), View(ConstruirCrear(formulario)));
                default:
                    return Fallo(resultado);
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult CambiarEstado(int id, [Bind(Prefix = "CambioEstado")] CambioEstadoOrdenFormModel formulario)
        {
            if (formulario?.Accion == null || !Enum.IsDefined(typeof(AccionOrden), formulario.Accion.Value))
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var request = _mapper.Map<CambiarEstadoOrdenRequest>(formulario);
            request.IdOrden = id;

            var resultado = ModelState.IsValid
                ? _servicio.CambiarEstado(request, Usuario)
                : null;
            if (resultado != null && resultado.Exito)
            {
                TempData.MostrarResultado(resultado);
                return RedirectToAction("Detalle", new { id });
            }
            if (resultado != null && (resultado.Fallo == TipoDeFallo.NoEncontrado || resultado.Fallo == TipoDeFallo.Prohibido))
                return Fallo(resultado);

            // 400 (validación) o 409 (el estado no lo permite): se vuelve a mostrar el detalle con el error.
            var detalle = _servicio.ObtenerDetalle(id, Usuario);
            if (!detalle.Exito) return Fallo(detalle);

            if (resultado == null)
            {
                var vista = ConstruirDetalle(detalle.Valor, formulario);
                return ConEstado(HttpStatusCode.BadRequest, View("Detalle", vista));
            }

            if (resultado.TieneErroresDeValidacion)
                AgregarErrores(resultado, "CambioEstado.");
            else
                ModelState.AddModelError(string.Empty, resultado.Mensaje);
            return ConEstado(Codigo(resultado.Fallo), View("Detalle", ConstruirDetalle(detalle.Valor, formulario)));
        }

        // Rastreo público por el código Guid que se comparte con el proveedor y el área solicitante.
        [HttpGet, AllowAnonymous]
        public ActionResult Rastreo([Bind(Prefix = "Formulario")] RastreoFormModel formulario)
        {
            var vista = new RastreoViewModel { Formulario = formulario ?? new RastreoFormModel() };
            if (string.IsNullOrWhiteSpace(vista.Formulario.Codigo)) return View(vista);

            vista.Buscado = true;
            if (!Guid.TryParse(vista.Formulario.Codigo.Trim(), out var codigo) || codigo == Guid.Empty)
            {
                ModelState.AddModelError("Formulario.Codigo", "El código de rastreo no tiene un formato válido.");
                return ConEstado(HttpStatusCode.BadRequest, View(vista));
            }

            var orden = _servicio.Rastrear(codigo);
            if (orden == null)
                return ConEstado(HttpStatusCode.NotFound, View(vista));

            vista.Resultado = _mapper.Map<OrdenRastreoViewModel>(orden);
            return View(vista);
        }

        private OrdenDetalleViewModel ConstruirDetalle(OrdenDto orden, CambioEstadoOrdenFormModel cambio = null)
        {
            var vista = _mapper.Map<OrdenDetalleViewModel>(orden);
            var usuario = Usuario;
            vista.MostrarConfirmar = orden.PuedeConfirmar && usuario.EsProveedor;
            vista.MostrarDespachar = orden.PuedeDespachar && usuario.EsProveedor;
            vista.MostrarEntregar = orden.PuedeEntregar && usuario.EsComprador;
            vista.MostrarCancelar = orden.PuedeCancelar && usuario.EsComprador;
            vista.CambioEstado = cambio ?? new CambioEstadoOrdenFormModel();
            return vista;
        }

        private CrearOrdenViewModel ConstruirCrear(CrearOrdenFormModel formulario)
        {
            var licitaciones = _servicio.ObtenerLicitacionesParaOrden();
            return new CrearOrdenViewModel
            {
                Formulario = formulario,
                Licitaciones = licitaciones.Select(l => new SelectListItem
                {
                    Value = l.IdLicitacion.ToString(),
                    Text = l.Titulo + " · " + l.NombreProveedor + " · ₡" + l.Monto.ToString("N2"),
                    Selected = l.IdLicitacion == formulario.IdLicitacion
                }).ToList()
            };
        }

        private void AgregarErrores(Resultado resultado, string prefijo)
        {
            foreach (var error in resultado.Errores)
                ModelState.AddModelError(prefijo + error.Propiedad, error.Mensaje);
        }

        private ActionResult ConEstado(HttpStatusCode codigo, ActionResult vista)
        {
            Response.StatusCode = (int)codigo;
            Response.TrySkipIisCustomErrors = true;
            return vista;
        }

        // Página de error con el código HTTP del fallo (403, 404, ...) y el mensaje del servicio.
        private ActionResult Fallo(Resultado resultado)
        {
            var codigo = Codigo(resultado.Fallo);
            return ConEstado(codigo, View("EstadoHttp", new EstadoHttpViewModel
            {
                Codigo = (int)codigo,
                Titulo = codigo == HttpStatusCode.NotFound ? "No encontrado"
                    : codigo == HttpStatusCode.Forbidden ? "Acceso denegado" : "No se pudo completar la solicitud",
                Mensaje = resultado.Mensaje
            }));
        }

        private static HttpStatusCode Codigo(TipoDeFallo fallo)
        {
            switch (fallo)
            {
                case TipoDeFallo.Validacion: return HttpStatusCode.BadRequest;
                case TipoDeFallo.NoEncontrado: return HttpStatusCode.NotFound;
                case TipoDeFallo.Prohibido: return HttpStatusCode.Forbidden;
                case TipoDeFallo.Conflicto: return HttpStatusCode.Conflict;
                default: return HttpStatusCode.InternalServerError;
            }
        }
    }
}
