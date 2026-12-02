using System;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using AutoMapper;
using MediHub.Application.Common;
using MediHub.Application.DTOs;
using MediHub.Application.Interfaces;
using MediHub.Web.Extensions;
using MediHub.Web.ViewModels;

namespace MediHub.Web.Controllers
{
    [Authorize(Roles = "Comprador")]
    [OutputCache(NoStore = true, Duration = 0, VaryByParam = "*")]
    public class LicitacionesController : Controller
    {
        private const int TamanoMaximoPdf = 5 * 1024 * 1024;
        private const string CarpetaTerminos = "~/App_Data/Terminos";

        private readonly ILicitacionService _servicio;
        private readonly IMapper _mapper;
        private readonly IPortalOfertasService _portal;

        public LicitacionesController(ILicitacionService servicio, IMapper mapper, IPortalOfertasService portal)
        {
            _servicio = servicio;
            _mapper = mapper;
            _portal = portal;
        }

        [HttpGet]
        public ActionResult Index()
        {
            return View(_servicio.ObtenerTodas());
        }

        [HttpGet]
        public ActionResult Crear()
        {
            return View(new LicitacionFormViewModel { FechaDeCierre = DateTime.Today.AddDays(15) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Crear(LicitacionFormViewModel formulario)
        {
            formulario.Items = formulario.Items?.Where(i => i != null).ToList()
                ?? new System.Collections.Generic.List<ItemLicitacionViewModel>();

            var errorPdf = ValidarPdf(formulario.ArchivoTerminos, obligatorio: false);
            if (errorPdf != null)
                ModelState.AddModelError("ArchivoTerminos", errorPdf);

            if (!ModelState.IsValid) return View(formulario);

            var rutaPdf = GuardarPdf(formulario.ArchivoTerminos);
            var dto = _mapper.Map<LicitacionDto>(formulario);
            dto.RutaTerminos = rutaPdf;

            var resultado = _servicio.Registrar(dto);
            if (!resultado.Exito)
            {
                EliminarArchivo(rutaPdf);
                if (resultado.TieneErroresDeValidacion)
                {
                    ModelState.AgregarErrores(resultado);
                    return View(formulario);
                }

                TempData.MostrarResultado(resultado);
                return View(formulario);
            }

            TempData.MostrarResultado(resultado);
            return RedirectToAction("Index");
        }

        [HttpGet]
        public ActionResult Detalle(int id)
        {
            var dto = _servicio.ObtenerPorId(id);
            if (dto == null) return HttpNotFound();
            return View(dto);
        }

        [HttpGet]
        public ActionResult DescargarTerminos(int id)
        {
            var dto = _servicio.ObtenerPorId(id);
            if (dto == null || string.IsNullOrWhiteSpace(dto.RutaTerminos)) return HttpNotFound();

            var rutaFisica = ResolverRutaFisica(dto.RutaTerminos);
            if (!System.IO.File.Exists(rutaFisica)) return HttpNotFound();

            return File(rutaFisica, "application/pdf", "terminos-licitacion-" + id + ".pdf");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SubirTerminos(int id, HttpPostedFileBase archivoTerminos)
        {
            var errorPdf = ValidarPdf(archivoTerminos, obligatorio: true);
            if (errorPdf != null)
            {
                TempData[ControllerExtensions.ClaveError] = errorPdf;
                return RedirectToAction("Detalle", new { id });
            }

            var actual = _servicio.ObtenerPorId(id);
            if (actual == null) return HttpNotFound();

            var rutaAnterior = actual.RutaTerminos;
            var nuevaRuta = GuardarPdf(archivoTerminos);
            var resultado = _servicio.ActualizarTerminos(id, nuevaRuta);

            if (resultado.Exito)
                EliminarArchivo(rutaAnterior);
            else
                EliminarArchivo(nuevaRuta);

            TempData.MostrarResultado(resultado);
            return RedirectToAction("Detalle", new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult AgregarItem(ItemLicitacionViewModel formulario)
        {
            if (!ModelState.IsValid)
            {
                TempData[ControllerExtensions.ClaveError] = PrimerErrorDeModelo();
                return RedirectToAction("Detalle", new { id = formulario.IdLicitacion });
            }

            var resultado = _servicio.AgregarItem(_mapper.Map<ItemLicitacionDto>(formulario));
            TempData.MostrarResultado(resultado);
            return RedirectToAction("Detalle", new { id = formulario.IdLicitacion });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult EditarItem(ItemLicitacionViewModel formulario)
        {
            if (!ModelState.IsValid)
            {
                TempData[ControllerExtensions.ClaveError] = PrimerErrorDeModelo();
                return RedirectToAction("Detalle", new { id = formulario.IdLicitacion });
            }

            var resultado = _servicio.ActualizarItem(_mapper.Map<ItemLicitacionDto>(formulario));
            TempData.MostrarResultado(resultado);
            return RedirectToAction("Detalle", new { id = formulario.IdLicitacion });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult EliminarItem(int idItem, int idLicitacion)
        {
            var resultado = _servicio.EliminarItem(idItem);
            TempData.MostrarResultado(resultado);
            return RedirectToAction("Detalle", new { id = idLicitacion });
        }

        [HttpGet]
        public ActionResult Ofertas(int id)
        {
            var comparacion = _portal.Comparar(id);
            if (comparacion == null) return HttpNotFound();
            return View(comparacion);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Sincronizar(int idOferta, int idLicitacion)
        {
            return MostrarResultado(_portal.Sincronizar(idLicitacion, idOferta), idLicitacion);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Adjudicar(int id, int idOferta)
        {
            var comprador = User.ObtenerIdNetUser();
            if (comprador == Guid.Empty) return new HttpStatusCodeResult(403);
            return MostrarResultado(_portal.Adjudicar(id, idOferta, comprador), id);
        }

        private ActionResult MostrarResultado(Resultado resultado, int id)
        {
            TempData.MostrarResultado(resultado);
            return RedirectToAction("Ofertas", new { id });
        }

        // Transiciones del ciclo de vida. El servicio delega en el estado actual de la licitación (patrón State),
        // que rechaza las transiciones no permitidas con un mensaje para el usuario. Adjudicar (arriba) también
        // pasa por el estado desde PortalOfertasService.
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Publicar(int id)
        {
            return MostrarResultado(_servicio.Publicar(id), id);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult IniciarEvaluacion(int id)
        {
            return MostrarResultado(_servicio.IniciarEvaluacion(id), id);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Cerrar(int id)
        {
            return MostrarResultado(_servicio.Cerrar(id), id);
        }

        private string ValidarPdf(HttpPostedFileBase archivo, bool obligatorio)
        {
            if (archivo == null || archivo.ContentLength == 0)
                return obligatorio ? "Debe seleccionar un archivo PDF." : null;

            if (archivo.ContentLength > TamanoMaximoPdf)
                return "El archivo PDF no debe superar 5 MB.";

            var extension = Path.GetExtension(archivo.FileName);
            if (!string.Equals(extension, ".pdf", StringComparison.OrdinalIgnoreCase))
                return "Solo se permiten archivos con extensión .pdf.";

            if (!string.Equals(archivo.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(archivo.ContentType, "application/x-pdf", StringComparison.OrdinalIgnoreCase))
                return "El tipo de archivo no corresponde a un PDF válido.";

            // Verifica la firma %PDF- al inicio del archivo.
            var cabecera = new byte[5];
            var leidos = archivo.InputStream.Read(cabecera, 0, cabecera.Length);
            archivo.InputStream.Position = 0;
            if (leidos < 5 || cabecera[0] != 0x25 || cabecera[1] != 0x50 || cabecera[2] != 0x44
                || cabecera[3] != 0x46 || cabecera[4] != 0x2D)
                return "El archivo seleccionado no tiene un formato PDF válido.";

            return null;
        }

        private string GuardarPdf(HttpPostedFileBase archivo)
        {
            if (archivo == null || archivo.ContentLength == 0) return null;

            var carpetaFisica = Server.MapPath(CarpetaTerminos);
            Directory.CreateDirectory(carpetaFisica);

            var nombre = Guid.NewGuid().ToString("N") + ".pdf";
            archivo.SaveAs(Path.Combine(carpetaFisica, nombre));
            return CarpetaTerminos + "/" + nombre;
        }

        private void EliminarArchivo(string rutaVirtual)
        {
            if (string.IsNullOrWhiteSpace(rutaVirtual)) return;

            var rutaFisica = ResolverRutaFisica(rutaVirtual);
            if (System.IO.File.Exists(rutaFisica))
                System.IO.File.Delete(rutaFisica);
        }

        private string ResolverRutaFisica(string ruta)
        {
            return Path.IsPathRooted(ruta) ? ruta : Server.MapPath(ruta);
        }

        private string PrimerErrorDeModelo()
        {
            return ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
                ?? "Revise los datos del ítem.";
        }
    }
}
