using System.Collections.Generic;
using Farland.Core;
using Farland.Presentation;
using UnityEditor;
using UnityEngine;

// The full, uncropped map also shows lots which have no in-game button yet.
[CustomEditor(typeof(TownLayout))]
public sealed class TownLayoutPreview : Editor
{
    static readonly Color Open = new(.99f, .81f, .37f, 1);
    static readonly Color Vacant = new(.63f, .86f, 1, 1);
    bool preview = true;
    TownPeriod previewTime;
    int selected;
    int cursor;

    internal static (string text, bool warning) StockSummary(List<TownLayout.Offer> offers)
    {
        bool warning = false;
        string Describe(EquipmentSlot slot, string label)
        {
            int count = MarketCatalog.CountInSlot(offers, slot);
            string text = $"{label} {count}品";
            if (count is >= 6 and <= 12)
                return text;
            warning = true;
            return text + (count < 6 ? $"（あと{6 - count}品）" : $"（{count - 12}品超過）");
        }
        var summary = string.Join(
            "　",
            Describe(EquipmentSlot.Weapon, "武器"),
            Describe(EquipmentSlot.Armor, "防具"),
            Describe(EquipmentSlot.Accessory, "アクセサリ")
        );
        return (summary, warning);
    }

    static void DrawMarket(TownLayout map)
    {
        var catalog = MarketCatalog.Shared;
        if (!catalog)
            return;
        int index = System.Array.FindIndex(catalog.towns, item => item.town == map.name);
        if (index < 0)
        {
            EditorGUILayout.HelpBox(
                "ワールドマップに未登録です。登録後に支配国と座標を選び、街道をつないでください。",
                MessageType.Info
            );
            if (GUILayout.Button("ワールドマップと販売台帳に登録"))
            {
                Undo.RecordObject(catalog, "街の登録");
                ArrayUtility.Add(
                    ref catalog.towns,
                    new MarketCatalog.Market
                    {
                        town = map.name,
                        title = map.title,
                        description = map.subtitle,
                    }
                );
                EditorUtility.SetDirty(catalog);
            }
            return;
        }
        var row = catalog.towns[index];
        if (row.title != map.title && GUILayout.Button($"移動先の街名を「{map.title}」に更新"))
        {
            Undo.RecordObject(catalog, "移動先の表示名");
            row.title = map.title;
            EditorUtility.SetDirty(catalog);
        }
        var data = new SerializedObject(catalog);
        var market = data.FindProperty("towns").GetArrayElementAtIndex(index);
        EditorGUILayout.LabelField("ワールドマップと販売", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(
            market.FindPropertyRelative("owner"),
            new GUIContent("支配国（国庫）")
        );
        EditorGUILayout.PropertyField(
            market.FindPropertyRelative("location"),
            new GUIContent("街の位置（左上基準 0〜1）")
        );
        EditorGUILayout.PropertyField(
            market.FindPropertyRelative("landmark"),
            new GUIContent("街の絵柄")
        );
        EditorGUILayout.PropertyField(
            data.FindProperty("roads"),
            new GUIContent("全街道（双方向）"),
            true
        );
        EditorGUILayout.PropertyField(
            market.FindPropertyRelative("description"),
            new GUIContent("街名の下の短い説明")
        );
        EditorGUILayout.PropertyField(
            market.FindPropertyRelative("element"),
            new GUIContent("街の属性")
        );
        EditorGUILayout.PropertyField(
            market.FindPropertyRelative("specialties"),
            new GUIContent("得意な武器")
        );
        EditorGUILayout.PropertyField(
            market.FindPropertyRelative("exclusive"),
            new GUIContent("この街の限定品"),
            true
        );
        data.ApplyModifiedProperties();
        if (catalog.ValidationError() == null)
        {
            if (
                map.name != TownLayout.Start
                && catalog.Route(TownLayout.Start, map.name).Count == 0
            )
                EditorGUILayout.HelpBox(
                    "この街は旅立ちの街から到達できません。街道の両端を登録してください。",
                    MessageType.Warning
                );
            else
            {
                var neighbors = new List<string>();
                foreach (var other in catalog.towns)
                    if (catalog.Adjacent(map.name, other.town))
                        neighbors.Add(other.title);
                EditorGUILayout.HelpBox(
                    $"{row.owner.Name()}領　隣接する街　{string.Join("・", neighbors)}",
                    MessageType.Info
                );
            }
        }
        var shop = System.Array.Find(
            map.facilities,
            site => site.service == TownLayout.Service.Equipment
        );
        if (shop != null)
        {
            var (text, warning) = StockSummary(catalog.Stock(map, shop));
            EditorGUILayout.HelpBox(
                $"武具店の品数（共通品込み・各6〜12品）\n{text}",
                warning ? MessageType.Warning : MessageType.None
            );
        }
        if (GUILayout.Button($"共通品 {catalog.common.Length} 点と全街の販売台帳を開く"))
            Selection.activeObject = catalog;
        data.Dispose();
    }

    public override void OnInspectorGUI()
    {
        var map = (TownLayout)target;
        EditorGUILayout.LabelField("街 ID", map.name);
        using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            if (GUILayout.Button("この街を複製して新規作成"))
                TownAssets.Duplicate(map);
        using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            DrawMarket(map);
        string problem = map.ValidationError();
        if (problem != null)
            EditorGUILayout.HelpBox(problem, MessageType.Warning);
        preview = EditorGUILayout.Foldout(preview, "街の配置と仕草", true);
        if (preview && map.scenery)
        {
            previewTime = (TownPeriod)EditorGUILayout.EnumPopup("時間帯", previewTime);
            var background = map.SceneryAt(previewTime);
            var aspect = (float)map.scenery.width / map.scenery.height;
            var area = GUILayoutUtility.GetAspectRect(aspect, GUILayout.MaxHeight(620));
            float w = Mathf.Min(area.width, area.height * aspect);
            area = new Rect(area.center.x - w / 2, area.y, w, w / aspect);
            GUI.DrawTexture(area, background);

            var label = new GUIStyle(EditorStyles.miniBoldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
            };
            foreach (var site in map.facilities)
            {
                var rect = new Rect(
                    area.position + Vector2.Scale(site.area.position, area.size),
                    Vector2.Scale(site.area.size, area.size)
                );
                var tone = site.service == TownLayout.Service.Reserved ? Vacant : Open;
                Handles.DrawSolidRectangleWithOutline(rect, new Color(0, .04f, .07f, .31f), tone);
                label.normal.textColor = tone;
                GUI.Label(rect, site.caption, label);
            }

            for (int i = 0; i < map.residents.Length; i++)
            {
                var npc = map.residents[i];
                if (!npc.poses)
                    continue;
                Vector2 point = area.position + Vector2.Scale(npc.feet, area.size);
                float size = npc.height * area.height;
                var r = new Rect(point.x - size / 2, point.y - size, size, size);
                GUI.DrawTextureWithTexCoords(r, npc.poses, npc.FrameUV(i == selected ? cursor : 0));
                EditorGUI.DrawRect(new Rect(point.x - 4, point.y, 8, 2), Open);
            }
            EditorGUILayout.LabelField(
                "金色は営業中、水色は追加候補地です。",
                EditorStyles.miniLabel
            );
            if (map.residents.Length > 0)
            {
                selected = EditorGUILayout.Popup(
                    "住民",
                    Mathf.Clamp(selected, 0, map.residents.Length - 1),
                    System.Array.ConvertAll(map.residents, npc => npc.caption)
                );
                cursor = EditorGUILayout.IntSlider("ポーズ", cursor, 0, 8);
            }
        }
        DrawDefaultInspector();
    }
}
