using System;
using System.Collections.Generic;
using System.Data;
using System.Reflection;

namespace MarketTrader.Common.Helpers
{
    public static class DataTableHelper
    {
        public static DataTable ConvertToDataTable<T>(List<T> array)
        {
            var properties = typeof(T).GetProperties();

            var dt = CreateDataTable(properties);

            if (!(array.Count > 0))
                return dt;

            foreach (var o in array)
                FillData(properties, dt, o);

            return dt;
        }

        private static DataTable CreateDataTable(IEnumerable<PropertyInfo> properties)
        {
            var dt = new DataTable();
            foreach (var pi in properties)
            {
                var dc = new DataColumn();
                dc.ColumnName = pi.Name;
                dc.DataType = Nullable.GetUnderlyingType(pi.PropertyType) ?? pi.PropertyType;
                dt.Columns.Add(dc);
            }

            return dt;
        }

        private static void FillData<T>(IEnumerable<PropertyInfo> properties, DataTable dt, T o)
        {
            var dr = dt.NewRow();
            foreach (var pi in properties)
                dr[pi.Name] = pi.GetValue(o) ?? DBNull.Value;

            dt.Rows.Add(dr);
        }
    }
}