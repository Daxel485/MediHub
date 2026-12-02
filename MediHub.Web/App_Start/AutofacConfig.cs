using System.Web.Mvc;
using Autofac;
using Autofac.Integration.Mvc;
using AutoMapper;
using MediHub.Application;
using MediHub.Infrastructure;
using MediHub.Web.Mappings;

namespace MediHub.Web
{
    public static class AutofacConfig
    {
        // Registros por capa:
        // - InfrastructureModule: MediHubContext (uno por solicitud), repositorios (*Repository), reloj y correo.
        // - ApplicationModule: servicios (*Service), validadores de FluentValidation, fábricas de notificaciones
        //   y AutoMapper (una MapperConfiguration con todos los Profile registrados, más IMapper).
        // - Aquí: controladores, filtros y el perfil de la capa web.
        public static void Registrar()
        {
            var builder = new ContainerBuilder();

            builder.RegisterControllers(typeof(MvcApplication).Assembly);
            builder.RegisterFilterProvider();
            builder.RegisterModule<ApplicationModule>();
            builder.RegisterModule<InfrastructureModule>();
            builder.RegisterType<WebProfile>().As<Profile>().SingleInstance();

            var contenedor = builder.Build();

            // Falla al arrancar si algún mapeo deja miembros sin asignar, en lugar de fallar en una vista.
            contenedor.Resolve<MapperConfiguration>().AssertConfigurationIsValid();

            DependencyResolver.SetResolver(new AutofacDependencyResolver(contenedor));
        }
    }
}
