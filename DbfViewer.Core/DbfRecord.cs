namespace DbfViewer.Core;

public class DbfRecord
{
    public bool IsDeleted { get; set; }
    public Dictionary<string, string> Values { get; set; } = new();
}
