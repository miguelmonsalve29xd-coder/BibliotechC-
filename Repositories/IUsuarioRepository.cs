using System.Collections.Generic;
using BibliotecaConsola.Models;

namespace BibliotecaConsola.Repositories
{
    public interface IUsuarioRepository
    {
        long Crear(Usuario usuario);

        IReadOnlyList<Usuario> ObtenerTodos();

        Usuario? ObtenerPorId(long id);

        bool Actualizar(Usuario usuario);

        bool Eliminar(long id);

        int TotalUsuarios();
    }
}