namespace DbfViewer.Core;

public class DbfFieldDescriptor
{
    public string Name { get; set; } = string.Empty;
    public char Type { get; set; }
    public byte Length { get; set; }
    public byte DecimalCount { get; set; }

    public string TypeDescription => Type switch
    {
        'C' => "Character",
        'N' => "Numeric",
        'F' => "Float",
        'D' => "Date",
        'L' => "Logical",
        'M' => "Memo",
        'I' => "Integer",
        'T' => "DateTime",
        'Y' => "Currency",
        _ => $"Unknown ({Type})"
    };
}
