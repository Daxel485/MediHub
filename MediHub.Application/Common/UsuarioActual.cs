using System;
using MediHub.Domain.Constants;

namespace MediHub.Application.Common
{
    // Quién hace la solicitud: la cuenta de Identity y su rol principal. La arma el controlador.
    public sealed class UsuarioActual
    {
        public UsuarioActual(Guid idNetUser, string rol)
        {
            IdNetUser = idNetUser;
            Rol = rol;
        }

        public Guid IdNetUser { get; }
        public string Rol { get; }

        public bool EsProveedor => Rol == Roles.Proveedor;
        public bool EsComprador => Rol == Roles.Comprador || Rol == Roles.Administrador;
    }
}
