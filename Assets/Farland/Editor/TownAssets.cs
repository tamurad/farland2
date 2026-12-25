using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Farland.Presentation;
using UnityEditor;
using UnityEngine;

internal static class TownAssets
{
    public const string Folder = "Assets/Farland/Presentation/Resources/Towns";

    // Inspect paths only: opening the start-town selector must not load the other maps.
    public static string[] Ids() =>
        AssetDatabase
            .FindAssets("t:TownLayout", new[] { Folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => Path.GetDirectoryName(path)?.Replace('\\', '/') == Folder)
            .Select(path => Path.GetFileNameWithoutExtension(path))
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

    [MenuItem("Farland/ハーレナから新しい街を作成")]
    static void FromTemplate() => Duplicate(TownLayout.Load(TownLayout.Start));

    [MenuItem("Farland/住民の重複を確認")]
    static void VerifyResidents()
    {
        string problem = ResidentConflict(out int count);
        if (problem == null)
            Debug.Log($"全街の住民 {count} 人に重複はありません。");
        else
            Debug.LogError(problem);
    }

    // Shopkeepers can work in the shop and stand in the same square. They cannot live in another town.
    // Resolve other maps only for this editor check. The game loads just the current town.
    public static string ResidentConflict(out int count)
    {
        count = 0;
        var seen = new Dictionary<string, string>();
        foreach (string id in Ids())
        {
            var map = TownLayout.Load(id);
            string owner = map.title;
            string Check(string key)
            {
                if (seen.TryGetValue(key, out var other) && other != id)
                    return $"「{owner}」と「{TownLayout.Load(other).title}」で住民が重複しています。{key}";
                seen[key] = id;
                return null;
            }
            foreach (var person in map.residents)
            {
                count++;
                if (string.IsNullOrWhiteSpace(person.caption) || !person.portrait || !person.poses)
                    return $"「{owner}」の住民の名前と画像を確認してください。";
                string error =
                    Check(person.caption.Trim())
                    ?? Check(AssetDatabase.GetAssetPath(person.portrait))
                    ?? Check(AssetDatabase.GetAssetPath(person.poses));
                if (error != null)
                    return error;
            }
            foreach (var shop in map.facilities)
                if (shop.keeper && Check(AssetDatabase.GetAssetPath(shop.keeper)) is string error)
                    return error;
        }
        return null;
    }

    public static void Duplicate(TownLayout source)
    {
        string path = EditorUtility.SaveFilePanelInProject(
            "新しい街のIDをファイル名に指定",
            "NewTown",
            "asset",
            "Towns フォルダー直下に保存してください。",
            Folder
        );
        if (string.IsNullOrEmpty(path))
            return;
        var copy = CreateCopy(source, path);
        if (!copy)
        {
            EditorUtility.DisplayDialog(
                "保存先の確認",
                $"既存ファイルを避けて {Folder} 直下に保存してください。",
                "閉じる"
            );
            return;
        }
        Selection.activeObject = copy;
        EditorGUIUtility.PingObject(copy);
    }

    internal static TownLayout CreateCopy(TownLayout source, string path)
    {
        if (
            !source
            || Path.GetDirectoryName(path)?.Replace('\\', '/') != Folder
            || Path.GetExtension(path) != ".asset"
            || File.Exists(path)
        )
            return null;
        string id = Path.GetFileNameWithoutExtension(path);
        if (
            string.IsNullOrWhiteSpace(id)
            || Array.Exists(
                Ids(),
                current => string.Equals(current, id, StringComparison.OrdinalIgnoreCase)
            )
        )
            return null;
        var copy = UnityEngine.Object.Instantiate(source);
        copy.name = copy.title = id;
        // Duplicate the layout without transplanting the original townspeople and their stories.
        copy.residents = Array.Empty<TownLayout.Resident>();
        copy.guide = new TownLayout.TownGuide();
        foreach (var site in copy.facilities)
        {
            site.keeper = null;
            site.greeting = "";
            site.greetings = default;
        }
        AssetDatabase.CreateAsset(copy, path);
        return copy;
    }
}

[CustomPropertyDrawer(typeof(TownIdAttribute))]
public sealed class TownIdDrawer : PropertyDrawer
{
    static string[] ids;

    static TownIdDrawer() => EditorApplication.projectChanged += () => ids = null;

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        ids ??= new[] { "" }.Concat(TownAssets.Ids()).ToArray();
        var current = Array.IndexOf(ids, property.stringValue);
        var names = (string[])ids.Clone();
        names[0] = current < 0 ? "未登録 " + property.stringValue : "未選択";
        EditorGUI.BeginProperty(position, label, property);
        EditorGUI.BeginChangeCheck();
        int choice = EditorGUI.Popup(position, label.text, Mathf.Max(0, current), names);
        if (EditorGUI.EndChangeCheck())
            property.stringValue = ids[choice];
        EditorGUI.EndProperty();
    }
}
