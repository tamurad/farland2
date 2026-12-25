using System;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.PanelArt;

namespace Farland.Presentation
{
    internal sealed partial class TownScreen : VisualElement
    {
        string HeroName => bag.PlayerName;
        readonly TownStage stage;
        readonly TownLayout map;
        readonly CharacterDefinition hero;
        PlayerPortrait playerPortrait;
        readonly Button[] residents,
            shops;
        int drag = -1;
        float lastX;
        readonly TownInventory bag;
        readonly RecruitGuide guide;

        // Plays a town sound effect by its Resources name.
        readonly Action<string> cue;
        readonly Action<FieldLayout, string> depart;
        readonly Label subtitle,
            wallet,
            message,
            restName,
            restPrice;
        readonly Button restButton,
            titleButton,
            travelButton,
            townGuide;
        readonly VisualElement field,
            options,
            menu,
            safe,
            portrait;
        readonly Texture2D icons = Resources.Load<Texture2D>("Art/Equipment");
        readonly Texture2D outfit = Resources.Load<Texture2D>("Art/Outfit");
        readonly Texture2D charms = Resources.Load<Texture2D>("Art/Charms");
        Texture2D speaker;
        Rect speakerCrop;
        PlayerStats? beforeLevelUp;
        bool plaza;
        public TownLayout Layout => map;
        public string Title => map.title;
        public string Id => map.name;

        public TownScreen(
            Camera camera,
            CharacterDefinition hero,
            TownLayout layout,
            TownPeriod period,
            TownInventory inventory,
            Func<string, bool> travel,
            Action<FieldLayout, string> depart,
            Action<string> cue,
            Action openHome,
            RecruitGuide guide
        )
        {
            name = "town";
            styleSheets.Add(Resources.Load<StyleSheet>("Town"));
            styleSheets.Add(Resources.Load<StyleSheet>("Gear"));
            styleSheets.Add(Resources.Load<StyleSheet>("TownGuide"));
            styleSheets.Add(Resources.Load<StyleSheet>("WorldMap"));
            styleSheets.Add(Resources.Load<StyleSheet>("Field"));
            styleSheets.Add(Resources.Load<StyleSheet>("Career"));
            this.StretchToParentSize();
            bag = inventory;
            this.guide = guide;
            this.depart = depart;
            this.cue = cue;
            this.hero = hero;
            playerPortrait = new PlayerPortrait(hero, bag.IconId);
            map = layout;
            stage = new TownStage(camera, map, period);
            generateVisualContent += TownArt.Shade;

            field = Box(this, "field");
            field.StretchToParentSize();
            field.pickingMode = PickingMode.Position;
            field.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.target != field || !stage.CanPan || drag >= 0 || e.button != 0)
                    return;
                drag = e.pointerId;
                lastX = e.position.x;
                field.CapturePointer(drag);
            });
            field.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (drag != e.pointerId || !field.HasPointerCapture(drag))
                    return;
                stage.Pan((e.position.x - lastX) / field.layout.width);
                lastX = e.position.x;
            });
            field.RegisterCallback<PointerUpEvent>(e =>
            {
                if (drag == e.pointerId)
                    field.ReleasePointer(drag);
            });
            field.RegisterCallback<PointerCaptureOutEvent>(e =>
            {
                if (drag == e.pointerId)
                    drag = -1;
            });
            shops = new Button[map.facilities.Length];
            for (int i = 0; i < shops.Length; i++)
            {
                var site = map.facilities[i];
                if (site.service == TownLayout.Service.Reserved)
                    continue;
                var store = shops[i] = Choice(
                    field,
                    site.id,
                    "",
                    () =>
                    {
                        if (site.service == TownLayout.Service.Travel)
                        {
                            if (!travel(site.destination))
                                Home("今はその街に移動できません。");
                        }
                        else if (site.service == TownLayout.Service.Inn)
                            Rest();
                        else
                            EnterShop(site);
                    }
                );
                store.AddToClassList("store");
                Text(store, site.caption, "shopSign").generateVisualContent += TownArt.Trim;
            }
            residents = new Button[map.residents.Length];
            for (int i = 0; i < residents.Length; i++)
            {
                int id = i;
                residents[i] = Choice(field, "resident" + i, "", () => Talk(id, 0));
                residents[i].AddToClassList("townNpc");
                Box(residents[i], "talkMarker").generateVisualContent += TownArt.Marker;
            }

            if (map.HasTavern)
            {
                styleSheets.Add(Resources.Load<StyleSheet>("Tavern"));
                var backdrop = Box(this, "tavernBackdrop");
                backdrop.StretchToParentSize();
                backdrop.generateVisualContent += TavernBackdrop;
            }
            safe = Box(this, "townSafe");
            safe.RegisterCallback<GeometryChangedEvent>(e =>
            {
                bool wide = e.newRect.width >= 1190 && e.newRect.width > e.newRect.height;
                EnableInClassList("wide", wide);
                safe.EnableInClassList("compactStatus", !wide && e.newRect.height < 1220);
            });
            var header = Box(safe, "townHeader");
            townGuide = Choice(header, "place", "", () => OpenTownGuide());
            var nameRow = Box(townGuide, "townNameRow");
            var heading = Box(nameRow, "townName");
            subtitle = Text(heading, TownSubtitle, "subtitle");
            Text(heading, map.title, "townTitle");
            Box(heading, "rail").generateVisualContent += TownArt.Rail;
            var hint = Box(nameRow, "guideHint");
            Box(hint, "guideBook").generateVisualContent += TownArt.Book;
            Text(hint, "詳細", "guideLink");
            var summary = MarketCatalog.Shared.Find(Id)?.description;
            if (!string.IsNullOrWhiteSpace(summary))
                Text(townGuide, summary, "townDescription");
            var tools = Box(header, "townTools");
            var navigation = Box(tools, "townNavigation");
            titleButton = Choice(navigation, "toHome", "ホーム", openHome);
            titleButton.generateVisualContent += TownArt.Trim;
            var purse = Box(navigation, "purse");
            Icon(purse, 5, 39);
            wallet = Text(purse, "", "wallet");
            travelButton = Choice(tools, "travel", "", () => OpenTravel(travel));
            travelButton.generateVisualContent += TownArt.Trim;
            Box(travelButton, "compass").generateVisualContent += TownArt.Compass;
            Text(travelButton, "ワールドマップ", "travelLabel");

            var centre = Box(safe, "townCentre");
            // Short screens can share the space between the town title and the wallet.
            centre.RegisterCallback<GeometryChangedEvent>(e =>
                centre.EnableInClassList("compact", e.newRect.height < 230)
            );
            portrait = Box(centre, "speaker");
            portrait.generateVisualContent += ctx => TownArt.Portrait(ctx, speaker, speakerCrop);
            message = Text(centre, "", "townMessage");
            message.generateVisualContent += TownArt.Trim;

            menu = Box(safe, "townHome");
            var stats = Box(menu, "townStats");
            var face = Choice(stats, "heroPortrait", "", OpenStatus);
            Box(face, "portraitImage").generateVisualContent += DrawHero;
            Text(face, "ステータス", "statusLink");
            var details = Box(stats, "details");
            var info = Box(details, "identity");
            Heraldry.Crest(info, bag.Allegiance, "playerCrest");
            Text(info, HeroName, "playerTitle").EnableInClassList("longName", HeroName.Length > 6);
            Text(info, "", "level");
            Text(info, "", "profession");
            var vitals = Box(details, "vitals");
            var life = Box(vitals, "lifeGauge");
            Text(life, "", "townHP");
            Box(Box(life, "healthTrack"), "health");
            var mana = Box(vitals, "manaGauge");
            Text(mana, "", "townMP");
            Box(Box(mana, "manaBar"), "mana");
            var exp = Box(details, "townExp");
            Text(exp, "EXP", "experienceTitle");
            Box(Box(exp, "expTrack"), "expFill");
            Text(exp, "", "experience");

            StaminaRow(menu);
            var commands = Box(menu, "townMenu");
            var smithy = Array.Find(
                map.facilities,
                site => site.service == TownLayout.Service.Equipment
            );
            if (smithy != null)
                Command(commands, "shop", smithy.caption, 6, () => EnterShop(smithy));
            Command(commands, "equipment", "持ち物", 1, () => EnterShop(null), true);
            restButton = Choice(commands, "innMenu", "", Rest);
            restButton.generateVisualContent += TownArt.Trim;
            Box(restButton, "innIcon").generateVisualContent += TownArt.InnIcon;
            var restInfo = Box(restButton, "restInfo");
            restName = Text(restInfo, "宿屋", "commandTitle");
            restPrice = Text(restInfo, "", "innPrice");
            if (map.HasTavern)
                TavernButton(commands);
            Command(commands, "depart", "出撃", 8, Destinations);
            options = Box(safe, "townPanel");
            Home();
        }

        public void Activate(bool visible) => stage.Activate(visible);

        public void Dispose() => stage.Dispose();

        string TownSubtitle => $"{map.subtitle}　{stage.Period.Label()}";

        public void Tick(float dt, TownPeriod period)
        {
            if (period != stage.Period)
            {
                stage.SetPeriod(period);
                subtitle.text = TownSubtitle;
                if (options.Q("guideBanner") is VisualElement banner)
                {
                    banner.Q<Label>("guideSubtitle").text = TownSubtitle;
                    banner.MarkDirtyRepaint();
                }
            }
            RefreshStamina();
            stage.Frame(dt, plaza);
            if (!plaza || !(layout.width > 0))
                return;
            for (int i = 0; i < shops.Length; i++)
            {
                if (shops[i] == null)
                    continue;
                var area = stage.Project(map.facilities[i].area);
                var target = shops[i].style;
                target.left = area.x * layout.width;
                float centre = area.center.x * layout.width;
                float margin = 70;
                var sign = shops[i][0];
                sign.style.left = Mathf.Clamp(centre, margin, layout.width - margin) - centre;
                sign.style.visibility =
                    centre < -8 || centre > layout.width + 8
                        ? Visibility.Hidden
                        : Visibility.Visible;
                target.top = area.y * layout.height;
                target.width = area.width * layout.width;
                target.height = area.height * layout.height;
            }
            for (int i = 0; i < residents.Length; i++)
            {
                Rect bounds = stage.Bounds(i);
                float width = Mathf.Max(78, bounds.width * layout.width);
                var style = residents[i].style;
                style.left = bounds.center.x * layout.width - width / 2;
                style.top = bounds.y * layout.height - 50;
                style.width = width;
                style.height = bounds.height * layout.height + 56;
            }
        }

        public void Insets(float top, float bottom, float left, float right)
        {
            safe.style.marginTop = top;
            safe.style.marginBottom = bottom;
            safe.style.marginLeft = left;
            safe.style.marginRight = right;
        }

        static VisualElement Box(VisualElement parent, string id)
        {
            var element = new VisualElement { name = id, pickingMode = PickingMode.Ignore };
            parent.Add(element);
            return element;
        }

        static Label Text(VisualElement parent, string text, string id)
        {
            var label = new Label(text) { name = id, pickingMode = PickingMode.Ignore };
            parent.Add(label);
            return label;
        }

        static Button Choice(VisualElement parent, string id, string caption, Action action)
        {
            var button = new Button(action) { name = id, text = caption };
            parent.Add(button);
            return button;
        }

        void Icon(VisualElement parent, int index, int size, bool clothing = false)
        {
            if (!clothing && index == (int)WeaponKind.Hammer)
            {
                var hammer = DrawIcon(
                    parent,
                    size,
                    Resources.Load<Texture2D>("Art/ForgedHammer"),
                    new Rect(0, 0, 1, 1)
                );
                hammer.style.rotate = new Rotate(Angle.Degrees(32));
                return;
            }
            // Measured cell boundaries exclude the sword point and shield in adjacent cells.
            float[] edgesX = { 0, .342f, .665f, 1 };
            float[] edgesY = { 0, .325f, .648f, 1 };
            int col = index % 3,
                row = index / 3;
            var texture = clothing ? outfit : icons;
            var rect = clothing
                ? new Rect(col / 3f, row / 2f, 1 / 3f, .5f)
                : Rect.MinMaxRect(edgesX[col], edgesY[row], edgesX[col + 1], edgesY[row + 1]);
            DrawIcon(parent, size, texture, rect);
        }

        static VisualElement DrawIcon(VisualElement parent, int size, Texture2D texture, Rect rect)
        {
            var icon = Box(parent, "townIcon");
            icon.style.width = icon.style.height = size;
            icon.generateVisualContent += ctx =>
                Quad(ctx, icon.contentRect, Color.white, Color.white, texture, rect);
            return icon;
        }

        void Command(
            VisualElement parent,
            string id,
            string title,
            int icon,
            Action select,
            bool clothing = false
        )
        {
            var button = Choice(parent, id, "", select);
            button.generateVisualContent += TownArt.Trim;
            Icon(button, icon, map.HasTavern ? 38 : 48, clothing);
            Text(button, title, "commandTitle");
        }

        public void RefreshJourney()
        {
            Show(true);
            guide.Plaza(this, map);
        }

        void RefreshSummary()
        {
            var s = bag.Journey;
            journalButton.text =
                s?.Awaiting == true ? "選択待ち"
                : s?.offers?.Length > 0 ? "魔女の店"
                : "探索録";
            journalButton.EnableInClassList(
                "pending",
                s?.Awaiting == true || s?.offers?.Length > 0
            );
            var stats = bag.Stats;
            void Set(string id, string value) => menu.Q<Label>(id).text = value;
            Set("level", $"Lv. {stats.Level}");
            Set("profession", stats.JobName);
            menu.Q("identity").EnableInClassList("longJob", stats.JobName.Length > 5 && HeroName.Length >= 6);
            Set("townHP", $"HP  {bag.CurrentHp} / {stats.MaxHp}");
            Set("townMP", $"MP  {bag.CurrentMp} / {stats.MaxMp}");
            menu.Q("health").style.width = Length.Percent(100f * bag.CurrentHp / stats.MaxHp);
            menu.Q("mana").style.width = Length.Percent(100f * bag.CurrentMp / stats.MaxMp);
            Set("experience", Growth.ExperienceText(stats));
            menu.Q("expFill").style.width = Length.Percent(Growth.ExperiencePercent(stats));

            if (map.HasTavern)
                RefreshTavern();
            int price = bag.InnCost(map.development);
            bool camping = price > bag.Gold;
            restButton.SetEnabled(price > 0);
            restName.text = camping ? "野宿" : "宿屋";
            restPrice.text = camping ? "HPのみ" : $"{price} G";
            restPrice.style.display = price > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            for (int i = 0; i < shops.Length; i++)
            {
                var site = map.facilities[i];
                if (site.service != TownLayout.Service.Inn)
                    continue;
                shops[i].Q<Label>("shopSign").text =
                    camping ? "野宿 <size=24>HPのみ</size>"
                    : price > 0 ? $"{site.caption} <size=24>{price}G</size>"
                    : site.caption;
            }
        }

        void Rest()
        {
            if (!plaza)
                return;
            int price = bag.InnCost(map.development);
            if (price == 0)
            {
                Home("HP・MPはすでに全快している。");
                return;
            }
            if (bag.Gold < price && bag.CurrentHp == bag.Stats.MaxHp)
            {
                Home($"MPを回復するには宿代が {price} G 必要だ。");
                return;
            }
            int paid = bag.Rest();
            if (paid < 0)
            {
                Home("宿代の支払いを確認できませんでした。");
                return;
            }
            cue("Rest");
            Home(
                paid > 0
                    ? $"宿屋で休んだ。HP・MPが全回復！　−{paid} G\n{MarketCatalog.Shared.Find(Id).owner.Name()}の国庫に {paid} G"
                    : "野宿した。HPが全回復した。"
            );
        }

        public void Return(
            Duel battle,
            PlayerStats before,
            long startGold,
            int wins,
            string note = null
        )
        {
            beforeLevelUp = null;
            if (wins == 0)
            {
                Home(
                    battle.Escaped ? "敵を振り切り、街に戻った。" : "敗北した。HP 1 で街に戻った。"
                );
                return;
            }
            var stats = bag.Stats;
            string exp = before.IsMaxLevel
                ? "EXP MAX"
                : $"{stats.Experience - before.Experience} EXP";
            string result = wins == 1 && battle.Rival == 0 ? "勝利！" : $"{wins} 勝";
            FieldLayout unlocked = null;
            if (battle.Foe.QuestId != null && battle.Rival == 0)
            {
                var hunt = map.quests.Find(battle.Foe.QuestId);
                var site = map.FindField(hunt.routeId);
                result = "討伐達成！";
                if (site.requiredQuest == hunt.id)
                {
                    unlocked = site;
                    result += $"　{site.title}を解放しました。";
                }
                if (hunt.Item != null)
                    result += $"　報酬品　{hunt.Item.Name}";
                result += "\n";
            }
            string notice =
                $"{result}　{bag.Gold - startGold} G　{exp}　ジョブPT +{stats.Training.Earned - before.Training.Earned}";
            if (stats.Level > before.Level || stats.Training.Level > before.Training.Level)
                notice += "\n";
            if (stats.Level > before.Level)
            {
                beforeLevelUp = before;
                notice += $"Lv. {before.Level} → {stats.Level}";
            }
            if (stats.Training.Level > before.Training.Level)
            {
                notice += (stats.Level > before.Level ? "　" : "")
                    + $"ジョブLv. {before.Training.Level} → {stats.Training.Level}";
                if (stats.JobName != before.JobName)
                    notice += $"\n{stats.JobName}に昇格！";
            }
            Home(note == null ? notice : $"{notice}\n{note}", unlocked);
        }

        void Home(string notice = "", FieldLayout unlocked = null)
        {
            Show(true);
            message.text = notice;
            message.style.display = notice == "" ? DisplayStyle.None : DisplayStyle.Flex;
            guide.Plaza(this, map, unlocked);
        }

        void Show(bool home, Texture2D actor = null, Rect? crop = null)
        {
            guide.Hide();
            plaza = home;
            townGuide.focusable = home;
            townGuide.pickingMode = home ? PickingMode.Position : PickingMode.Ignore;
            townGuide.EnableInClassList("canRead", home);
            RemoveFromClassList("viewGuide");
            EnableInClassList("largeWallet", bag.Gold >= 1000000);
            titleButton.style.display = home ? DisplayStyle.Flex : DisplayStyle.None;
            travelButton.style.display =
                home && MarketCatalog.Shared.towns.Length > 1
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            RemoveFromClassList("viewStatus");
            RemoveFromClassList("viewCareer");
            RemoveFromClassList("destinations");
            RemoveFromClassList("viewTavern");
            wallet.text = $"{bag.Gold:N0} G";
            field.style.display = home ? DisplayStyle.Flex : DisplayStyle.None;
            if (home)
                RefreshSummary();
            menu.style.display = home ? DisplayStyle.Flex : DisplayStyle.None;
            message.style.display = DisplayStyle.None;
            options.Clear();
            RemoveFromClassList("viewGear");
            RemoveFromClassList("viewTravel");
            options.style.display = home ? DisplayStyle.None : DisplayStyle.Flex;
            speaker = actor;
            speakerCrop = crop ?? new Rect(0, 0, 1, 1);
            EnableInClassList("conversation", speaker != null);
            portrait.style.display = speaker ? DisplayStyle.Flex : DisplayStyle.None;
            portrait.MarkDirtyRepaint();
        }

        void People()
        {
            Show(false);
            Text(options, "誰と話そう？", "panelTitle");
            VisualElement list = options;
            if (map.residents.Length > 3)
            {
                list = new ScrollView(ScrollViewMode.Vertical) { name = "roster" };
                options.Add(list);
            }
            for (int i = 0; i < map.residents.Length; i++)
            {
                int id = i;
                var button = Choice(list, "person" + id, "", () => Talk(id, 0));
                button.AddToClassList("resident");
                var bust = Box(button, "bust");
                bust.generateVisualContent += ctx =>
                    Quad(
                        ctx,
                        bust.contentRect,
                        Color.white,
                        Color.white,
                        map.residents[id].portrait,
                        new Rect(.2f, .003f, .6f, .60f)
                    );
                Text(button, map.residents[i].caption, "residentName");
            }
            Choice(options, "back", "広場に戻る", () => Home());
        }

        void Talk(int id, int line)
        {
            Show(false, map.residents[id].portrait);
            Text(options, map.residents[id].caption, "panelTitle");
            Text(options, map.residents[id].Line(line, stage.Period), "dialogue");
            var actions = Box(options, "answers");
            Choice(actions, "back", "広場に戻る", () => Home());
            if (line + 1 < map.residents[id].dialogue.Length)
                Choice(actions, "more", "続きを聞く", () => Talk(id, line + 1));
            else
                Choice(actions, "people", "他の人と話す", People);
        }
    }
}
