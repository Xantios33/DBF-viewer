using System.Text;

namespace DbfViewer.Core;

public class DbfHeader
{
    public byte Version { get; set; }
    public DateTime LastModified { get; set; }
    public int RecordCount { get; set; }
    public short HeaderSize { get; set; }
    public short RecordSize { get; set; }
    public byte LanguageDriver { get; set; }
    public Encoding Encoding { get; set; } = Encoding.Default;

    public string VersionDescription => Version switch
    {
        0x02 => "FoxBASE",
        0x03 => "dBASE III",
        0x04 => "dBASE IV",
        0x05 => "dBASE 5",
        0x30 => "Visual FoxPro",
        0x31 => "Visual FoxPro (autoincrement)",
        0x83 => "dBASE III avec memo",
        0x8B => "dBASE IV avec memo",
        0xF5 => "FoxPro avec memo",
        _ => $"Inconnu (0x{Version:X2})"
    };
}
