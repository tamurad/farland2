using System;
using System.Collections.Generic;
using Farland.Core;
using UnityEngine;

namespace Farland.Presentation
{
    // Save the quest ID. Targets, translations and the order on the noticeboard may change.
    [CreateAssetMenu(menuName = "Farland/Quest Catalog")]
    public sealed class QuestCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Hunt
        {
            [Tooltip("公開後は変更・再利用しない依頼ID。")]
            public string id;

            [Tooltip("受注する前に達成する依頼ID。空欄なら前提なし。")]
            public string prerequisite;
            public string title;

            [TextArea(2, 4)]
            public string brief,
                completed;

            [Tooltip("討伐戦を行う Field Layout の Route Id。")]
            public string routeId;
            public Species target;

            [Tooltip("初期装備での討伐の目安。0 で非表示。")]
            [Min(0)]
            public int starterLevel;

            [Min(0)]
            public int gold;

            [Tooltip("Goldだけなら None。装備を渡す場合は武器・防具・アクセサリから選択。")]
            public ItemId rewardItem = ItemId.None;

            public Gear Item => Gear.Find(rewardItem);

            public Opponent Encounter() => Opponent.Find(target).ForHunt(id, gold);

            public string Rewards =>
                Item == null ? $"{gold:N0} G"
                : gold == 0 ? Item.Name
                : $"{gold:N0} G・{Item.Name}";
        }

        public Hunt[] hunts = Array.Empty<Hunt>();

        public Hunt Find(string id) =>
            string.IsNullOrEmpty(id) ? null : Array.Find(hunts, q => q != null && q.id == id);

        public string ValidationError(TownLayout town)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var q in hunts)
            {
                if (
                    q == null
                    || string.IsNullOrWhiteSpace(q.id)
                    || q.id != q.id.Trim()
                    || !ids.Add(q.id)
                )
                    return "依頼IDの未設定または重複を確認してください。";
                if (
                    !town.FindField(q.routeId)
                    || string.IsNullOrWhiteSpace(q.title)
                    || string.IsNullOrWhiteSpace(q.brief)
                    || string.IsNullOrWhiteSpace(q.completed)
                    || Opponent.Find(q.target) is not { Special: false }
                )
                    return $"討伐依頼の出撃先・名称・内容・対象を確認してください。{q.id}";
                var dependency = q;
                for (int depth = 0; !string.IsNullOrEmpty(dependency.prerequisite); depth++)
                {
                    dependency = Find(dependency.prerequisite);
                    if (dependency == null || depth >= hunts.Length)
                        return $"前提となる依頼が見つからないか、循環しています。{q.id}";
                }
                if (q.starterLevel < 0 || q.starterLevel > PlayerStats.LevelCap)
                    return $"討伐依頼のレベル目安を確認してください。{q.id}";
                if (q.gold < 0 || (q.rewardItem != ItemId.None && q.Item == null))
                    return $"討伐報酬の金額または装備を確認してください。{q.id}";
            }
            return null;
        }
    }
}
