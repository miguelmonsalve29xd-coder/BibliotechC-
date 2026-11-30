using System;
using System.Collections.Generic;
using System.Linq;
using BibliotecaConsola.Models;
using BibliotecaConsola.Repositories;
using Microsoft.Data.Sqlite;

namespace BibliotecaConsola.Services
{
    public class UsuarioService
    {
        private readonly IUsuarioRepository _repositorio;

        public UsuarioService(IUsuarioRepository repositorio)
        {
            _repositorio = repositorio;
        }

        // Agregar usuario
       public void AgregarUsuario(Usuario usuario)
{
    ValidarUsuario(usuario);

    try
    {
        long id = _repositorio.Crear(usuario);

        usuario.Id = checked((int)id);
    }
    catch (SqliteException ex)
        when (ex.SqliteErrorCode == 19 &&
            ex.SqliteExtendedErrorCode == 2067)
    {
        throw new InvalidOperationException(
            "Ya existe un usuario registrado con ese documento.", ex);
    }
}

        // Obtener todos los usuarios
        public List<Usuario> ObtenerUsuarios()
        {
            return _repositorio.ObtenerTodos().ToList();
        }

        // Buscar por documento
        public Usuario? BuscarPorDocumento(string documento)
        {
            return _repositorio.ObtenerTodos()
                .FirstOrDefault(usuario =>
                    usuario.Documento == documento);
        }

        // Buscar por nombre
        public List<Usuario> BuscarPorNombre(string nombre)
        {
            return _repositorio.ObtenerTodos()
                .Where(usuario =>
                    usuario.Nombre.Contains(
                        nombre,
                        StringComparison.OrdinalIgnoreCase
                    )
                ).ToList();
        }

        // Actualizar usuario
        public bool ActualizarUsuario(Usuario usuario)
        {
            ValidarUsuario(usuario);

            return _repositorio.Actualizar(usuario);
        }

        // Eliminar usuario
        public bool EliminarUsuario(string documento)
        {
            Usuario? usuario = BuscarPorDocumento(documento);

            if (usuario != null)
            {
                return _repositorio.Eliminar(usuario.Id);
            }

            return false;
        }

        // Ordenar por nombre
        public List<Usuario> OrdenarPorNombre()
        {
            return _repositorio.ObtenerTodos()
                .OrderBy(usuario => usuario.Nombre)
                .ToList();
        }

        // KPI 1: Total de usuarios
        public int TotalUsuarios()
        {
            return _repositorio.TotalUsuarios();
        }

        // KPI 2: Usuarios activos
        public int UsuariosActivos()
        {
            return _repositorio.ObtenerTodos()
                .Count(usuario => usuario.Activo);
        }

        // KPI 3: Usuarios inactivos
        public int UsuariosInactivos()
        {
            return _repositorio.ObtenerTodos()
                .Count(usuario => !usuario.Activo);
        }

        // Validaciones de negocio
        private void ValidarUsuario(Usuario usuario)
        {
            if (string.IsNullOrWhiteSpace(usuario.Documento))
            {
                throw new ArgumentException(
                    "El documento no puede estar vacío.");
            }

            if (string.IsNullOrWhiteSpace(usuario.Nombre))
            {
                throw new ArgumentException(
                    "El nombre no puede estar vacío.");
            }

            if (string.IsNullOrWhiteSpace(usuario.Correo))
            {
                throw new ArgumentException(
                    "El correo no puede estar vacío.");
            }

            if (string.IsNullOrWhiteSpace(usuario.Telefono))
            {
                throw new ArgumentException(
                    "El teléfono no puede estar vacío.");
            }
        }
    }
}