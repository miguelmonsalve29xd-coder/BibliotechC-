
using Microsoft.Data.Sqlite;
using System;
using System.IO;

namespace Bibliotech.Data
{
    public class Database
    {
        private readonly string _connectionString;

        public Database()
        {
            string directorio = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "Bibliotech"
            );

            Directory.CreateDirectory(directorio);

            string rutaDatabase = Path.Combine(
                directorio, "biblioteca.db"
            );

            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = rutaDatabase,
                Mode = SqliteOpenMode.ReadWriteCreate,
                ForeignKeys = true
            };

            _connectionString = builder.ToString();
        }

        public SqliteConnection GetConnection()
        {
            var connection = new SqliteConnection(_connectionString);

            try
            {
                connection.Open();
                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        public void Initialize()
        {
            using var connection = GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                CREATE TABLE IF NOT EXISTS libros (
                    id INTEGER PRIMARY KEY,
                    isbn TEXT NOT NULL UNIQUE
                        CHECK(length(trim(isbn)) > 0),
                    titulo TEXT NOT NULL
                        CHECK(length(trim(titulo)) > 0),
                    autor TEXT NOT NULL
                        CHECK(length(trim(autor)) > 0),
                    anio INTEGER NOT NULL
                        CHECK(anio > 0),
                    categoria TEXT NOT NULL,
                    disponible INTEGER NOT NULL DEFAULT 1
                        CHECK(disponible IN (0, 1))
                ) STRICT;

                CREATE TABLE IF NOT EXISTS usuarios (
                    id INTEGER PRIMARY KEY,
                    documento TEXT NOT NULL UNIQUE
                        CHECK(length(trim(documento)) > 0),
                    nombre TEXT NOT NULL
                        CHECK(length(trim(nombre)) > 0),
                    correo TEXT NOT NULL,
                    telefono TEXT NOT NULL,
                    activo INTEGER NOT NULL DEFAULT 1
                        CHECK(activo IN (0, 1))
                ) STRICT;

                CREATE TABLE IF NOT EXISTS prestamos (
                    id INTEGER PRIMARY KEY,
                    libro_id INTEGER NOT NULL,
                    usuario_id INTEGER NOT NULL,
                    fecha_prestamo TEXT NOT NULL,
                    fecha_limite TEXT NOT NULL,
                    fecha_devolucion TEXT,
                    estado TEXT NOT NULL DEFAULT 'Activo'
                        CHECK(estado IN (
                            'Activo', 'Vencido', 'Devuelto'
                        )),

                    FOREIGN KEY (libro_id)
                        REFERENCES libros(id),

                    FOREIGN KEY (usuario_id)
                        REFERENCES usuarios(id)
                ) STRICT;
                """;

            command.ExecuteNonQuery();
        }
    }
}