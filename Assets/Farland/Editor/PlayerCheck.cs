using System;
using System.Collections;
using System.Collections.Generic;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;
using Pose = Farland.Presentation.Pose;

public static partial class BattleCheck
{
    // Read the renderer used by the scene. A correct status portrait alone must
    // never make this check pass when the standing actor is still the old hero.
    static CharacterDefinition CheckActor(int id, Pose? pose = null)
    {
        var definition = Resources.Load<CharacterDefinition>(
            id == 0 ? "Azure" : "Heroes/Face" + id
        );
        if (!definition || !definition.Valid() || screen.ReplayInventory.IconId != id)
            throw new Exception($"Missing combat character or wrong saved selection: {id}");
        var actor = GameObject.Find("Haarlen/" + definition.name);
        if (!actor)
            throw new Exception($"Missing {definition.name} on battlefield");
        var renderer = actor.GetComponent<MeshRenderer>();
        var texture = renderer.sharedMaterial.mainTexture;
        var mesh = actor.GetComponent<MeshFilter>().sharedMesh;
        // Knives and hammers alternate between the idle sheet and a low or guarded stance.
        if (!pose.HasValue && texture == definition.actions)
            pose = screen.Equipment.Weapon.Kind switch
            {
                WeaponKind.Knife => Pose.Low,
                WeaponKind.Hammer => Pose.Guard,
                _ => throw new Exception("Expected idle sheet for " + id),
            };
        if (
            !renderer.enabled
            || !mesh
            || texture != (pose.HasValue ? definition.actions : definition.idle)
            || (renderer.sharedMaterial.GetFloat("_Baked") > .5f) != definition.bakedSword
            || renderer.sharedMaterial.GetFloat("_Weapon") != (int)screen.Equipment.Weapon.Kind
        )
            throw new Exception($"Incorrect action sheet or weapon for {id}: {texture?.name}");
        // A cached mesh from another actor can still address the wrong frame
        // even when the material has the right texture.
        if (pose is Pose expected)
        {
            var first = definition.frames[(int)expected].rows[0];
            var uv = new Vector2(first.y / texture.width, 1f - first.x / texture.height);
            if (mesh.uv[0] != uv)
                throw new Exception(
                    $"Wrong {expected} frame on actor {id}: {mesh.uv[0]}, expected {uv}"
                );
        }
        // Each pair shares an idle sheet, so verify which row was used too.
        if (id > 0)
        {
            int tile = (id - 1) % 4;
            var crop = new Rect((tile % 2) * .5f + .005f, (tile / 2) * .5f + .005f, .49f, .49f);
            var face = Resources.Load<Texture2D>(id < 5 ? "Art/FacesDawn" : "Art/FacesDusk");
            if (
                definition.portrait != face
                || definition.portraitUV != crop
                || definition.bakedSword
            )
                throw new Exception("Wrong portrait, crop or baked weapon: " + id);
            if (texture == definition.idle && (mesh.uv[0].y > .75f) != (id % 2 == 1))
                throw new Exception("Incorrect idle row: " + id);
        }
        return definition;
    }

    static IEnumerable CheckPlayers(bool film)
    {
        TownInventory.TestSnapshot = "";
        const int ground = 5,
            flying = 751619769;
        int[] ids = { 2, 1, 3, 4, 5, 6, 7, 8, 0 };
        IEnumerable Act(string id, int frames = 4)
        {
            Press(id);
            for (int i = 0; i < (film ? frames : 3); i++)
                yield return null;
        }
        IEnumerable Register(int selectedId)
        {
            foreach (var f in Act("newGame"))
                yield return f;
            doc.rootVisualElement.Q<TextField>("playerName").value = "旅の剣士";
            foreach (var f in Act("face" + selectedId))
                yield return f;
            foreach (
                string id in new[]
                {
                    "nextProfile",
                    "joinWind",
                    "affinityWind",
                    "startGame",
                    "skipGuide",
                }
            )
            foreach (var f in Act(id))
                yield return f;
            if (
                screen.ReplayInventory.IconId != selectedId
                || screen.ReplayInventory.Gold != Countries.StartingGold
            )
                throw new Exception("Registration lost the selected player");
        }

        // Start each first encounter at level 1 with no inventory or status edits.
        if (!film)
        {
            foreach (var id in ids)
            {
                foreach (var f in Register(id))
                    yield return f;
                foreach (var f in Act("depart"))
                    yield return f;
                screen.ReplaySeed = ground;
                foreach (var f in Act("grassland", 24))
                    yield return f;
                CheckActor(id);
                Capture("player-" + id);
                Press("slash");
                for (int i = 0; i < 90 && (!arena.Action.Enemy || arena.Elapsed < .11f); i++)
                    yield return null;
                if (!arena.Active || !arena.Action.Enemy || arena.Elapsed < .11f)
                    throw new Exception($"Missing first counterattack against actor {id}");
                CheckActor(id, arena.Miss ? Pose.Evade : Pose.Hurt);
                if (id == 5)
                    Capture("player-5-counter");
                foreach (var f in RestartScreen(""))
                    yield return f;
            }
        }
        foreach (var f in Register(2))
            yield return f;
        var bag = screen.ReplayInventory;
        var weapons = new[]
        {
            ItemId.ShortSword,
            ItemId.WatchKnife,
            ItemId.SmithHammer,
            ItemId.GateSpear,
            ItemId.SpringStaff,
        };
        // Buy the display set from actual stores in this disposable replay profile.
        JsonUtility.FromJsonOverwrite("{\"gold\":10000,\"experience\":3000}", bag);
        foreach (var item in weapons)
        {
            if (bag.Owns(item))
                continue;
            foreach (var f in VisitSeller(item))
                yield return f;
            if (!bag.TryBuy(TownLayout.Load(screen.CurrentTown), "storefront", item))
                throw new Exception("Could not buy weapon for actor check: " + item);
        }
        foreach (var f in VisitTown(TownLayout.Start))
            yield return f;
        if (film)
            recorder = new ReplayCapture("Logs/players-replay");
        var art = new HashSet<Texture>();
        int battles = 0;
        void Equip(ItemId weapon)
        {
            if (screen.Equipment.Weapon.Id != weapon && !bag.TryEquip(EquipmentSlot.Weapon, weapon))
                throw new Exception("Cannot equip " + weapon);
        }
        for (int index = 0; index < ids.Length; index++)
        {
            int id = ids[index];
            var featured = weapons[index % weapons.Length];
            if (film)
                Equip(featured);
            if (index != 0 || film)
            {
                foreach (var f in Act("heroPortrait", 10))
                    yield return f;
                foreach (var f in Act("changeIcon", 10))
                    yield return f;
                foreach (var f in Act("face" + id, 27))
                    yield return f;
                foreach (var f in Act("saveIcon", 16))
                    yield return f;
                foreach (var f in Act("back", 9))
                    yield return f;
            }
            if (bag.IconId != id || TownInventory.Restore(TownInventory.TestSnapshot).IconId != id)
                throw new Exception("Icon was not saved: " + id);
            foreach (var weapon in film ? new[] { featured } : weapons)
            {
                if (!film)
                    Equip(weapon);
                if (screen.Equipment.Weapon.Id != weapon)
                    throw new Exception("Lost equipment after editing face");
                foreach (var f in Act("depart", 13))
                    yield return f;
                foreach (
                    var seed in film
                        ? new[] { index % 2 == 0 ? ground : flying }
                        : new[] { ground, flying }
                )
                {
                    screen.ReplaySeed = seed;
                    foreach (var f in Act(film || seed == ground ? "grassland" : "continue", 35))
                        yield return f;
                    CheckActor(id);
                    Press("slash");
                    int n = 0;
                    while (arena.Elapsed < .025f && n++ < 30)
                        yield return null;
                    if (n >= 30 || arena.Miss || arena.Action.Enemy)
                        throw new Exception($"Attack failed: {id} {weapon} {seed}");
                    var downward =
                        seed == ground
                        && screen.Equipment.Weapon.Kind
                            is WeaponKind.Sword
                                or WeaponKind.Knife
                                or WeaponKind.Hammer;
                    art.Add(CheckActor(id, downward ? Pose.Slash : Pose.Thrust).actions);
                    if (!film && id == 2)
                        Capture(
                            $"player-{id}-{screen.Equipment.Weapon.Kind}-{screen.CurrentFoe.Kind}"
                        );
                    if (film)
                        for (int i = 0; i < 44; i++)
                            yield return null;
                    else
                    {
                        Press("next");
                        yield return null;
                    }
                    if (!Rival.StartsWith("0 /"))
                        throw new Exception($"Unexpected surviving monster {id} {weapon} {Rival}");
                    battles++;
                }
                foreach (var f in Act("next", 8))
                    yield return f;
            }
        }
        if (film)
        {
            recorder.Dispose();
            recorder = null;
        }
        else
        {
            foreach (var f in Act("heroPortrait"))
                yield return f;
            foreach (var f in Act("changeIcon"))
                yield return f;
            foreach (var f in Act("face6"))
                yield return f;
            foreach (var f in Act("saveIcon"))
                yield return f;
            foreach (var f in ReloadFromSnapshot(TownInventory.TestSnapshot))
                yield return f;
            foreach (var f in Act("depart"))
                yield return f;
            screen.ReplaySeed = 2;
            foreach (var f in Act("grassland"))
                yield return f;
            CheckActor(6);
            if (screen.Equipment.Weapon.Id != ItemId.SpringStaff)
                throw new Exception("Reload changed the character's weapon");
            Capture("player-resume");
        }
        if (art.Count != ids.Length || battles != ids.Length * (film ? 1 : weapons.Length * 2))
            throw new Exception("Missing a player, weapon or target");
        Debug.Log(
            $"Player checks passed: {ids.Length} faces and action sets, {(film ? 0 : ids.Length)} counterattacks, {battles} attacks, film={film}"
        );
    }
}
