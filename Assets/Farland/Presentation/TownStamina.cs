using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    // Stamina as the server last reported it, counted forward for display only. The
    // server's clock decides every departure, recovery and price (supabase/migrations/
    // *_stamina.sql), and its values replace these after each command.
    public sealed partial class TownInventory
    {
        [SerializeField]
        int stamina = 100,
            staminaMax = 100,
            staminaNext,
            staminaPeriod = 200,
            herbs,
            pills,
            pillPower = 50,
            herbPower = 20,
            herbPrice = 1_000_000,
            herbStep = 100_000,
            itemRecovery = 1318;

        // When the report above arrived and when Japan's next 5:00 comes, in Now's milliseconds.
        [SerializeField]
        long staminaClock,
            staminaReset = long.MaxValue;

        // Time since the app started, never the device's date and time: changing the clock
        // in the settings must not even appear to restore stamina. It may stand still while
        // the device sleeps, so returning to the app asks the server again.
        static long Now => (long)(Time.realtimeSinceStartupAsDouble * 1000);

        public int StaminaMax => staminaMax;
        public int Herbs => herbs;
        public int Pills => pills;
        public int PillPower => pillPower;
        public int HerbPower => herbPower;
        public int HerbPrice => herbPrice;
        public int ItemRecoveryLeft => itemRecovery;

        // The day's price and allowance started over: ask the server before showing them.
        internal bool StaminaDayOver => Now >= staminaReset;

        long StaminaElapsed => Math.Max(0, (Now - staminaClock) / 1000);

        public int Stamina
        {
            get
            {
                if (stamina >= staminaMax || StaminaElapsed < staminaNext)
                    return stamina;
                long gained = 1 + (StaminaElapsed - staminaNext) / staminaPeriod;
                return (int)Math.Min(staminaMax, stamina + gained);
            }
        }

        // Seconds until the next point, or 0 at the cap.
        public int StaminaWait
        {
            get
            {
                if (Stamina >= staminaMax)
                    return 0;
                long left = staminaNext - StaminaElapsed;
                if (left <= 0)
                    left = staminaPeriod - (StaminaElapsed - staminaNext) % staminaPeriod;
                return (int)left;
            }
        }

        internal void SyncStamina(CloudState.StaminaState s)
        {
            if (s == null || s.max <= 0)
                return;
            stamina = s.current;
            staminaMax = s.max;
            staminaNext = s.next;
            staminaPeriod = Math.Max(1, s.period);
            herbs = s.herbs;
            pills = s.pills;
            if (s.pill_power > 0)
                pillPower = s.pill_power;
            herbPower = s.herb_power;
            herbPrice = s.herb_price;
            herbStep = s.herb_step;
            itemRecovery = s.item_left;
            staminaClock = Now;
            staminaReset = Now + s.reset * 1000L;
        }

        // Add or remove points at this moment, keeping the time already waited.
        internal void ChangeStamina(int amount)
        {
            int current = Stamina,
                wait = StaminaWait;
            stamina = Math.Clamp(current + amount, 0, Math.Max(current, staminaMax));
            staminaNext = wait > 0 ? wait : staminaPeriod;
            staminaClock = Now;
        }

        public bool TryBuyHerb()
        {
            int price = herbPrice;
            if (Deployed || herbs >= 9999 || !PayTown(price))
                return false;
            herbs++;
            herbPrice += herbStep;
            Cloud?.Send("buy_herb");
            Save();
            return true;
        }

        bool CanRecover(int count, int power) =>
            !Deployed && count > 0 && power > 0 && itemRecovery >= power && Stamina + power <= staminaMax;

        public bool CanUseHerb => CanRecover(herbs, herbPower);
        public bool CanUsePill => CanRecover(pills, pillPower);
        public bool TryUseHerb() => Recover(ref herbs, herbPower, "use_herb");
        public bool TryUsePill() => Recover(ref pills, pillPower, "use_pill");

        bool Recover(ref int count, int power, string rpc)
        {
            if (!CanRecover(count, power))
                return false;
            count--;
            itemRecovery -= power;
            ChangeStamina(power);
            Cloud?.Send(rpc);
            Save();
            return true;
        }
    }

    internal sealed partial class TownScreen
    {
        Label staminaLabel,
            staminaWait,
            staminaPanelValue,
            staminaPanelWait;
        VisualElement staminaFill;
        Button herbUse,
            pillUse,
            adRecovery;

        // One slim row between the hero's bars and the commands.
        public Action OpenJournal;
        Button journalButton;

        void StaminaRow(VisualElement parent)
        {
            var strip = Box(parent, "expeditionStrip");
            var row = Choice(strip, "staminaRow", "", () => OpenStamina());
            staminaLabel = Text(row, "", "staminaValue");
            staminaFill = Box(Box(row, "staminaTrack"), "staminaFill");
            staminaWait = Text(row, "", "staminaWait");
            journalButton = Choice(strip, "journal", "探索録", () => OpenJournal?.Invoke());
            RefreshStamina();
        }

        static string Clock(int seconds) => $"{seconds / 60}:{seconds % 60:00}";

        // Called every frame in town; labels skip unchanged text.
        void RefreshStamina()
        {
            var s = bag.Journey;
            journalButton.text =
                s?.Awaiting == true ? "選択待ち"
                : bag.BestiaryReady ? "探索録！"
                : s?.offers?.Length > 0 ? "魔女の店"
                : "探索録";
            journalButton.EnableInClassList(
                "pending",
                bag.BestiaryReady || s?.Awaiting == true || s?.offers?.Length > 0
            );
            int value = bag.Stamina,
                wait = bag.StaminaWait;
            string total = $"スタミナ  {value} / {bag.StaminaMax}";
            string next = wait > 0 ? $"次の回復 {Clock(wait)}" : "全回復";
            staminaLabel.text = total;
            staminaWait.text = next;
            staminaFill.style.width = Length.Percent(
                Mathf.Clamp(100f * value / bag.StaminaMax, 0, 100)
            );
            if (staminaPanelValue?.panel == null)
                return;
            staminaPanelValue.text = total;
            staminaPanelWait.text = next;
            herbUse.SetEnabled(bag.CanUseHerb);
            pillUse.SetEnabled(bag.CanUsePill);
            // Natural recovery may tick while the panel is open.
            if (adRecovery != null)
                adRecovery.style.display = value == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        internal void OpenStamina(string notice = null)
        {
            if (bag.StaminaDayOver)
                CloudSession.Active?.Refresh(() =>
                {
                    // Offline the day is still over: leave the panel, do not ask again.
                    if (staminaPanelValue?.panel != null && !bag.StaminaDayOver)
                        OpenStamina(notice);
                });
            Show(false);
            Text(options, "スタミナ回復", "panelTitle");
            var page = Box(options, "staminaPage");
            staminaPanelValue = Text(page, "", "staminaPanelValue");
            staminaPanelWait = Text(page, "", "staminaPanelWait");
            Text(page, $"滋養草  {bag.Herbs} 個　　霊気の丹  {bag.Pills} 個", "herbCount");
            Text(page, $"今日のアイテム回復枠　残り {bag.ItemRecoveryLeft:N0}", "herbLimit");
            Text(page, "1戦で1消費。回復量が上限を超えると使えません。", "staminaNote");
            if (!string.IsNullOrEmpty(notice))
                Text(page, notice, "staminaNotice");
            var actions = Box(options, "answers");
            Button Use(string id, string name, int power, Func<bool> use) =>
                Choice(actions, id, $"{name}　+{power}", () =>
                {
                    if (!use())
                        return;
                    cue("Rest");
                    OpenStamina($"{name}を使いました。　スタミナ +{power}");
                });
            herbUse = Use("useHerb", "滋養草", bag.HerbPower, bag.TryUseHerb);
            pillUse = Use("usePill", "霊気の丹", bag.PillPower, bag.TryUsePill);
            var buy = Choice(
                options,
                "buyHerb",
                $"滋養草を買う　{bag.HerbPrice:N0} G",
                () =>
                {
                    int price = bag.HerbPrice;
                    if (!bag.TryBuyHerb())
                        return;
                    cue("Purchase");
                    OpenStamina($"滋養草を買いました。　−{price:N0} G");
                }
            );
            buy.SetEnabled(bag.Gold >= bag.HerbPrice && bag.Herbs < 9999);
            Text(options, "滋養草は買うたびに値上がりし、朝5時に元の値段に戻ります。", "staminaNote");
            var trail = bag.Journey;
            adRecovery =
                bag.Stamina == 0
                && trail?.stamina_ads > 0
                && (trail.stamina_ready || RewardAds.Play != null)
                    ? Choice(
                        options,
                        "adRecovery",
                        trail.stamina_ready
                            ? $"探索録でスタミナ +{trail.ad_stamina} を受け取る"
                            : $"探索録で動画を視聴　スタミナ +{trail.ad_stamina}",
                        () => OpenJournal?.Invoke()
                    )
                    : null;
            Choice(options, "back", "広場に戻る", () => Home());
            RefreshStamina();
        }
    }
}
