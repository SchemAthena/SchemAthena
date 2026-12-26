namespace Schemathena.Core;

/// <summary>Table liée par clé étrangère ; Referenced = référencée par les tables de départ, sinon elle les référence.</summary>
public record RelatedTable(TableDef Table, bool Referenced);
