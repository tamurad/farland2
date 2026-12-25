using System;
using System.Collections.Generic;
using Farland.Core;
using UnityEngine;

namespace Farland.Presentation
{
    [CreateAssetMenu(menuName = "Farland/Field Layout")]
    public sealed class FieldLayout : ScriptableObject
    {
        [Tooltip("出撃ボタンと連戦記録に使用する固定ID。")]
        public string routeId = "grassland";
        public string title;

        [Tooltip("プレイヤー向けのレベル目安。出撃に必要なレベルではありません。")]
        [Min(1)]
        public int recommendedMinLevel = 1;

        [Tooltip("目安の上限。0 で上限を表示しません。")]
        [Min(0)]
        public int recommendedMaxLevel;

        [Tooltip("初期装備と比較する装備例。その装備での目安を 0 にすると非表示。")]
        [Min(0)]
        public int equippedLevel;
        public ItemId exampleWeapon = ItemId.None,
            exampleArmor = ItemId.None;

        public string EquipmentHint =>
            equippedLevel == 0
                ? null
                : $"{Gear.Find(exampleWeapon).Name}＋{Gear.Find(exampleArmor).Name}なら Lv. {equippedLevel}〜";

        [Range(0, 1)]
        public float previewHorizon = .34f;
        [Tooltip("立体的な床に投影するときの足元の位置（画像上端からの割合）。0 なら横に広い風景。")]
        [Range(0, 1)]
        public float projectedFeet;
        public bool underground;

        [Tooltip("出撃を解放する依頼ID。空欄なら最初から出撃できます。")]
        public string requiredQuest;
        public bool RequiresQuest => !string.IsNullOrEmpty(requiredQuest);

        [Tooltip("通常・特殊エンカウントで勝利するごとに得るジョブPT。")]
        [Min(1)]
        public int jobPoints = 1;

        public Texture2D scenery;
        public AudioClip music;

        [Range(0, 1)]
        public float volume = .4f;

        // Each 100-ticket set has the same odds. 850 complete cycles fit in a positive
        // Int32, giving every gold amount the same weight and ten equal ordinary slots.
        public const int Tickets = 100;
        public const int OrdinaryTickets = 94;
        public const int StagTickets = 2;
        public const int MimicTickets = Tickets - OrdinaryTickets - StagTickets;
        public const int SeedCount = Tickets * Opponent.MimicGoldCount * 850;

        [Tooltip(
            "通常枠94%を均等に割り振ります。ミミック4%（1/25）と星冠の霊鹿2%（1/50）は別枠です。"
        )]
        public Species[] monsters = Array.Empty<Species>();

        // The route and unlock lesson show the same base rewards, before boosts and rare rolls.
        public string Rewards
        {
            get
            {
                int minGold = int.MaxValue,
                    maxGold = 0,
                    minExp = int.MaxValue,
                    maxExp = 0;
                foreach (var kind in monsters)
                {
                    var foe = Opponent.Find(kind);
                    minGold = Mathf.Min(minGold, foe.Gold);
                    maxGold = Mathf.Max(maxGold, foe.Gold);
                    minExp = Mathf.Min(minExp, foe.Experience);
                    maxExp = Mathf.Max(maxExp, foe.Experience);
                }
                string Range(int min, int max) => min == max ? $"{min:N0}" : $"{min:N0}〜{max:N0}";
                return $"{Range(minExp, maxExp)} EXP {Range(minGold, maxGold)} G ジョブPT +{jobPoints}";
            }
        }

        public string ValidationError()
        {
            if (string.IsNullOrWhiteSpace(routeId) || routeId is "bridge" or "back")
                return "出撃先の識別子を確認してください。";
            if (
                !scenery
                || string.IsNullOrWhiteSpace(title)
                || monsters == null
                || monsters.Length == 0
            )
                return "フィールドの背景・名前・モンスターを指定してください。";
            if (
                recommendedMinLevel < 1
                || recommendedMinLevel > PlayerStats.LevelCap
                || (recommendedMaxLevel != 0 && recommendedMaxLevel < recommendedMinLevel)
                || recommendedMaxLevel > PlayerStats.LevelCap
            )
                return "レベル目安の範囲を確認してください。";
            if (
                equippedLevel < 0
                || equippedLevel > recommendedMinLevel
                || (
                    equippedLevel > 0
                    && (
                        Gear.Find(exampleWeapon)?.Slot != EquipmentSlot.Weapon
                        || Gear.Find(exampleArmor)?.Slot != EquipmentSlot.Armor
                    )
                )
            )
                return "レベル目安の装備例とレベルを確認してください。";
            if (jobPoints < 1)
                return "勝利時のジョブPTを1以上にしてください。";
            var found = new HashSet<Species>();
            foreach (var kind in monsters)
                if (
                    Opponent.Find(kind) is not { Special: false, HuntOnly: false }
                    || !found.Add(kind)
                )
                    return "モンスターの指定や重複を確認してください。";
            return null;
        }

        // Arrival and every continuation use a single draw. The quotient is independent
        // of the ticket, and neither the opponent nor its gold consumes any combat rolls.
        public Opponent Encounter(int seed) => Draw(seed).WithJobPoints(jobPoints);

        Opponent Draw(int seed)
        {
            if (seed < 1 || seed > SeedCount)
                throw new ArgumentOutOfRangeException(nameof(seed));
            int ticket = (seed - 1) % Tickets;
            if (ticket >= Tickets - StagTickets)
            {
                int sum = 0;
                foreach (var monster in monsters)
                    sum += Opponent.Find(monster).Gold;
                return Opponent
                    .Find(Species.StarStag)
                    .WithGold((sum * 5 + monsters.Length / 2) / monsters.Length);
            }
            int draw = (seed - 1) / Tickets;
            if (ticket >= OrdinaryTickets)
                return Opponent.Mimic(Opponent.MimicMinGold + draw % Opponent.MimicGoldCount);
            int index = (int)((long)draw * monsters.Length / (SeedCount / Tickets));
            return Opponent.Find(monsters[index]);
        }
    }
}
