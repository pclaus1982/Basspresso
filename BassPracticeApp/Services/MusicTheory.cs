using System.Text.Json;

namespace BassPracticeApp.Services;

/// <summary>
/// Pitch-class math for a 5-string bass tuned B-E-A-D-G (low to high). Used to validate what the
/// user taps on the interactive fretboard against a curated exercise's target (a note, a scale,
/// or a chord) - the exercises themselves are always authored content, this only computes which
/// positions satisfy them.
/// </summary>
public static class MusicTheory
{
    private static readonly string[] Chromatic = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };

    private static readonly Dictionary<string, int> NoteToIndex = BuildNoteToIndex();

    /// <summary>Open string pitch classes, low to high: B, E, A, D, G.</summary>
    public static readonly string[] OpenStrings = { "B", "E", "A", "D", "G" };

    private static Dictionary<string, int> BuildNoteToIndex()
    {
        var map = new Dictionary<string, int>();
        for (int i = 0; i < Chromatic.Length; i++)
            map[Chromatic[i]] = i;

        // Flat aliases so seed content can use either spelling.
        map["Db"] = map["C#"]; map["Eb"] = map["D#"]; map["Gb"] = map["F#"];
        map["Ab"] = map["G#"]; map["Bb"] = map["A#"];
        return map;
    }

    public static string NoteAt(string openStringNote, int fret)
    {
        var openIndex = NoteToIndex[openStringNote];
        return Chromatic[(openIndex + fret) % 12];
    }

    public static bool IsSameNote(string a, string b) =>
        NoteToIndex.TryGetValue(a, out var ai) && NoteToIndex.TryGetValue(b, out var bi) && ai == bi;

    /// <summary>All (string, fret) positions within range whose pitch class matches targetNote.
    /// stringIndex is 0=B .. 4=G.</summary>
    public static List<(int stringIndex, int fret)> FindAllPositions(string targetNote, int stringCount, int fretMin, int fretMax)
    {
        var results = new List<(int, int)>();
        for (int s = 0; s < stringCount && s < OpenStrings.Length; s++)
        {
            for (int fret = fretMin; fret <= fretMax; fret++)
            {
                if (IsSameNote(NoteAt(OpenStrings[s], fret), targetNote))
                    results.Add((s, fret));
            }
        }
        return results;
    }

    private static readonly Dictionary<string, int[]> ScaleIntervals = new()
    {
        ["major"] = new[] { 0, 2, 4, 5, 7, 9, 11 },
        ["naturalMinor"] = new[] { 0, 2, 3, 5, 7, 8, 10 },
        ["majorPentatonic"] = new[] { 0, 2, 4, 7, 9 },
        ["minorPentatonic"] = new[] { 0, 3, 5, 7, 10 },
        ["dorian"] = new[] { 0, 2, 3, 5, 7, 9, 10 },
        ["mixolydian"] = new[] { 0, 2, 4, 5, 7, 9, 10 },
    };

    private static readonly Dictionary<string, int[]> ChordIntervals = new()
    {
        ["major"] = new[] { 0, 4, 7 },
        ["minor"] = new[] { 0, 3, 7 },
        ["dominant7"] = new[] { 0, 4, 7, 10 },
        ["minor7"] = new[] { 0, 3, 7, 10 },
        ["major7"] = new[] { 0, 4, 7, 11 },
    };

    public static List<string> NotesInScale(string rootNote, string scaleType)
    {
        var rootIndex = NoteToIndex[rootNote];
        return ScaleIntervals[scaleType].Select(i => Chromatic[(rootIndex + i) % 12]).ToList();
    }

    public static List<string> NotesInChord(string rootNote, string chordType)
    {
        var rootIndex = NoteToIndex[rootNote];
        return ChordIntervals[chordType].Select(i => Chromatic[(rootIndex + i) % 12]).ToList();
    }

    /// <summary>Positions for a scale/chord note set within a reasonable playable span
    /// (startFret to startFret+spanFrets) across all strings - a simple one-position-box layout,
    /// not a full multi-position fingering. 5 frets of span (not 4) because on a 5-string bass
    /// tuned in fourths, some shapes - pentatonics especially - need the extra fret to be
    /// physically complete; 4 was cutting the last note off the diagram.</summary>
    public static List<(int stringIndex, int fret)> FindPositionsForNoteSet(List<string> notes, int stringCount, int startFret, int spanFrets = 5)
    {
        var results = new List<(int, int)>();
        int fretMax = startFret + spanFrets;
        for (int s = 0; s < stringCount && s < OpenStrings.Length; s++)
        {
            for (int fret = startFret; fret <= fretMax; fret++)
            {
                var note = NoteAt(OpenStrings[s], fret);
                if (notes.Any(n => IsSameNote(n, note)))
                    results.Add((s, fret));
            }
        }
        return results;
    }

    /// <summary>Parses a FretboardInteractive Exercise.PatternDataJson into the string count,
    /// fret display range, and the set of correct (stringIndex, fret) positions. Shared by the
    /// exercise runner and the challenge runner so both validate identically.</summary>
    public static (int stringCount, int fretMin, int fretMax, List<(int, int)> targets) ParseFretboardPattern(string patternJson)
    {
        using var doc = JsonDocument.Parse(patternJson);
        var root = doc.RootElement;
        int stringCount = root.TryGetProperty("stringCount", out var scEl) ? scEl.GetInt32() : 5;

        if (root.TryGetProperty("targetNote", out var targetNoteEl))
        {
            var targetNote = targetNoteEl.GetString()!;
            int fretMin = root.TryGetProperty("fretRangeMin", out var minEl) ? minEl.GetInt32() : 0;
            int fretMax = root.TryGetProperty("fretRangeMax", out var maxEl) ? maxEl.GetInt32() : 8;
            var targets = FindAllPositions(targetNote, stringCount, fretMin, fretMax);
            return (stringCount, fretMin, fretMax, targets);
        }

        if (root.TryGetProperty("scaleType", out var scaleTypeEl))
        {
            var rootNote = root.GetProperty("rootNote").GetString()!;
            int startFret = root.TryGetProperty("startFret", out var sfEl) ? sfEl.GetInt32() : 0;
            var notes = NotesInScale(rootNote, scaleTypeEl.GetString()!);
            var targets = FindPositionsForNoteSet(notes, stringCount, startFret, 5);
            return (stringCount, startFret, startFret + 5, targets);
        }

        if (root.TryGetProperty("chordType", out var chordTypeEl))
        {
            var rootNote = root.GetProperty("rootNote").GetString()!;
            int startFret = root.TryGetProperty("startFret", out var sfEl) ? sfEl.GetInt32() : 0;
            var notes = NotesInChord(rootNote, chordTypeEl.GetString()!);
            var targets = FindPositionsForNoteSet(notes, stringCount, startFret, 5);
            return (stringCount, startFret, startFret + 5, targets);
        }

        return (stringCount, 0, 8, new List<(int, int)>());
    }
}
