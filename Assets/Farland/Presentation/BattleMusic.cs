using System.Collections.Generic;
using UnityEngine;

// Themes of the rarest sites, carried over from the original Farland. They take
// precedence over the field and super boost tracks, whose cursors keep running.
public sealed partial class BattleScreen
{
    // Volumes level the masters with the field tracks (about -26 dB RMS).
    static readonly Dictionary<string, (string clip, float volume)> SiteThemes = new()
    {
        ["sky"] = ("star", .19f),
        ["izayoi"] = ("star", .19f),
        ["forge"] = ("stone", .21f),
        ["abyss"] = ("kokushi", .30f),
        ["desert"] = ("desert", .20f),
    };
    AudioSource siteMusic;
    string siteTheme;
    bool siteStarted;
    float siteBlend,
        siteVolume;

    public AudioSource ReplaySiteAudio => siteMusic;

    // Runs after TickFieldMusic has set the volumes of the tracks underneath.
    void TickSiteMusic()
    {
        if (!InField || !music)
            return;
        (string clip, float volume) theme = default;
        bool wanted =
            card?.site != null
            && duel.Foe.QuestId == null
            && SiteThemes.TryGetValue(card.site, out theme);
        if (wanted && siteBlend == 0 && (!siteMusic || siteTheme != theme.clip))
        {
            if (!siteMusic)
            {
                siteMusic = gameObject.AddComponent<AudioSource>();
                siteMusic.playOnAwake = false;
                siteMusic.loop = true;
            }
            siteMusic.clip = Resources.Load<AudioClip>(theme.clip);
            siteTheme = theme.clip;
            siteVolume = theme.volume;
        }
        bool ready = wanted && siteTheme == theme.clip && siteMusic && siteMusic.clip;
        siteBlend = Mathf.MoveTowards(siteBlend, ready ? 1 : 0, RevealDelta / CrossfadeSeconds);
        // "空気が変わった…" is silent. The theme enters with the site itself.
        if (ready && !siteStarted && !intro.Foreboding)
        {
            siteMusic.Play();
            siteStarted = true;
        }
        float under = Mathf.Sqrt(1 - siteBlend);
        music.volume *= under;
        if (boostMusic)
            boostMusic.volume *= under;
        if (!siteMusic)
            return;
        if (siteBlend == 0)
            StopSiteMusic();
        else
            siteMusic.volume = siteStarted && !largePrize ? siteVolume * Mathf.Sqrt(siteBlend) : 0;
    }

    void StopSiteMusic()
    {
        siteBlend = 0;
        siteStarted = false;
        if (!siteMusic)
            return;
        siteMusic.Stop();
        siteMusic.volume = 0;
    }
}
