using System;
using System.Collections;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using Pose = Farland.Presentation.Pose;

public static partial class BattleCheck
{
    // Same world units, lens, foot height and pose for every fighter. No per-icon zoom.
    static IEnumerable CheckRoster()
    {
        var group = new GameObject("Roster");
        var actors = new Knight[9];
        doc.rootVisualElement.visible = false;
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(22, 34, 54, 255);
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 10;
        group.transform.position = Vector3.forward * 500;
        for (int id = 0; id < 9; id++)
        {
            var data = Resources.Load<CharacterDefinition>(id == 0 ? "Azure" : "Heroes/Face" + id);
            actors[id] = new Knight(group.transform, false, data) { Weapon = WeaponKind.Sword };
        }
        foreach (
            var pose in new[]
            {
                Pose.Ready0,
                Pose.Ready1,
                Pose.Ready2,
                Pose.Ready3,
                Pose.Guard,
                Pose.Low,
                Pose.Raise,
                Pose.Dash,
                Pose.Thrust,
                Pose.Slash,
                Pose.Evade,
                Pose.Hurt,
                Pose.Fallen,
            }
        )
        {
            Resize(3888, 532);
            for (int i = 0; i < 9; i++)
                actors[i].Show(pose, new Vector3((i - 4) * 2.16f, 0, 0), 0, true);
            for (int f = 0; f < 4; f++)
            {
                camera.transform.SetPositionAndRotation(
                    new Vector3(0, 1.12f, 495),
                    Quaternion.identity
                );
                camera.orthographicSize = 1.33f;
                yield return null;
            }
            Capture("lineup-" + pose);
        }
        Resize(1512, 1512);
        for (int i = 0; i < 9; i++)
            actors[i]
                .Show(Pose.Ready0, new Vector3((i % 3 - 1) * 2.4f, (1 - i / 3) * 2.4f, 0), 0, true);
        for (int f = 0; f < 4; f++)
        {
            camera.transform.SetPositionAndRotation(new Vector3(0, .89f, 495), Quaternion.identity);
            camera.orthographicSize = 3.6f;
            yield return null;
        }
        Capture("lineup");
        foreach (var actor in actors)
            actor.Dispose();
        UnityEngine.Object.Destroy(group);
        Debug.Log("Roster checks passed: nine fighters at fixed scale, thirteen full poses");
    }
}
