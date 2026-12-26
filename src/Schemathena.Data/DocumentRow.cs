namespace Schemathena.Data;

public class DocumentRow
{
    public string Collection { get; set; } = "";
    public string KeyUpper { get; set; } = "";   // clé en majuscules : unicité identique sur toutes les bases
    public string Key { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime Updated { get; set; }
}
