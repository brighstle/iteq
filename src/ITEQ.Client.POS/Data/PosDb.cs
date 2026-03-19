using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using ITEQ.Client.POS.Models;

namespace ITEQ.Client.POS.Data
{
    public class PosDb
    {
        private readonly string _dbPath;
        public PosDb(string dbPath)
        {
            _dbPath = dbPath;
            if (!File.Exists(_dbPath))
                CreateSchema();
        }

        private void CreateSchema()
        {
            using var conn = new SqliteConnection($"Data Source={_dbPath}");
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS Sale (
                Id TEXT PRIMARY KEY,
                Date TEXT,
                Total REAL,
                Reference TEXT,
                Synced INTEGER
            );
            CREATE TABLE IF NOT EXISTS SaleItem (
                Id TEXT PRIMARY KEY,
                SaleId TEXT,
                ProductId TEXT,
                Quantity INTEGER,
                Price REAL
            );
            ";
            cmd.ExecuteNonQuery();
        }

        public async Task<Guid> AddSaleAsync(Sale sale)
        {
            using var conn = new SqliteConnection($"Data Source={_dbPath}");
            await conn.OpenAsync();
            using var tx = conn.BeginTransaction();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Sale (Id, Date, Total, Reference, Synced) VALUES ($id, $date, $total, $ref, $synced);";
            cmd.Parameters.AddWithValue("$id", sale.Id.ToString());
            cmd.Parameters.AddWithValue("$date", sale.Date.ToString("o"));
            cmd.Parameters.AddWithValue("$total", sale.Total);
            cmd.Parameters.AddWithValue("$ref", sale.Reference);
            cmd.Parameters.AddWithValue("$synced", sale.Synced ? 1 : 0);
            await cmd.ExecuteNonQueryAsync();
            foreach (var item in sale.Items)
            {
                var icmd = conn.CreateCommand();
                icmd.CommandText = "INSERT INTO SaleItem (Id, SaleId, ProductId, Quantity, Price) VALUES ($id, $sid, $pid, $qty, $price);";
                icmd.Parameters.AddWithValue("$id", item.Id.ToString());
                icmd.Parameters.AddWithValue("$sid", sale.Id.ToString());
                icmd.Parameters.AddWithValue("$pid", item.ProductId.ToString());
                icmd.Parameters.AddWithValue("$qty", item.Quantity);
                icmd.Parameters.AddWithValue("$price", item.Price);
                await icmd.ExecuteNonQueryAsync();
            }
            tx.Commit();
            return sale.Id;
        }

        public async Task<List<Sale>> GetUnsyncedSalesAsync()
        {
            var result = new List<Sale>();
            using var conn = new SqliteConnection($"Data Source={_dbPath}");
            await conn.OpenAsync();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM Sale WHERE Synced = 0;";
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var sale = new Sale
                {
                    Id = Guid.Parse(reader["Id"].ToString()),
                    Date = DateTime.Parse(reader["Date"].ToString()),
                    Total = Convert.ToDecimal(reader["Total"]),
                    Reference = reader["Reference"].ToString(),
                    Synced = Convert.ToInt32(reader["Synced"]) == 1
                };
                result.Add(sale);
            }
            return result;
        }
    }
}
