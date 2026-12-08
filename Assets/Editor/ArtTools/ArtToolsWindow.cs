using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Menu Shadow Warrior > Art Tools: chọn công cụ, điền ô, bấm Run. Code xử lý ở ArtJobs.cs.</summary>
public class ArtToolsWindow : EditorWindow
{
    class Field { public string label, value; public bool big; }
    class Tool
    {
        public string name, help; public bool old;
        public Field[] f;
        public Func<string[], string> run;
    }

    static Field F(string label, string def) { return new Field { label = label, value = def }; }
    static Field Big(string label) { return new Field { label = label, value = "", big = true }; }
    static int N(string s) { return int.Parse(s.Trim(), CultureInfo.InvariantCulture); }
    static double D(string s) { return double.Parse(s.Trim(), CultureInfo.InvariantCulture); }
    static bool B(string s) { return s.Trim().ToLowerInvariant() == "yes"; }

    static List<Tool> Make()
    {
        return new List<Tool>
        {
            new Tool { name = "Boss animations", help = "Rebuilds the five boss animation sets in Resources/Sheet.", f = new[] { F("Preview folder (empty = temp)", "") }, run = a => ArtJobs.BossSheets(a[0]) },
            new Tool { name = "Battle backgrounds", help = "Makes chapter_N_play.jpg from chapter_N.png.", f = new[] { F("Output folder (empty = game)", "") }, run = a => ArtJobs.BakePlay(a[0]) },
            new Tool { name = "Menu backgrounds", help = "Rebuilds the menu page backgrounds from Tools/FxArt/raw_v319.", f = new[] { F("Brightness", "0.8"), F("Dark edges", "0.45"), F("Only names matching (empty = all)", "") }, run = a => ArtJobs.MenuBackgrounds(D(a[0]), D(a[1]), a[2]) },
            new Tool { name = "Match effect colors", help = "Recolors all effect pictures to fit the game. Always starts from the saved originals.", f = new[] { F("Color strength", "0.55"), F("Mist", "0.08"), F("Only names matching (empty = all)", "") }, run = a => ArtJobs.HarmonizeFx(D(a[0]), D(a[1]), a[2]) },
            new Tool { name = "UI frames", help = "Rebuilds the steel and brass UI frames.", f = new[] { F("Only names matching (empty = all)", "") }, run = a => ArtJobs.UiKit(a[0]) },
            new Tool { name = "New: cut black background", help = "Cuts every effect picture in a folder and saves it to Resources/FxArt.", f = new[] { F("Folder with pictures", "Tools/FxArt/source") }, run = a => ArtJobs.CutFx(a[0]) },
            new Tool { name = "New: gear icons (2x2 sheet)", help = "Cuts one sheet into four gear icons. The list is in GearRoster.cs.", f = new[] { F("Sheet number", "0"), F("Picture (empty = saved sheet)", ""), F("Icon size", "320") }, run = a => ArtJobs.GearSheet(N(a[0]), a[1], N(a[2])) },
            new Tool { name = "New: spell icons", help = "One line per icon: picture | cell 0-3 | icon name | g or m | ult (optional)", f = new[] { Big("Icons"), F("Cell size", "300") }, run = a => ArtJobs.IconsFromShots(a[0], N(a[1])) },
            new Tool { name = "New: gear set icons (3x2 sheet)", help = "Names in order, separated by commas.", f = new[] { F("Picture", ""), F("Icon names", ""), F("Green background (yes / no)", "no"), F("Keep loose pieces (yes / no)", "no") }, run = a => ArtJobs.SetIcons(a[0], a[1], B(a[2]), B(a[3])) },
            new Tool { name = "New: spell effects", help = "Reads Tools/FxArt/raw_v319/<sheet>_0.jpg, _1.jpg and so on.", f = new[] { F("Sheet name", ""), F("Effect names (commas)", ""), F("Pink background (yes / no)", "no"), F("Names that keep loose pieces", ""), F("Height", "512") }, run = a => ArtJobs.SpellFx(a[0], a[1], B(a[2]), a[3], N(a[4])) },
            new Tool { name = "New: portraits", help = "One line per portrait: picture | cell 0-3 | name", f = new[] { Big("Portraits"), F("Cell size", "300"), F("Size", "520"), F("Edge", "4"), F("Glow", "12"), F("Smooth", "2") }, run = a => ArtJobs.PortraitsFromShots(a[0], N(a[1]), N(a[2]), N(a[3]), N(a[4]), N(a[5])) },
            new Tool { name = "New: UI pieces", help = "One line per piece: picture | cell 0-3 or -1 | name | g or m | fit or fill", f = new[] { Big("Pieces"), F("Cell size", "300"), F("Full width", "800"), F("Full height", "600") }, run = a => ArtJobs.UiFromShots(a[0], N(a[1]), N(a[2]), N(a[3])) },
            new Tool { name = "New: background from 4 tiles", help = "Four pictures, one per line: top left, top right, bottom left, bottom right.", f = new[] { Big("Tiles"), F("File name", "chapter_1.png"), F("X bias", "0.5"), F("Y bias", "0.5"), F("Tile width", "800"), F("Tile height", "533") }, run = a => ArtJobs.BackgroundFromTiles(a[0], a[1], D(a[2]), D(a[3]), N(a[4]), N(a[5])) },
            new Tool { name = "Fix: background seams", help = "Removes the thin line in the middle of backgrounds made from 4 tiles. Fixing chapter_N.png also remakes chapter_N_play.jpg.", f = new[] { F("Files in Resources/Backgrounds (commas)", "chapter_1.png, chapter_2.png, chapter_3.png, chapter_4.png, chapter_5.png, home_bg.jpg, bp_stage.jpg"), F("Strength to count as a seam", "1.5") }, run = a => ArtJobs.HealSeams(a[0], D(a[1])) },
            new Tool { name = "Fix: portrait holes", help = "Fills thin cracks inside portraits.", f = new[] { F("Portrait names (commas)", "hero_gloves"), F("Radius", "7"), F("Depth", "4") }, run = a => ArtJobs.FillPortraitHoles(a[0], N(a[1]), N(a[2])) },
            new Tool { name = "Fix: icon scraps", help = "Removes loose scraps. One picture path per line.", f = new[] { Big("Icons"), F("Remove purple tint (yes / no)", "no"), F("Keep pieces above", "0.12") }, run = a => ArtJobs.FixIcons(a[0], B(a[1]), D(a[2])) },
            new Tool { name = "Helper: white effect", help = "White picture on black -> white transparent picture. Mode: fill, wide, tall or trim.", f = new[] { F("Picture", ""), F("Save as", ""), F("Mode", "fill"), F("Size", "512"), F("Floor", "0.04"), F("Fill", "0.98") }, run = a => FxMono.Run(a[0], a[1], a[2].Trim(), N(a[3]), D(a[4]), D(a[5])) },
            new Tool { name = "Helper: split rows", help = "Splits stacked pieces on green into separate files.", f = new[] { F("Picture", ""), F("Output prefix", ""), F("Gap", "6"), F("Smallest height", "8") }, run = a => string.Join("\n", RowSplit.Run(a[0], a[1], N(a[2]), N(a[3]))) },
            new Tool { name = "Helper: stitch tiles", help = "Joins partial pictures into one. One picture per line.", f = new[] { Big("Tiles"), F("Grid size", "2"), F("Tile width", "800"), F("Tile height", "533"), F("Save as", "") }, run = a => ArtJobs.Stitch(a[0], N(a[1]), N(a[2]), N(a[3]), a[4]) },
            new Tool { name = "Old: dark menu backgrounds", old = true, help = "Old look. Overwrites the current menu backgrounds.", f = new[] { F("Brightness", "0.45") }, run = a => ArtJobs.OldTabs(D(a[0])) },
            new Tool { name = "Old: recolored legendary icons", old = true, help = "Old look. Overwrites the current legendary icons.", f = new Field[0], run = a => ArtJobs.OldLegendaryIcons() },
            new Tool { name = "Old: mixed combo icons", old = true, help = "Old look. Overwrites the current element and combo icons.", f = new Field[0], run = a => ArtJobs.OldComboIcons() },
        };
    }

    List<Tool> tools;
    int sel;
    string log = "";
    Vector2 scroll;

    [MenuItem("Shadow Warrior/Art Tools")]
    static void Open() { GetWindow<ArtToolsWindow>("Art Tools").minSize = new Vector2(460f, 420f); }

    void OnGUI()
    {
        if (tools == null) tools = Make();
        EditorGUI.BeginChangeCheck();
        sel = EditorGUILayout.Popup("Tool", Mathf.Clamp(sel, 0, tools.Count - 1), tools.Select(x => x.name).ToArray());
        if (EditorGUI.EndChangeCheck()) { log = ""; GUI.FocusControl(null); }
        Tool t = tools[sel];
        EditorGUILayout.HelpBox(t.help, t.old ? MessageType.Warning : MessageType.Info);
        float lw = EditorGUIUtility.labelWidth;
        EditorGUIUtility.labelWidth = 210f;
        foreach (Field f in t.f)
        {
            if (f.big) { EditorGUILayout.LabelField(f.label); f.value = EditorGUILayout.TextArea(f.value, GUILayout.MinHeight(70f)); }
            else f.value = EditorGUILayout.TextField(f.label, f.value);
        }
        EditorGUIUtility.labelWidth = lw;
        if (GUILayout.Button("Run", GUILayout.Height(30f))) Run(t);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        if (log.Length > 0) EditorGUILayout.HelpBox(log, MessageType.None);
        EditorGUILayout.EndScrollView();
    }

    void Run(Tool t)
    {
        string q = t.old ? "This OLD tool overwrites newer art and keeps no copy of it. Run it?" : "This changes pictures used by the game. Run it?";
        if (!EditorUtility.DisplayDialog(t.name, q, "Run", "Cancel")) return;
        try
        {
            EditorUtility.DisplayProgressBar("Art Tools", t.name, 0.5f);
            log = t.run(t.f.Select(x => x.value).ToArray());
        }
        catch (Exception e) { log = "Failed: " + e.Message; Debug.LogException(e); }
        finally
        {
            EditorUtility.ClearProgressBar();
            AssetDatabase.Refresh();
        }
    }
}
