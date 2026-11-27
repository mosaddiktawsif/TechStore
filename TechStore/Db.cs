using System;
using System.Data;
using MySqlConnector;

namespace TechStore
{
    
    internal static class Db
    {
               public const string ConnectionString =
            "Server=127.0.0.1;Port=3306;Database=techstore;User ID=root;Password=;";

        public static MySqlConnection Open()
        {
            var con = new MySqlConnection(ConnectionString);
            con.Open();
            return con;
        }

        public static DataTable Query(string sql, params MySqlParameter[] ps)
        {
            using (var con = Open())
            using (var cmd = new MySqlCommand(sql, con))
            {
                if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
                using (var reader = cmd.ExecuteReader())
                {
                    var dt = new DataTable();
                    dt.Load(reader);
                    return dt;
                }
            }
        }

        public static int Execute(string sql, params MySqlParameter[] ps)
        {
            using (var con = Open())
            using (var cmd = new MySqlCommand(sql, con))
            {
                if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
                return cmd.ExecuteNonQuery();
            }
        }

        public static object Scalar(string sql, params MySqlParameter[] ps)
        {
            using (var con = Open())
            using (var cmd = new MySqlCommand(sql, con))
            {
                if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
                return cmd.ExecuteScalar();
            }
        }

       
        public static void InTransaction(Action<MySqlConnection, MySqlTransaction> work)
        {
            using (var con = Open())
            using (var tx = con.BeginTransaction())
            {
                try
                {
                    work(con, tx);
                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }
    }
}
