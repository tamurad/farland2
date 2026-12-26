using Farland.Core;
using Farland.Presentation;
using UnityEngine.UIElements;

public sealed partial class BattleScreen
{
    VisualElement skillMenu;

    void OpenSkills()
    {
        if (
            inTown
            || ExplorationBusy
            || sequence != null
            || duel == null
            || duel.Finished
            || duel.RivalOpens
            || skillMenu != null
        )
            return;
        StopAuto();
        if (!duel.Career.HasJobSkills)
        {
            Play(Move.StrongBlow);
            return;
        }
        if (arena.Introducing)
        {
            arena.EndArrival();
            sound.Stop();
        }
        guide.Hide();
        skillMenu = new VisualElement { name = "skillMenu" };
        hud.Add(skillMenu);
        skillMenu.StretchToParentSize();
        var panel = new VisualElement { name = "skillPanel" };
        panel.generateVisualContent += TownArt.Trim;
        skillMenu.Add(panel);
        var head = new VisualElement { name = "skillHead" };
        panel.Add(head);
        TownScreen.Crest(head, duel.Career);
        string jobName = duel.Player.JobName;
        Caption(head, "skillJob", jobName + "のスキル")
            .EnableInClassList("longName", jobName.Length > 5);
        Caption(head, "skillMana", $"MP  {duel.Mana} / {duel.Player.MaxMp}");
        bool charging = duel.Charge < Duel.StrongBlowCharges;
        var hint =
            charging ? $"あと{Duel.StrongBlowCharges - duel.Charge}ターンでチャージ完了"
            : duel.SkillReady
                ? $"技を選んで発動。使用後は{Duel.StrongBlowCharges}ターンで再び使えます。"
            : "今は使えるスキルがありません。";
        Caption(panel, "skillHelp", hint);
        foreach (var skill in duel.Skills)
        {
            var row = new Button(() => ChooseSkill(skill.Move)) { name = "use" + skill.Move };
            row.AddToClassList("skillRow");
            panel.Add(row);
            var summary = new VisualElement
            {
                name = "skillLine",
                pickingMode = PickingMode.Ignore,
            };
            row.Add(summary);
            Caption(summary, "skillType", skill.Type);
            Caption(summary, "skillTitle", skill.Name);
            int cost = skill.ManaCost(duel.Player);
            string price =
                skill.Move == Move.Heal && duel.Hero == duel.Player.MaxHp ? "HP満タン"
                : skill.Move == Move.Focus && duel.Mana == duel.Player.MaxMp ? "MP満タン"
                : cost == 0 ? "消費なし"
                : $"MP {cost}　残り{duel.Mana / cost}回";
            Caption(summary, "skillPrice", price).EnableInClassList("shortage", cost > duel.Mana);
            string extra = skill.Move is Move.WeakPoint or Move.PoisonBlade
                ? $" 付与率{duel.EffectRate(skill.Move)}%"
                : "";
            Caption(row, "skillDetail", skill.Description + extra);
            row.SetEnabled(duel.CanUse(skill.Move));
        }
        panel.Add(new Button(CancelSkills) { name = "cancelSkills", text = "コマンドに戻る" });
    }

    static Label Caption(VisualElement parent, string id, string value)
    {
        var label = new Label(value) { name = id, pickingMode = PickingMode.Ignore };
        parent.Add(label);
        return label;
    }

    void CloseSkills()
    {
        skillMenu?.RemoveFromHierarchy();
        skillMenu = null;
    }

    void CancelSkills()
    {
        CloseSkills();
        ShowBattleGuide();
    }

    void ChooseSkill(Move move)
    {
        if (skillMenu == null || !duel.CanUse(move))
            return;
        CloseSkills();
        Play(move);
    }

    string TechniqueMessage(Strike s)
    {
        string Name(JobAbility root) => duel.Player.Active(root)?.Name ?? root.Name;
        if (s.Trigger == Trigger.Recovery)
            return s.RestoreHp > 0 && s.RestoreMp > 0
                    ? $"{Name(JobAbility.Regen)}　·　{Name(JobAbility.Prayer)}"
                : s.RestoreHp > 0 ? Name(JobAbility.Regen)
                : Name(JobAbility.Prayer);
        if (s.Skill != null)
            return s.Trigger == Trigger.SecondHit
                ? $"{s.Skill.Name}　·　二撃目"
                : $"{s.Skill.Type}　·　{s.Skill.Name}";
        return s.Trigger switch
        {
            Trigger.DoubleBlow => $"派生！　{JobAbility.StrongBlow.Name} → {JobSkill.DoubleBlowName}",
            Trigger.DoubleBlowFinish => $"{JobSkill.DoubleBlowName}　·　二撃目！",
            Trigger.Flood => "水圧で体力を失う",
            Trigger.Deadline => "刻限を迎えた",
            Trigger.Reinforcement => $"{duel.Wave - 1}体目を撃破！　次の亡霊が現れた！",
            Trigger.Poison => "毒が体力を奪う",
            Trigger.Counter => $"{Name(JobAbility.Counter)}　·　追加攻撃",
            _ => null,
        };
    }

    static string SupportResult(Strike strike) =>
        strike.RestoreHp > 0 && strike.RestoreMp > 0
            ? $"HP +{strike.RestoreHp}\nMP +{strike.RestoreMp}"
        : strike.RestoreHp > 0 ? $"HP +{strike.RestoreHp}"
        : strike.RestoreMp > 0 ? $"MP +{strike.RestoreMp}"
        : $"防御 +{strike.Skill?.Power ?? 20}%";

    void ShowDefense(bool rival, int value)
    {
        Label(rival ? "rivalDefense" : "heroDefense").text = value.ToString();
    }
}
