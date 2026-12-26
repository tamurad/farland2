using System;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    // Each topic progresses independently. In particular a rare encounter is never a gate.
    [Flags]
    internal enum RecruitLesson
    {
        None = 0,
        Letter = 1,
        Field = 2,
        Attack = 4,
        Level = 8,
        Mimic = 16,
        Shop = 32,
        Learn = 64,
        Practice = 128,
        Rest = 256,
        Equip = 512,
        Training = 1024,
        Retreat = 2048,
        StarStag = 4096,
        Outfit = 8192,
        Tavern = 16384,
        MarketTour = 32768,
        WeaponStyles = 65536,
        CareerGoal = 131072,
        LevelFifty = 262144,
        JobChange = 524288,

        // Bit 1048576 was the retired apprentice rank tip. Keep the later save bits stable.
        StarterKit = 2097152,
        DoubleBlow = 4194304,
        Career = CareerGoal | LevelFifty | JobChange,
        HuntTips = Outfit | Tavern,
        EncounterTips = Retreat | StarStag,
        All =
            Letter
            | Field
            | Attack
            | Level
            | Mimic
            | Shop
            | Learn
            | Practice
            | Rest
            | Equip
            | Training
            | EncounterTips
            | HuntTips
            | MarketTour
            | WeaponStyles
            | Career
            | StarterKit
            | DoubleBlow,
    }

    // The small cards point to real commands. Only the appointment letter and skip
    // choice take focus. No tutorial button ever buys equipment or spends job points.
    internal sealed partial class RecruitGuide : VisualElement
    {
        readonly TownInventory bag;
        readonly VisualElement bounds;
        VisualElement target,
            pointer,
            frame,
            card,
            cover,
            avoid,
            gearBanner,
            travelLedger,
            profileArt,
            battleFooter;
        public bool DialogOpen => cover != null;
        public bool ShowingTip => card != null;
        RecruitLesson topic;
        Action afterClose;
        bool alignTop;
        readonly Texture2D advisor;

        enum Mood
        {
            Welcome,
            Concern,
            Celebration,
            Advice,
        }

        public RecruitGuide(TownInventory inventory)
        {
            bag = inventory;
            name = "recruitGuide";
            pickingMode = PickingMode.Ignore;
            this.StretchToParentSize();
            // Old saves and completed guides must not depend on optional tutorial assets.
            if (!inventory.HasTutorial)
                return;
            var sheet = Resources.Load<StyleSheet>("Recruit");
            if (!sheet)
            {
                Debug.LogWarning("Recruit.uss が未ロードのため、今回は案内を表示せずに続けます。");
                return;
            }
            styleSheets.Add(sheet);
            advisor = Resources.Load<Texture2D>("Art/RecruitAdvisor");
            bounds = Box(this, "guideSafe");
            bounds.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                EnableInClassList("shortGuide", evt.newRect.height < 1050);
                Position();
            });
        }

        static VisualElement Box(VisualElement parent, string id)
        {
            var view = new VisualElement { name = id, pickingMode = PickingMode.Ignore };
            parent.Add(view);
            return view;
        }

        static Label Text(VisualElement parent, string id, string caption)
        {
            var label = new Label(caption)
            {
                name = id,
                pickingMode = PickingMode.Ignore,
                enableRichText = false,
            };
            parent.Add(label);
            return label;
        }

        static Button ActionButton(VisualElement parent, string id, string caption, Action click)
        {
            var button = new Button(click) { name = id, text = caption };
            parent.Add(button);
            return button;
        }

        public void Tick(float top, float bottom, float left, float right)
        {
            if (bounds == null || (card == null && cover == null))
                return;
            bounds.style.top = top;
            bounds.style.bottom = bottom;
            bounds.style.left = left;
            bounds.style.right = right;
            Position();
        }

        public void Hide()
        {
            battleFooter?.RemoveFromClassList("guided");
            if (travelLedger != null)
            {
                travelLedger.style.minHeight = StyleKeyword.Null;
                travelLedger.style.opacity = StyleKeyword.Null;
                travelLedger = null;
            }
            if (gearBanner != null)
            {
                gearBanner.style.minHeight = StyleKeyword.Null;
                gearBanner.style.opacity = StyleKeyword.Null;
            }
            if (profileArt != null)
            {
                profileArt.style.marginTop = StyleKeyword.Null;
                profileArt.style.minHeight = StyleKeyword.Null;
                profileArt = null;
            }
            target = pointer = frame = card = cover = avoid = gearBanner = battleFooter = null;
            afterClose = null;
            topic = RecruitLesson.None;
            bounds?.Clear();
            RemoveFromClassList("dimming");
            pickingMode = PickingMode.Ignore;
        }

        VisualElement Dialog(string id)
        {
            AddToClassList("dimming");
            pickingMode = PickingMode.Position;
            cover = Box(bounds, id);
            cover.AddToClassList("guideDialog");
            cover.pickingMode = PickingMode.Position;
            cover.generateVisualContent += TownArt.Trim;
            return cover;
        }

        // The four expressions are drawn from the same portrait sheet, in reading order.
        void Portrait(VisualElement parent, Mood mood)
        {
            if (!advisor)
                return;
            var face = Box(parent, "advisorIcon");
            face.AddToClassList("mood" + mood);
            int cell = (int)mood;
            var crop = new Rect((cell % 2) * .5f, (cell / 2) * .5f, .5f, .5f);
            face.generateVisualContent += ctx => TownArt.Portrait(ctx, advisor, crop);
        }

        // The appointment and bestiary awards share the player's own monarch.
        internal static void King(VisualElement parent, Country country)
        {
            var kings = Resources.Load<Texture2D>("Art/Kings");
            if (!kings || !country.IsNation())
                return;
            var speaker = Box(parent, "king");
            var portrait = Box(speaker, "kingIcon");
            portrait.AddToClassList("king" + country);
            var crop = new Rect(((int)country - 1) / 3f, 0, 1f / 3f, 1);
            portrait.generateVisualContent += ctx => TownArt.Portrait(ctx, kings, crop);
            Text(speaker, "kingTitle", "国王");
        }

        public void Letter(string fieldName, Action openTown)
        {
            Hide();
            if (bounds == null)
                return;
            var sheet = Dialog("letter");
            var country = bag.Allegiance;
            Heraldry.Crest(sheet, country, "commissionCrest");
            Text(sheet, "commissionCountry", country.Title() + "　" + country.Name());
            Text(sheet, "commissionTitle", "剣士任命状");
            Box(sheet, "commissionRule").generateVisualContent += TownArt.Rail;
            Text(sheet, "commissionName", bag.PlayerName + " 殿");
            var briefing = Box(sheet, "commissionBriefing");
            King(briefing, country);
            Text(
                briefing,
                "commissionBody",
                $"今日から君は{country.Name()}の剣士だ。\nこの支度金で装備を整え、\n{fieldName}で腕を磨いてほしい。"
            );
            var reward = Box(sheet, "allowance");
            Text(reward, "allowanceTitle", "旅立ちの支度金");
            Text(reward, "allowanceAmount", $"＋{Countries.StartingGold:N0} G");
            Text(sheet, "allowanceNote", "支度金は所持金に加わりました。");
            var accept = ActionButton(
                sheet,
                "acceptLetter",
                "支度を始める",
                () =>
                {
                    bag.Complete(RecruitLesson.Letter);
                    Hide();
                    openTown();
                }
            );
            accept.AddToClassList("positive");
            accept.generateVisualContent += TownArt.Trim;
            ActionButton(sheet, "skipGuide", "チュートリアルをスキップ", SkipAll)
                .AddToClassList("subtle");
        }

        void SkipAll()
        {
            usedSkill = retryRetreat = false;
            bag.Complete(RecruitLesson.All);
            Hide();
        }

        void SkipMenu()
        {
            if (cover != null)
                return;
            card.style.display = DisplayStyle.None;
            frame.style.display = DisplayStyle.None;
            pointer.style.display = DisplayStyle.None;
            var sheet = Dialog("skipMenu");
            Portrait(sheet, Mood.Advice);
            Text(sheet, "skipTitle", "剣士の手引き");
            Box(sheet, "commissionRule").generateVisualContent += TownArt.Rail;
            Text(
                sheet,
                "skipBody",
                "どの案内をスキップしますか？\n所持金も覚えた技も、そのままですよ。"
            );
            ActionButton(sheet, "skipLesson", "この説明だけスキップ", Acknowledge)
                .AddToClassList("positive");
            ActionButton(sheet, "skipGuide", "以降の案内をすべてスキップ", SkipAll);
            ActionButton(
                    sheet,
                    "keepGuide",
                    "説明に戻る",
                    () =>
                    {
                        cover.RemoveFromHierarchy();
                        cover = null;
                        RemoveFromClassList("dimming");
                        pickingMode = PickingMode.Ignore;
                        card.style.display = DisplayStyle.Flex;
                        frame.style.display = DisplayStyle.Flex;
                        pointer.style.display = DisplayStyle.Flex;
                    }
                )
                .AddToClassList("subtle");
        }

        void Acknowledge()
        {
            var next = afterClose;
            bag.Complete(topic);
            Hide();
            next?.Invoke();
        }

        void Tip(
            RecruitLesson lesson,
            VisualElement aim,
            string title,
            string message,
            Action next = null,
            bool encounters = false,
            bool atTop = false,
            Mood mood = Mood.Advice
        )
        {
            Hide();
            if (
                bounds == null
                || aim == null
                || (lesson != RecruitLesson.None && !bag.Needs(lesson))
            )
                return;
            topic = lesson;
            target = aim;
            // Leave the character's HP, MP and EXP visible above the town commands.
            if (aim.parent?.name is "mapPaper" or "mapActions")
                travelLedger = aim.GetFirstAncestorOfType<TownScreen>()?.Q("treasuries");
            else if (aim.parent?.name == "townMenu")
                avoid = aim.parent.parent.Q("townStats");
            else if (aim.name == "grassland")
                avoid = aim.parent.Q("fieldHeading");
            else if (aim.parent?.name == "gearFilters")
                gearBanner = aim.GetFirstAncestorOfType<TownScreen>()?.Q("gearBanner");
            else if (aim.parent?.name == "gearActions")
                gearBanner = aim.parent.parent.Q("gearBanner");
            else if (aim.parent?.name is "statusActions" or "abilityBook")
            {
                var town = aim.GetFirstAncestorOfType<TownScreen>();
                profileArt = town?.Q("jobPortrait") ?? town?.Q("statusPortrait");
            }
            // A lesson temporarily occupies the battle message area. Keep the
            // layout in place so that the buttons do not jump between turns.
            if (aim.parent?.name is "commands" or "endActions")
            {
                battleFooter = aim.parent.parent;
                battleFooter.AddToClassList("guided");
            }
            afterClose = next;
            alignTop = atTop;
            frame = Box(bounds, "lessonFrame");
            frame.generateVisualContent += TownArt.Trim;
            pointer = Box(bounds, "lessonPointer");
            pointer.generateVisualContent += DrawPointer;
            card = Box(bounds, "lessonTip");
            card.pickingMode = PickingMode.Position;
            card.style.visibility = Visibility.Hidden;
            frame.style.visibility = pointer.style.visibility = Visibility.Hidden;
            card.generateVisualContent += TownArt.Trim;
            Portrait(card, mood);
            card.EnableInClassList("caution", lesson == RecruitLesson.Retreat);
            var speech = Box(card, "lessonSpeech");
            var header = Box(speech, "lessonHeader");
            Text(header, "lessonTitle", title);
            if (next != null)
                ActionButton(header, "dismissLesson", "確認", Acknowledge)
                    .AddToClassList("positive");
            ActionButton(header, "lessonSkip", "スキップ", SkipMenu).AddToClassList("subtle");
            Text(speech, "lessonText", message);
            if (encounters)
            {
                Encounter(speech, Species.Mimic, 25);
                Encounter(speech, Species.StarStag, 50);
            }
            card.RegisterCallback<GeometryChangedEvent>(_ => Position());
        }

        static void Encounter(VisualElement parent, Species species, int odds)
        {
            var foe = Opponent.Find(species);
            var row = Box(parent, "encounterRow");
            var art = MonsterArt.Load(species);
            if (art?.Atlas)
            {
                var icon = Box(row, species == Species.Mimic ? "lessonMimic" : "lessonStag");
                icon.generateVisualContent += ctx =>
                {
                    var uv = art.Frame(0);
                    float ratio = uv.width * art.Atlas.width / (uv.height * art.Atlas.height);
                    var r = icon.contentRect;
                    float w = Mathf.Min(r.width, r.height * ratio);
                    PanelArt.Quad(
                        ctx,
                        new Rect(r.center.x - w / 2, r.center.y - w / ratio / 2, w, w / ratio),
                        Color.white,
                        Color.white,
                        art.Atlas,
                        uv
                    );
                };
            }
            Text(row, "encounterName", $"{foe.Name}  1/{odds}");
            var reward =
                species == Species.Mimic
                    ? $"{foe.Experience:N0} EXP・{Opponent.MimicMinGold / 10000m:0.##}万〜{Opponent.MimicMaxGold / 10000m:0.##}万 G"
                    : $"{foe.Experience:N0} EXP・{foe.Gold:N0} G";
            Text(row, "encounterPrize", reward);
        }

        static void DrawPointer(MeshGenerationContext ctx)
        {
            bool up = ctx.visualElement.ClassListContains("pointsUp");
            var pen = ctx.painter2D;
            pen.fillColor = new Color32(255, 221, 116, 255);
            pen.strokeColor = new Color32(90, 49, 19, 255);
            pen.lineWidth = 1.5f;
            pen.BeginPath();
            pen.MoveTo(new Vector2(0, up ? 22 : 0));
            pen.LineTo(new Vector2(18, up ? 1 : 21));
            pen.LineTo(new Vector2(36, up ? 22 : 0));
            pen.LineTo(new Vector2(18, up ? 16 : 6));
            pen.ClosePath();
            pen.Fill();
            pen.Stroke();
        }

        // Use actual panel coordinates. An open guide follows rotations, safe insets
        // and layout changes, and neither its frame nor arrow consumes a tap.
        void Position()
        {
            if (target == null || card == null || cover != null || panel == null)
                return;
            if (target.panel != panel)
            {
                Hide();
                return;
            }
            var safe = bounds.worldBound;
            var rect = target.worldBound;
            float w = card.layout.width,
                h = card.layout.height;
            if (
                !(
                    safe.width > 0
                    && safe.height > 0
                    && w > 0
                    && h > 0
                    && rect.width > 0
                    && rect.height > 0
                )
            )
                return;
            rect.position -= safe.position;
            float left = Mathf.Max(4, rect.xMin - 4);
            float top = Mathf.Max(4, rect.yMin - 4);
            float right = Mathf.Min(safe.width - 4, rect.xMax + 4);
            float bottom = Mathf.Min(safe.height - 4, rect.yMax + 4);
            frame.style.left = left;
            frame.style.top = top;
            frame.style.width = Mathf.Max(0, right - left);
            frame.style.height = Mathf.Max(0, bottom - top);
            bool up = top < h + 45 && bottom + h + 42 < safe.height;
            float y =
                up ? bottom + 35
                : alignTop ? 12
                : top - h - 36;
            // The compact shop header is shorter than a wrapped two-line tip.
            // Reserve enough room so all three tabs remain readable and tappable.
            if (gearBanner != null)
            {
                gearBanner.style.minHeight = h + 24;
                // On narrow screens this tip replaces the shopkeeper's greeting.
                gearBanner.style.opacity = gearBanner.worldBound.width < w + 320 ? 0 : 1;
            }
            if (!up && avoid != null)
                y = Mathf.Min(y, avoid.worldBound.yMin - safe.yMin - h - 12);
            // A translation does not remeasure wrapped text when the anchor
            // is on a fractional pixel after a rotation or a screen resize.
            y = Mathf.Clamp(y, 8, Mathf.Max(8, safe.height - h - 8));
            float x = Mathf.Clamp(
                (target.name == "grassland" ? safe.width / 2 : rect.center.x) - w / 2,
                12,
                Mathf.Max(12, safe.width - w - 12)
            );
            // The temporary map lesson replaces only the treasury summary.
            // Keep the pins, the selected town's specialties and both actions tappable.
            if (travelLedger != null && travelLedger.layout.width > 1)
            {
                card.style.maxWidth = Mathf.Min(692, travelLedger.worldBound.width);
                travelLedger.style.opacity = 0;
                travelLedger.style.minHeight = h + 12;
                var center = travelLedger.worldBound.center - safe.position;
                x = center.x - w * .5f;
                y = center.y - h * .5f;
                up = center.y > rect.center.y;
            }
            // The wide status and skill screens put the stats and all prices
            // to the right of the portrait. Keep that column completely clear.
            bool besideBook = profileArt != null && safe.width >= 1190 && safe.width > safe.height;
            if (profileArt != null)
            {
                profileArt.style.marginTop = besideBook ? h + 20 : StyleKeyword.Null;
                profileArt.style.minHeight = besideBook ? 150 : StyleKeyword.Null;
            }
            card.EnableInClassList("besideBook", besideBook);
            card.style.translate = besideBook ? new Translate(12, 12) : new Translate(x, y);
            pointer.style.left = Mathf.Clamp(rect.center.x - 18, 4, safe.width - 40);
            pointer.style.top = up ? bottom + 7 : top - 28;
            pointer.EnableInClassList("pointsUp", up);
            card.style.visibility =
                frame.style.visibility =
                pointer.style.visibility =
                    Visibility.Visible;
        }
    }
}
