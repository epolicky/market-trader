using Npgsql;
using System.Collections.Generic;
using System.Data;
using Z.BulkOperations;

namespace MarketTrader.WorkerService.Helpers
{
    public static class PostgreSQLHelper
    {
        public static void BulkInsert<T>(List<T> list, string tableName)
        {
            DataTable dt = new DataTable("Temp");
            dt = DataTableHelper.ConvertToDataTable(list);

            using (var con = new NpgsqlConnection(SettingsHelper.PostgreSQLConSting))
            {
                con.Open();

                using (var bulkOperation = new BulkOperation(con))
                {
                    bulkOperation.DestinationTableName = tableName;
                    bulkOperation.BulkInsert(dt);
                }
            }
        }

        public static void BulkUpdate<T>(List<T> list, string tableName, string autoMapKeyname)
        {
            DataTable dt = DataTableHelper.ConvertToDataTable(list);

            using (var con = new NpgsqlConnection(SettingsHelper.PostgreSQLConSting))
            {
                con.Open();

                using (var bulkOperation = new BulkOperation(con))
                {
                    bulkOperation.DestinationTableName = tableName;
                    bulkOperation.AutoMapKeyName = autoMapKeyname;
                    bulkOperation.BulkUpdate(dt);
                }
            }
        }
    }
}