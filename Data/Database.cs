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
    }
}