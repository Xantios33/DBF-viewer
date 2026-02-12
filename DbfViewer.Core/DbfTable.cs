using System.Data;

namespace DbfViewer.Core;

public class DbfTable
{
    public DbfHeader Header { get; set; } = new();
    public List<DbfFieldDescriptor> Fields { get; set; } = new();
    public List<DbfRecord> Records { get; set; } = new();

    public DataTable ToDataTable()
    {
        var dt = new DataTable();

        foreach (var field in Fields)
        {
            dt.Columns.Add(field.Name, typeof(string));
        }

        foreach (var record in Records)
        {
            var row = dt.NewRow();
            foreach (var field in Fields)
            {
                row[field.Name] = record.Values.TryGetValue(field.Name, out var value) ? value : string.Empty;
            }
            dt.Rows.Add(row);
        }

        return dt;
    }
}
