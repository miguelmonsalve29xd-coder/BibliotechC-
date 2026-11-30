using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using BibliotecaConsola.Models;
using Bibliotech.Data;

namespace BibliotecaConsola.Repositories
{
    public class LibroRepository : ILibroRepository
    {
        private readonly Database _database;

        public LibroRepository(Database database)
        {
            _database = database;
        }

        // CREAR LIBRO
        public long Crear(Libro libro)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO libros
                    (isbn, titulo, autor, anio, categoria, disponible)
                VALUES
                    ($isbn, $titulo, $autor, $anio, $categoria, $disponible)
                RETURNING id;
                """;

            command.Parameters.AddWithValue("$isbn", libro.ISBN);
            command.Parameters.AddWithValue("$titulo", libro.Titulo);
            command.Parameters.AddWithValue("$autor", libro.Autor);
            command.Parameters.AddWithValue("$anio", libro.Anio);
            command.Parameters.AddWithValue("$categoria", libro.Categoria);
            command.Parameters.AddWithValue(
                "$disponible", libro.Disponible ? 1 : 0);

            return Convert.ToInt64(command.ExecuteScalar());
        }

        // OBTENER TODOS LOS LIBROS
        public IReadOnlyList<Libro> ObtenerTodos()
        {
            List<Libro> libros = new List<Libro>();

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT id, isbn, titulo, autor, anio,
                       categoria, disponible
                FROM libros;
                """;

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                libros.Add(MapearLibro(reader));
            }

            return libros;
        }

        // OBTENER LIBRO POR ID
        public Libro? ObtenerPorId(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT id, isbn, titulo, autor, anio,
                       categoria, disponible
                FROM libros
                WHERE id = $id;
                """;

            command.Parameters.AddWithValue("$id", id);

            using var reader = command.ExecuteReader();

            if (reader.Read())
            {
                return MapearLibro(reader);
            }

            return null;
        }

        // ACTUALIZAR LIBRO
        public bool Actualizar(Libro libro)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                UPDATE libros
                SET isbn = $isbn,
                    titulo = $titulo,
                    autor = $autor,
                    anio = $anio,
                    categoria = $categoria,
                    disponible = $disponible
                WHERE id = $id;
                """;

            command.Parameters.AddWithValue("$id", libro.Id);
            command.Parameters.AddWithValue("$isbn", libro.ISBN);
            command.Parameters.AddWithValue("$titulo", libro.Titulo);
            command.Parameters.AddWithValue("$autor", libro.Autor);
            command.Parameters.AddWithValue("$anio", libro.Anio);
            command.Parameters.AddWithValue("$categoria", libro.Categoria);
            command.Parameters.AddWithValue(
                "$disponible", libro.Disponible ? 1 : 0);

            return command.ExecuteNonQuery() > 0;
        }

        // ELIMINAR LIBRO
        public bool Eliminar(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                DELETE FROM libros
                WHERE id = $id;
                """;

            command.Parameters.AddWithValue("$id", id);

            return command.ExecuteNonQuery() > 0;
        }

        // KPI: TOTAL DE LIBROS
        public int TotalLibros()
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT COUNT(*) FROM libros;
                """;

            return Convert.ToInt32(command.ExecuteScalar());
        }

        // MAPEAR LOS DATOS DE SQLITE A UN OBJETO LIBRO
        private Libro MapearLibro(SqliteDataReader reader)
        {
            return new Libro(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetInt32(4),
                reader.GetString(5),
                reader.GetInt32(6) == 1
            );
        }
    }
}