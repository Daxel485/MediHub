using AutoMapper;
using MediHub.Application.Mappings;
using Xunit;

namespace MediHub.Tests.Application
{
    public class MapeosTests
    {
        // La aplicación valida al arrancar los perfiles de todas las capas; aquí se valida el de aplicación.
        [Fact]
        public void ApplicationProfile_EsValido()
        {
            new MapperConfiguration(cfg => cfg.AddProfile<ApplicationProfile>()).AssertConfigurationIsValid();
        }
    }
}
