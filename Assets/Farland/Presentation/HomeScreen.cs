using System;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.PanelArt;

namespace Farland.Presentation
{
    internal sealed class HomeScreen : VisualElement
    {
        readonly Texture2D painting = Resources.Load<Texture2D>("Art/Journey");
        readonly TownInventory saved;
        readonly Action<bool, string, Country, Element, int> launch;
        readonly VisualElement safe;
        readonly string origin;
        readonly CharacterDefinition hero;
        bool leaving;

        public HomeScreen(
            TownInventory saved,
            string startingTown,
            CharacterDefinition hero,
            Action<bool, string, Country, Element, int> launch
        )
        {
            name = "homeScreen";
            this.hero = hero;
            this.saved = saved;
            this.launch = launch;
            origin =
                MarketCatalog.Shared.Find(startingTown)?.title
                ?? MarketCatalog.Shared.Find(TownLayout.Start).title;
            this.StretchToParentSize();
            styleSheets.Add(Resources.Load<StyleSheet>("Home"));
            generateVisualContent += Background;
            safe = Box(this, "homeSafe");
            safe.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                var r = evt.newRect;
                EnableInClassList("short", r.height < 1110);
                EnableInClassList("wide", r.width > r.height * 1.13f);
            });
            Menu();
        }

        public void Tick(float top, float bottom, float left, float right)
        {
            safe.style.marginTop = top;
            safe.style.marginBottom = bottom;
            safe.style.marginLeft = left;
            safe.style.marginRight = right;
        }

        void Background(MeshGenerationContext ctx)
        {
            Rect r = contentRect;
            if (!painting || r.width <= 0 || r.height <= 0)
                return;
            float aspect = r.width / r.height;
            float ratio = aspect * painting.height / painting.width;
            float w = Mathf.Min(1, ratio),
                h = Mathf.Min(1, 1 / ratio);
            var uv = new Rect((1 - w) * .56f, (1 - h) * .46f, w, h);
            Quad(ctx, r, Color.white, Color.white, painting, uv);
            Quad(
                ctx,
                new Rect(0, 0, r.width, r.height * .33f),
                new Color32(2, 8, 32, 133),
                new Color32(9, 16, 48, 0)
            );
            Quad(
                ctx,
                new Rect(0, r.height * .55f, r.width, r.height * .45f),
                new Color32(7, 13, 31, 0),
                new Color32(3, 9, 26, 233)
            );
        }

        static VisualElement Box(VisualElement parent, string id)
        {
            var item = new VisualElement { name = id, pickingMode = PickingMode.Ignore };
            parent.Add(item);
            return item;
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

        static Button Choice(VisualElement parent, string id, string caption, Action click)
        {
            var button = new Button(click) { name = id, text = caption };
            button.generateVisualContent += TownArt.Trim;
            parent.Add(button);
            return button;
        }

        void Play(bool fresh, string name, Country country, Element personal, int icon)
        {
            if (leaving)
                return;
            leaving = true;
            try
            {
                launch(fresh, name, country, personal, icon);
            }
            finally
            {
                leaving = false;
            }
        }

        void Menu()
        {
            safe.Clear();
            RemoveFromClassList("entering");
            var title = Box(safe, "wordmark");
            Box(title, "titleStar").generateVisualContent += TownArt.Compass;
            Text(title, "farland", "FARLAND");
            var line = Box(title, "subtitleLine");
            Box(line, "leftRule");
            Text(line, "history", "HISTORY II");
            Box(line, "rightRule");

            var actions = Box(safe, "startMenu");
            var resume = Choice(
                actions,
                "resumeGame",
                "",
                () =>
                {
                    if (saved == null)
                        return;
                    if (saved.Registered)
                        Play(
                            false,
                            saved.PlayerName,
                            saved.Allegiance,
                            saved.PersonalElement,
                            saved.IconId
                        );
                    else
                        Registration(false);
                }
            );
            var name = saved == null ? "" : saved.PlayerName;
            var place = MarketCatalog.Shared.Find(saved?.CurrentTown)?.title ?? origin;
            Text(resume, "resumeTitle", "ゲームを再開");
            if (saved != null)
            {
                Box(resume, "resumePortrait").generateVisualContent += new PlayerPortrait(
                    hero,
                    saved.IconId
                ).Draw;
                var detail = Box(resume, "resumeDetail");
                Heraldry.Crest(detail, saved.Allegiance, "resumeShield");
                Text(detail, "resumeName", $"{name}　Lv. {saved.Stats.Level}　{place}");
            }
            else
                Text(resume, "noRecord", "セーブデータがありません");
            resume.SetEnabled(saved != null);
            var start = Choice(actions, "newGame", "新しく始める", () => Registration(true));
            (saved == null ? start : resume).AddToClassList("primary");
            Box(actions, "bottomRule").generateVisualContent += TownArt.Rail;
        }

        void Registration(bool fresh)
        {
            safe.Clear();
            AddToClassList("entering");
            var identity = Box(safe, "identityForm");
            Text(identity, "entryTitle", fresh ? "新しく始める" : "冒険者の登録");
            Box(identity, "entryRule").generateVisualContent += TownArt.Rail;
            Text(
                identity,
                "entryHint",
                fresh
                    ? $"旅立ちの街　{origin}"
                    : "名前・所属・属性を決めて以前の記録を引き継ぎます。"
            );
            var labels = Box(identity, "nameLabels");
            Text(labels, "nameLabel", "名前");
            var limit = Text(labels, "nameLimit", "");
            var input = new TextField
            {
                name = "playerName",
                value = fresh ? "" : saved.PlayerName,
                maxLength = Countries.NameLimit,
                multiline = false,
                hideMobileInput = false,
                autoCorrection = false,
            };
            identity.Add(input);
            Text(identity, "portraitLabel", "アイコンと戦闘時の姿");
            var icons = new PortraitPicker(hero, fresh ? 0 : saved.IconId);
            identity.Add(icons);
            var identityControls = Box(identity, "registrationActions");
            Choice(identityControls, "cancelNewGame", "戻る", Menu);
            var panel = Box(safe, "registration");
            panel.style.display = DisplayStyle.None;
            var next = Choice(
                identityControls,
                "nextProfile",
                "次へ",
                () =>
                {
                    if (!Countries.ValidName(input.value.Trim()))
                        return;
                    input.Blur();
                    identity.style.display = DisplayStyle.None;
                    panel.style.display = DisplayStyle.Flex;
                }
            );
            next.AddToClassList("primary");
            void CheckName()
            {
                string value = input.value.Trim();
                bool valid = Countries.ValidName(value);
                limit.text =
                    value.Length > 0 && !valid
                        ? "日本語・英数字で入力してください"
                        : $"1〜{Countries.NameLimit}文字";
                next.SetEnabled(valid);
            }
            input.RegisterValueChangedCallback(_ => CheckName());
            CheckName();

            Text(panel, "entryTitle", "所属国と属性");
            Box(panel, "entryRule").generateVisualContent += TownArt.Rail;
            Text(panel, "pledgeLabel", "所属国");
            var nations = Box(panel, "pledges");
            Country pledge = fresh ? Country.None : saved.Allegiance;
            var hint = Text(panel, "pledgeHint", "");
            Text(panel, "elementLabel", "プレイヤー属性");
            var elements = Box(panel, "elements");
            Element personal = fresh ? Element.Neutral : saved.PersonalElement;
            var elementHint = Text(panel, "elementHint", "");
            Text(panel, "matchHint", "属性が一致する武器・防具は1.2倍、アクセサリは1.5倍");
            var controls = Box(panel, "registrationActions");
            Choice(
                controls,
                "backToName",
                "戻る",
                () =>
                {
                    panel.style.display = DisplayStyle.None;
                    identity.style.display = DisplayStyle.Flex;
                }
            );
            var confirm = Choice(
                controls,
                "startGame",
                fresh ? "冒険を始める" : "登録して再開",
                () =>
                {
                    var chosen = input.value.Trim();
                    if (
                        !Countries.ValidName(chosen)
                        || !pledge.IsNation()
                        || personal == Element.Neutral
                    )
                        return;
                    if (fresh && saved != null)
                        ConfirmOverwrite(chosen, pledge, personal, icons.Selected, panel);
                    else
                        Play(fresh, chosen, pledge, personal, icons.Selected);
                }
            );
            confirm.AddToClassList("primary");

            void Refresh()
            {
                confirm.SetEnabled(pledge.IsNation() && personal != Element.Neutral);
                hint.text = !pledge.IsNation()
                    ? "所属する国を選んでください。"
                    : $"領地　{Heraldry.Towns(pledge)}";
                elementHint.text =
                    personal == Element.Neutral
                        ? "所属国に関係なく選べます。"
                        : $"選択中　{personal.Name()}属性";
                foreach (var node in nations.Children())
                    node.EnableInClassList("chosen", node.name == "join" + pledge);
                foreach (var node in elements.Children())
                    node.EnableInClassList("chosen", node.name == "affinity" + personal);
            }
            foreach (var country in Countries.All)
            {
                var button = Choice(
                    nations,
                    "join" + country,
                    "",
                    () =>
                    {
                        pledge = country;
                        Refresh();
                    }
                );
                button.AddToClassList("nation");
                button.AddToClassList(country.ToString());
                Heraldry.Crest(button, country, "pledgeShield");
                Text(button, "nationTitle", country.Title());
                Text(button, "nationName", country.Name());
                Text(button, "chosenMark", "選択中");
            }
            foreach (Element element in Enum.GetValues(typeof(Element)))
            {
                if (element == Element.Neutral)
                    continue;
                var button = Choice(
                    elements,
                    "affinity" + element,
                    element.Name(),
                    () =>
                    {
                        personal = element;
                        Refresh();
                    }
                );
                button.AddToClassList("element");
                button.AddToClassList(element.ToString());
            }
            Refresh();
        }

        void ConfirmOverwrite(
            string chosen,
            Country pledge,
            Element personal,
            int icon,
            VisualElement form
        )
        {
            form.style.display = DisplayStyle.None;
            var panel = Box(safe, "overwrite");
            Text(panel, "entryTitle", "セーブデータの上書き");
            Box(panel, "entryRule").generateVisualContent += TownArt.Rail;
            Box(panel, "chosenPortrait").generateVisualContent += new PlayerPortrait(
                hero,
                icon
            ).Draw;
            Text(panel, "newIdentity", $"{chosen}　{pledge.Name()}所属　{personal.Name()}属性");
            Text(
                panel,
                "oldIdentity",
                $"「{saved.PlayerName}」の Lv. {saved.Stats.Level} の記録を上書きします。\n前の冒険には戻れません。三国の国庫は引き継ぎます。"
            );
            var actions = Box(panel, "registrationActions");
            Choice(
                actions,
                "cancelOverwrite",
                "戻る",
                () =>
                {
                    panel.RemoveFromHierarchy();
                    form.style.display = DisplayStyle.Flex;
                }
            );
            Choice(
                actions,
                "confirmOverwrite",
                "上書きして始める",
                () => Play(true, chosen, pledge, personal, icon)
            );
        }
    }
}
