using System;
using Farland.Core;

namespace Farland.Presentation
{
    // The fields mirror the RPC payloads. They are only read into memory.
    // A turn submits one move, never any of these attributes.
    [Serializable]
    public sealed class FieldEnemy
    {
        public int species,
            guise,
            hp,
            mp,
            attack,
            defense,
            speed,
            intelligence,
            faith,
            mystery;
        public int gold,
            xp,
            job_points,
            jewels,
            element,
            level,
            intensity;
        public string name,
            field,
            skill,
            mechanic;

        public Opponent Create(EncounterCard card, string quest = null)
        {
            if (
                hp < 1
                || speed < 1
                || job_points < 0
                || string.IsNullOrEmpty(name)
                || !Enum.IsDefined(typeof(Species), guise)
            )
                throw new InvalidOperationException("Invalid enemy in the server's battle record");
            return new Opponent(
                (Species)guise,
                card.gilded ? "金色の" + name : name,
                skill,
                (Element)element,
                level,
                new UnitStats(hp, mp, attack, defense, speed, intelligence, faith, mystery),
                card.gold,
                xp,
                string.IsNullOrEmpty(quest) ? null : quest,
                job_points,
                card.site,
                mechanic,
                intensity
            );
        }
    }

    [Serializable]
    public sealed class SiteRoute
    {
        public string name,
            id,
            source,
            target,
            kind;
        public float percent;
        public int numerator,
            denominator;
        public bool jackpot,
            seen;
    }

    [Serializable]
    public sealed class EncounterCard
    {
        public FieldEnemy foe;
        public string site,
            title,
            story,
            honor,
            chest,
            entrance,
            sky,
            guide,
            confirmed,
            arrival_sign,
            source,
            target,
            target_name;
        public string rush,
            chance,
            starts,
            next_mode,
            lost_mode;
        public bool gilded,
            seen,
            stops,
            jackpot,
            reversal,
            forced,
            promoted,
            witch,
            maxed,
            ruin,
            chance_hit,
            rolled_chance;
        public int stars,
            floor,
            shift,
            next_shift,
            gold,
            jewels,
            bonus,
            site_jewels,
            amount,
            tier;
        public int gauge,
            gauge_gain,
            boost,
            super_boost,
            next_super_boost,
            lost_super_boost,
            next_duration,
            lost_duration,
            blessing,
            pity,
            turns,
            tries,
            next_boost,
            next_gauge,
            next_pity,
            lost_gauge,
            lost_boost,
            lost_pity,
            chance_length;
        public SiteRoute[] routes;
        public bool Special => !string.IsNullOrEmpty(site);
        public bool Phantom => stars == 7;
        public bool Night =>
            chance == "sky" || site is "sky" or "moon" or "izayoi" or "moons" or "sea";
        public bool Water => chance == "lake" || site is "lake" or "spring" or "temple" or "falls";
        public bool HasSign =>
            !string.IsNullOrEmpty(confirmed) || !string.IsNullOrEmpty(arrival_sign);
        public bool HasOmen => !string.IsNullOrEmpty(sky);
        public bool BigMoment =>
            sky == "rainbow"
            || entrance == "rainbow"
            || HasSign
            || shift >= 10
            || !string.IsNullOrEmpty(starts);
    }

    [Serializable]
    public sealed class WitchOffer
    {
        public string id,
            item;
        public int price,
            seconds;
    }

    [Serializable]
    public sealed class JourneyState
    {
        public long jewels,
            battle_count;
        public float boost_factor;
        public int stones,
            keys,
            gauge,
            boost,
            super_boost,
            super_boost_factor,
            pity,
            blessing,
            turns,
            tries,
            floor,
            limit,
            gauge_max,
            blessing_turns,
            box_gold,
            box_jewels,
            stamina_ads,
            extensions,
            ad_stamina,
            ad_turns,
            merchant_design;
        public int[] tower_points;
        public string rush,
            chance,
            destination,
            next_name,
            source,
            prompt,
            hint,
            title,
            frame,
            tint,
            extension;
        public string[] queue,
            chances;
        public bool from_key,
            extended,
            tower,
            night,
            lake,
            announce,
            stamina_ready,
            extend_ready;
        public WitchOffer[] offers;
        public bool Awaiting => prompt is "tower" or "box";
        public int Remaining => Math.Max(0, limit - pity);

        // Older reservations may predate the boost rules in the load response.
        public float BoostFactor(bool super) =>
            super
                ? (super_boost_factor > 0 ? super_boost_factor : 5)
                : (boost_factor > 0 ? boost_factor : 1.5f);

        public static string RushName(string type) =>
            type?.TrimStart('*') switch
            {
                "lake" => "湖チャンス",
                "sky" => "夜空チャンス",
                "gold" => "黄金ラッシュ",
                "crimson" => "深紅ラッシュ",
                _ => "",
            };
    }

    [Serializable]
    public sealed class ExplorationResult
    {
        public JourneyState journey;
        public Relic[] drops;
        public string prize;
        public int coins,
            jewels;
    }

    [Serializable]
    public sealed class Relic
    {
        public string id,
            code,
            rank,
            name,
            flavor,
            slot;
        public int model,
            power,
            weight,
            element,
            stage,
            next_power,
            next_weight,
            cost,
            units,
            value,
            min_price,
            max_price;
        public bool worn,
            locked,
            traded,
            donated;
        public string Caption => rank + "  " + name + (stage > 0 ? "  +" + stage : "");
        public Gear Gear =>
            Farland.Core.Gear.Relic(
                id,
                (ItemId)model,
                Caption,
                flavor,
                power,
                weight,
                (Element)element
            );
        public bool Protected => worn || locked;
    }

    [Serializable]
    public sealed class CollectionRules
    {
        public int exchange,
            keys,
            fee_percent,
            concurrent,
            listing_hours,
            lifetime_days,
            purchases,
            rolling_days;
    }

    [Serializable]
    public sealed class Collection
    {
        public Relic[] types;
        public CollectionRules rules;
    }

    [Serializable]
    public sealed class Listing
    {
        public string id,
            code,
            rank,
            name;
        public int price,
            proceeds,
            seconds;
        public bool own;
    }

    [Serializable]
    public sealed class RelicMarket
    {
        public bool linked;
        public int quota,
            wait_seconds;
        public CollectionRules rules;
        public Listing[] listings;
    }

    [Serializable]
    public sealed class Site
    {
        public string id,
            name,
            story,
            honor,
            sign,
            first,
            rush,
            mechanic;
        public float grass_percent,
            mine_percent;
        public int visits,
            pos,
            stars,
            one_in,
            guise,
            people,
            jewels,
            low,
            high;
        public bool grass,
            boostable,
            shift,
            founder;
    }

    [Serializable]
    public sealed class Omen
    {
        public string source,
            color,
            icon,
            target;
        public bool jackpot;
        public float percent,
            entrance_trust;
    }

    [Serializable]
    public sealed class News
    {
        public string subject,
            author,
            stamp;
    }

    [Serializable]
    public sealed class RushPrize
    {
        public int tier,
            weight,
            low,
            high;
        public string rush;
    }

    [Serializable]
    public sealed class ExploreRules
    {
        public float boost_factor;
        public int forest_limit,
            sky_limit,
            boost_turns,
            super_boost_in,
            super_boost_factor,
            super_boost_turns,
            gauge_max,
            promote_in,
            rush_turns,
            blessing_turns,
            blessings_max,
            gold_shift_in,
            rainbow_shift_in,
            gold_factor,
            rainbow_factor,
            gilded_in,
            gilded_factor,
            grass_divisor,
            sign_in,
            reversal_in,
            witch_in,
            witch_percent,
            witch_hours,
            ur_in;
    }

    [Serializable]
    public sealed class GameSettings
    {
        public int battle_multiplier;
        public float special_encounter_multiplier,
            chain_multiplier;

        public bool Adjusted =>
            battle_multiplier != 1 || special_encounter_multiplier != 1 || chain_multiplier != 1;
    }

    [Serializable]
    public sealed class Atlas
    {
        public GameSettings settings;
        public Site[] places;
        public SiteRoute[] routes,
            paths;
        public Omen[] odds,
            skies;
        public News[] news;
        public RushPrize[] prizes;
        public ExploreRules rules;
    }
}
