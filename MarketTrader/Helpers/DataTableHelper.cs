using System;
using System.Collections.Generic;
using System.Data;
using System.Reflection;

namespace MarketTrader.WorkerService.Helpers
{
    public static class DataTableHelper
    {
        public static DataTable ConvertToDataTable<T>(List<T> array)
        {
            PropertyInfo[] properties = typeof(T).GetProperties();

            DataTable dt = CreateDataTable(properties);
            if (array.Count > 0)
            {
                foreach (object o in array)
                    FillData(properties, dt, o);
            }
            return dt;
        }

        public static DataTable CreateDataTable(PropertyInfo[] properties)
        {
            var dt = new DataTable();
            foreach (PropertyInfo pi in properties)
            {
                var dc = new DataColumn();
                dc.ColumnName = pi.Name;
                dc.DataType = Nullable.GetUnderlyingType(pi.PropertyType) ?? pi.PropertyType;
                dt.Columns.Add(dc);
            }
            return dt;
        }

        public static void FillData(PropertyInfo[] properties, DataTable dt, Object o)
        {
            DataRow dr = dt.NewRow();
            foreach (PropertyInfo pi in properties)
                dr[pi.Name] = pi.GetValue(o) ?? DBNull.Value;

            dt.Rows.Add(dr);
        }
    }
}