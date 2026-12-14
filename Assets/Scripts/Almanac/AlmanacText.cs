using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The two things the Almanac shows that the project did not already have: a
/// short Filipino definition (Kahulugan) and an example sentence (Halimbawa)
/// for each word.
///
/// They live in Assets/Resources/Almanac/AlmanacText.txt, one tab-separated
/// row per word, rather than in code, so the Filipino teacher's corrections
/// are a text edit and not a rebuild. The fourth column says whether a row
/// has been validated; every row the group wrote starts as
/// "needs-validation". See Docs/Almanac.md.
///
/// A word with no row simply shows no definition - nothing is made up to fill
/// the gap.
/// </summary>
public static class AlmanacText
{
    public const string ResourcePath = "Almanac/AlmanacText";

    public class Row
    {
        public string word;
        public string kahulugan;
        public string halimbawa;
        public bool validated;
    }

    private static Dictionary<string, Row> rows;

    public static Row Find(string word)
    {
        if (string.IsNullOrWhiteSpace(word)) return null;
        Load();
        Row row;
        return rows.TryGetValue(word.Trim(), out row) ? row : null;
    }

    private static void Load()
    {
        if (rows != null) return;
        rows = new Dictionary<string, Row>(StringComparer.OrdinalIgnoreCase);

        TextAsset asset = Resources.Load<TextAsset>(ResourcePath);
        if (asset == null)
        {
            Debug.LogWarning("[SALINLAHI] No Almanac text at Resources/" + ResourcePath +
                             ". Words will show without a definition or example.");
            return;
        }

        foreach (string raw in asset.text.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length == 0 || line.StartsWith("#")) continue;
            string[] cells = line.Split('\t');
            if (cells.Length < 3 || string.IsNullOrWhiteSpace(cells[0])) continue;

            rows[cells[0].Trim()] = new Row
            {
                word = cells[0].Trim(),
                kahulugan = cells[1].Trim(),
                halimbawa = cells[2].Trim(),
                validated = cells.Length > 3 &&
                            string.Equals(cells[3].Trim(), "validated", StringComparison.OrdinalIgnoreCase),
            };
        }
    }
}
