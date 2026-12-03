using System.Collections.Generic;
using Autofac;
using AutoMapper;
using FluentValidation;
using MediHub.Application.Evaluacion;
using MediHub.Application.Mappings;
using MediHub.Application.Notificaciones;

namespace MediHub.Application
{
   
    public class ApplicationModule : Module
    {
        protected override void Load(ContainerBuilder builder)
        {
            builder.RegisterType<Services.TerminosLicitacionBase>()
                .As<Interfaces.ITerminosLicitacion>()
                .PreserveExistingDefaults()
                .SingleInstance();

            var ensamblado = ThisAssembly;

            builder.RegisterAssemblyTypes(ensamblado)
                .Where(t => t.Name.EndsWith("Service"))
                .AsImplementedInterfaces()
                .InstancePerRequest();

            
            builder.RegisterAssemblyTypes(ensamblado)
                .AssignableTo<CreadorDeNotificacion>()
                .As<CreadorDeNotificacion>()
                .InstancePerDependency();
            builder.RegisterType<NotificadorLicitacion>().AsSelf().InstancePerDependency();

            builder.RegisterAssemblyTypes(ensamblado)
                .AssignableTo<IEstrategiaEvaluacion>()
                .Where(t => !t.IsAbstract)
                .As<IEstrategiaEvaluacion>()
                .SingleInstance();

            builder.RegisterAssemblyTypes(ensamblado)
                .AsClosedTypesOf(typeof(IValidator<>))
                .SingleInstance();


            builder.RegisterType<ApplicationProfile>().As<Profile>().SingleInstance();
            builder.Register(c =>
            {
                var perfiles = c.Resolve<IEnumerable<Profile>>();
                return new MapperConfiguration(cfg =>
                {
                    foreach (var perfil in perfiles)
                        cfg.AddProfile(perfil);
                });
            })
                .AsSelf()
                .SingleInstance();

            builder.Register(c => c.Resolve<MapperConfiguration>().CreateMapper())
                .As<IMapper>()
                .SingleInstance();


        }
    }
}