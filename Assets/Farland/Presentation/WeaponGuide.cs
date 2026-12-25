using System;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    internal sealed partial class TownScreen
    {
        // The shop can show this sheet again even after the recruit guide was skipped.
        void WeaponStyles(Action resume)
        {
            if (options.Q("weaponStyles") != null)
                return;
            guide.Hide();
            var overlay = Box(options, "weaponStyles");
            overlay.StretchToParentSize();
            overlay.pickingMode = PickingMode.Position;
            var sheet = Box(overlay, "styleSheet");
            sheet.generateVisualContent += TownArt.Trim;
            var intro = Box(sheet, "styleIntro");
            var face = Resources.Load<Texture2D>("Art/RecruitAdvisor");
            if (face)
            {
                var portrait = Box(intro, "styleAdvisor");
                portrait.generateVisualContent += ctx =>
                    TownArt.Portrait(ctx, face, new Rect(.5f, .5f, .5f, .5f));
            }
            var heading = Box(intro, "styleHeading");
            Text(heading, "武器種の選び方", "styleTitle");
            Text(
                heading,
                "速さと一撃の重さ、どちらがお好みですか？\nあなたの戦い方に合う武器を探しましょう。",
                "styleAdvice"
            );

            var labels = Box(sheet, "styleColumns");
            Text(labels, "武器種", "styleKind");
            foreach (var name in new[] { "基礎命中", "会心率", "会心倍率", "スキル倍率" })
                Text(labels, name, "styleColumn");

            foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
            {
                var stats = WeaponProfile.For(kind);
                var block = Box(sheet, "profile" + kind);
                block.AddToClassList("weaponRow");
                block.EnableInClassList("current", bag.Equipment.Weapon.Kind == kind);
                var row = Box(block, "styleValues");
                var title = Box(row, "styleKind");
                Icon(title, (int)kind, 36);
                Text(title, kind.Name(), "familyName");
                Text(row, $"{stats.HitRate}%", "styleHit");
                Text(row, $"{stats.CriticalRate}%", "styleCritical");
                Text(row, $"×{stats.CriticalDamage / 100f:0.0}", "styleDamage");
                Text(row, $"{stats.SkillMultiplier}%", "styleSkill");
                string caption = kind switch
                {
                    WeaponKind.Sword => "威力・重さ・命中のバランスがよく、扱いやすい。",
                    WeaponKind.Knife => "軽くて会心率が高い。速さを保ちながら会心を狙う。",
                    WeaponKind.Hammer => "重く命中は低め。高い威力と会心の一撃に懸ける。",
                    WeaponKind.Spear => "命中と威力を両立。会心に頼らず堅実に攻める。",
                    WeaponKind.Staff => "知力が攻撃の基礎。強打などのスキルを重視するなら杖。",
                    _ => throw new ArgumentOutOfRangeException(nameof(kind)),
                };
                Text(block, caption, "styleComment");
            }
            Text(
                sheet,
                "重い装備ほど速さが下がります。命中率は相手との速さの差やアクセサリで変わり、速さ80ごとに1ターンの最大行動が1回増えます。",
                "styleNote"
            );

            void Close()
            {
                bag.Complete(RecruitLesson.WeaponStyles);
                overlay.RemoveFromHierarchy();
                resume();
            }
            var actions = Box(sheet, "styleActions");
            if (bag.Needs(RecruitLesson.WeaponStyles))
                Choice(actions, "skipStyles", "スキップ", Close);
            Choice(actions, "closeStyles", "武具店に戻る", Close);
        }
    }
}
