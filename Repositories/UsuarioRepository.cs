using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using BibliotecaConsola.Models;
using Bibliotech.Data;

namespace BibliotecaConsola.Repositories
{
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly Database _database;

        public UsuarioRepository(Database database)
        {
            _database = database;
        }

        // CREAR USUARIO
        public long Crear(Usuario usuario)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO usuarios
                    (documento, nombre, correo, telefono, activo)
                VALUES
                    ($documento, $nombre, $correo, $telefono, $activo)
                RETURNING id;
                """;

            command.Parameters.AddWithValue("$documento", usuario.Documento);
            command.Parameters.AddWithValue("$nombre", usuario.Nombre);
            command.Parameters.AddWithValue("$correo", usuario.Correo);
            command.Parameters.AddWithValue("$telefono", usuario.Telefono);
            command.Parameters.AddWithValue(
                "$activo", usuario.Activo ? 1 : 0);

            return Convert.ToInt64(command.ExecuteScalar());
        }

        // OBTENER TODOS LOS USUARIOS
        public IReadOnlyList<Usuario> ObtenerTodos()
        {
            List<Usuario> usuarios = new List<Usuario>();

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT id, documento, nombre,
                       correo, telefono, activo
                FROM usuarios;
                """;

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                usuarios.Add(MapearUsuario(reader));
            }

            return usuarios;
        }

        // OBTENER USUARIO POR ID
        public Usuario? ObtenerPorId(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT id, documento, nombre,
                       correo, telefono, activo
                FROM usuarios
                WHERE id = $id;
                """;

            command.Parameters.AddWithValue("$id", id);

            using var reader = command.ExecuteReader();

            if (reader.Read())
            {
                return MapearUsuario(reader);
            }

            return null;
        }

        // ACTUALIZAR USUARIO
        public bool Actualizar(Usuario usuario)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                UPDATE usuarios
                SET documento = $documento,
                    nombre = $nombre,
                    correo = $correo,
                    telefono = $telefono,
                    activo = $activo
                WHERE id = $id;
                """;

            command.Parameters.AddWithValue("$id", usuario.Id);
            command.Parameters.AddWithValue("$documento", usuario.Documento);
            command.Parameters.AddWithValue("$nombre", usuario.Nombre);
            command.Parameters.AddWithValue("$correo", usuario.Correo);
            command.Parameters.AddWithValue("$telefono", usuario.Telefono);
            command.Parameters.AddWithValue(
                "$activo", usuario.Activo ? 1 : 0);

            return command.ExecuteNonQuery() > 0;
        }

        // ELIMINAR USUARIO
        public bool Eliminar(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                DELETE FROM usuarios
                WHERE id = $id;
                """;

            command.Parameters.AddWithValue("$id", id);

            return command.ExecuteNonQuery() > 0;
        }

        // KPI: TOTAL DE USUARIOS
        public int TotalUsuarios()
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT COUNT(*) FROM usuarios;
                """;

            return Convert.ToInt32(command.ExecuteScalar());
        }

        // MAPEAR LOS DATOS DE SQLITE A UN OBJETO USUARIO
        private Usuario MapearUsuario(SqliteDataReader reader)
        {
            return new Usuario(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetInt32(5) == 1
            );
        }
    }
}