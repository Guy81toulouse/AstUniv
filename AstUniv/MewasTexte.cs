namespace AstUniv;

// Interprétation des 9 mewas de naissance — VERSION OPEN SOURCE (option A, 2026-12-30).
// Les textes d'interprétation précédemment intégrés (condensés en français d'après
// tibastro.be « Mewa information », Karma Deleg Tondrup / Dondrub Dorje, et
// Tibetan Buddhist Encyclopedia, tradition du Béryl Blanc / White Emerald) sont
// RETIRÉS de cette version en attendant une autorisation écrite des ayants droit
// (démarche en cours auprès de tibastro.be). L'original est conservé HORS du projet
// (sauvegarde de session backup-optionA-20261230) en vue d'une réintégration
// éventuelle. Les calculs du thème tibétain ne sont pas affectés : cette classe
// renvoie désormais un avis neutre, sans texte d'interprétation.
public static class MewasTexte
{
    public static List<string> Interpretation(int mewa)
    {
        var r = new List<string>();
        r.Add(string.Format(Textes.T("Mewa {0} — interprétation non incluse dans la version open source."), mewa));
        r.Add(Textes.T("Les textes d'interprétation sont retirés en attendant l'autorisation écrite"));
        r.Add(Textes.T("des ayants droit (démarche en cours). Les calculs restent disponibles."));
        return r;
    }
}
