using Farland.Core;
using Farland.Presentation;
using UnityEditor;
using UnityEngine;
using Pose = Farland.Presentation.Pose;

[CustomEditor(typeof(CharacterDefinition))]
public sealed class CharacterPreview : Editor
{
    PreviewRenderUtility preview;
    Material material;
    Pose pose;
    WeaponKind weapon;

    void OnEnable() => weapon = ((CharacterDefinition)target).defaultWeapon;

    void OnDisable()
    {
        preview?.Cleanup();
        preview = null;
        if (material)
            DestroyImmediate(material);
    }

    public override void OnInspectorGUI()
    {
        var data = (CharacterDefinition)target;
        pose = (Pose)EditorGUILayout.EnumPopup("Preview Pose", pose);
        weapon = (WeaponKind)EditorGUILayout.EnumPopup("Preview Weapon", weapon);
        if (!data.Valid())
            EditorGUILayout.HelpBox(
                "画像、13ポーズの座標、倍率、鍔と先端の位置を確認してください。",
                MessageType.Warning
            );
        else
        {
            Rect rect = GUILayoutUtility.GetRect(100, 280, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
                DrawFrame(rect, data);
        }
        DrawDefaultInspector();
    }

    void DrawFrame(Rect rect, CharacterDefinition data)
    {
        preview ??= new PreviewRenderUtility();
        if (!material)
            material = Knight.CreateMaterial();
        material.SetFloat("_Baked", data.bakedSword ? 1 : 0);
        material.mainTexture = pose >= Pose.Ready0 ? data.idle : data.actions;
        material.SetFloat("_Weapon", (float)weapon);
        var mesh = Knight.Slice(
            data.frames[(int)pose],
            (Texture2D)material.mainTexture,
            data.proportions
        );
        var camera = preview.camera;
        camera.orthographic = true;
        camera.orthographicSize = Mathf.Max(1.1f, 1.55f * rect.height / rect.width);
        camera.transform.position = new Vector3(.24f, .9f, -5);
        camera.clearFlags = CameraClearFlags.Color;
        camera.backgroundColor = new Color(.19f, .21f, .26f);
        preview.BeginPreview(rect, GUIStyle.none);
        preview.DrawMesh(mesh, Matrix4x4.identity, material, 0);
        preview.Render();
        GUI.DrawTexture(rect, preview.EndPreview());
        DestroyImmediate(mesh);
    }
}
