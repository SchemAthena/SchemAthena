namespace Schemathena.Components;

/// <summary>Échecs prévus par les règles du modèle (saisie, droits, connexion) : leur message s'affiche ; les autres sont des bogues, à laisser remonter.</summary>
public static class Expected
{
    public static bool Is(Exception e) => e is ArgumentException or InvalidOperationException or KeyNotFoundException or IOException;
}
