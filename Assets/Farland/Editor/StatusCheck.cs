using System;
using System.Collections;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    static void CheckTownSummary()
    {
        var root = doc.rootVisualElement;
        if (
            root.Q("townHome").resolvedStyle.display != DisplayStyle.Flex
            || root.Q("statusPage") != null
            || root.Q("abilities") != null
            || root.Q("loadout") != null
            || root.Q("power") != null
            || root.Q("special") != null
            || root.Q<Label>("townHP").text != $"HP  {screen.CurrentHp} / {screen.Player.MaxHp}"
            || root.Q<Label>("townMP").text != $"MP  {screen.CurrentMp} / {screen.Player.MaxMp}"
            || root.Q<Button>("talk") != null
            || root.Q<Button>("innMenu") == null
            || root.Q<Button>("innMenu").enabledSelf
                != (
                    screen.CurrentHp < screen.Player.MaxHp || screen.CurrentMp < screen.Player.MaxMp
                )
            || root.Q<Label>("profession").text != screen.Player.JobName
        )
            throw new Exception("Town summary shows stale values or detailed stats");
    }

    static void CheckStatusValues(TownLayout map)
    {
        var root = doc.rootVisualElement;
        var page = root.Q("statusPage");
        var gear = screen.Equipment;
        var stats = screen.Player;
        var combat = map.Preview(stats, gear);
        string experience = stats.IsMaxLevel
            ? "MAX"
            : $"{stats.LevelExp} / {PlayerStats.ExpPerLevel}";
        string Metric(string id) => page.Q(id).Q<Label>("metricValue").text;
        if (
            page == null
            || root.Q("townHome").resolvedStyle.display != DisplayStyle.None
            || root.Q("field").resolvedStyle.display != DisplayStyle.None
            || page.Q<Label>("statusJob").text != $"Lv. {stats.Level}　{stats.JobName}"
            || page.Q<Label>("statusHP").text != $"{screen.CurrentHp} / {stats.MaxHp}"
            || page.Q<Label>("statusMP").text != $"{screen.CurrentMp} / {stats.MaxMp}"
            || page.Q<Label>("statusExp").text != experience
            || page.Q<Label>("power").text != combat.Attack.ToString()
            || page.Q<Label>("defense").text != combat.Defense.ToString()
            || page.Q<Label>("townSpeed").text != combat.Speed.ToString()
            || page.Q<Label>("intelligence").text != stats.Intelligence.ToString()
            || page.Q<Label>("faith").text != combat.Faith.ToString()
            || page.Q<Label>("mystery").text != stats.Mystery.ToString()
            || Metric("statusHit") != $"{combat.HitRate}%"
            || Metric("statusSkill") != $"{combat.SkillMultiplier}%"
            || Metric("special") != (stats.Training.KnowsStrongBlow ? "物理" : "未習得")
            || Metric("statusDebuff")
                != (stats.Training.KnowsStrongBlow ? $"{combat.StrongBlowDebuffRate}%" : "―")
            || Metric("statusVulnerability") != $"{combat.HeavyDebuffRate}%"
        )
            throw new Exception("Status does not match the selected town and loadout");
        foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
        {
            string expected = Gear.Find(gear.Get(slot))?.Name ?? "未装備";
            if (page.Q("equipped" + slot).Q<Label>("equippedName").text != expected)
                throw new Exception("Wrong status item in " + slot);
        }
    }

    static IEnumerable CheckStatusScreen(bool film)
    {
        var root = doc.rootVisualElement;
        var map = TownLayout.Load(TownLayout.Start);
        var portrait = root.Q<Button>("heroPortrait");
        if (!film)
        {
            portrait.Focus();
            yield return null;
            AssertTransparent(portrait, "portrait focus");
        }
        Press("heroPortrait");
        yield return null;
        CheckStatusValues(map);
        Capture("status");
        if (film)
        {
            for (int i = 0; i < 104; i++)
                yield return null;
        }
        else
        {
            Press("statusEquipment");
            yield return null;
            Press("slotArmor");
            yield return null;
            Press("back");
            yield return null;
            CheckStatusValues(map);
        }
        Press("back");
        yield return null;
        CheckTownSummary();
        Debug.Log("Portrait, character stats and return navigation checks passed");
    }
}
