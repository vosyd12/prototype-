using UnityEngine;
using UnityEngine.UI;

namespace MallowSpellpack
{
    // 기존 런타임 UGUI 방식을 유지한다. 프리팹·씬을 재작성하지 않는다.
    public sealed class LevelUpHud : MonoBehaviour
    {
        MallowPrototype world;
        Canvas canvas;
        Font font;
        Font levelFont;
        float fittedScale = -1;
        RectTransform viewport;
        GameObject modal;
        Text levelText, resetText, timerText, previewText, titleText, confirmText;
        Image timerFill;
        Button levelButton, resetButton, confirmButton, rerollButton, deleteButton, excludeButton;
        Text rerollText, deleteText, excludeText;
        readonly Button[] cards = new Button[3];
        readonly Text[] cardText = new Text[3];
        int contentVersion = -1;
        static readonly Color Ink = PrototypeUi.Ink;
        static readonly Color Blue = PrototypeUi.Blue;

        public void Initialize(MallowPrototype owner)
        {
            world = owner;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 20);
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("LevelUpHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            go.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            viewport = Rect("Portrait", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            levelButton = Button("LevelUp", viewport, new Vector2(.5f, 0), new Vector2(222, 592), PrototypeUi.MenuButtonSize,
                () => world.BeginLevelUp(), out levelText);
            resetButton = Button("Redistribute", viewport, new Vector2(.5f, 0), new Vector2(222, 516), PrototypeUi.MenuButtonSize,
                () => world.OpenRedistributionMenu(), out resetText);
            resetText.fontSize = 14;
            levelFont = Font.CreateDynamicFontFromOSFont(new[] { "Arial Rounded MT Bold", "Malgun Gothic", "Arial" }, 16);
            if (levelFont != null)
                levelText.font = levelFont;
            levelText.text = "LEVEL\nUP";
            levelText.rectTransform.sizeDelta = new Vector2(52, 52);
            levelText.fontSize = 16;
            levelText.fontStyle = FontStyle.Bold;
            levelText.lineSpacing = .95f;

            var shade = Rect("CardModal", viewport, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            shade.gameObject.AddComponent<Image>().color = new Color(.04f, .10f, .18f, .86f);
            modal = shade.gameObject;
            var sheet = Rect("SelectionSheet", shade, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(508, 740));
            PrototypeUi.SurfaceStyle(sheet.gameObject.AddComponent<Image>(), PrototypeUi.Surface);
            titleText = Label("Title", sheet, "스킬 선택", new Vector2(0, 318), new Vector2(468, 42), 26);
            titleText.fontStyle = FontStyle.Bold;
            timerText = Label("Timer", sheet, "", new Vector2(0, 268), new Vector2(468, 48), 19);
            timerText.color = PrototypeUi.Muted;
            var track = Rect("TimerTrack", sheet, Vector2.one * .5f, Vector2.one * .5f, new Vector2(0, 232), new Vector2(468, 7));
            PrototypeUi.SurfaceStyle(track.gameObject.AddComponent<Image>(), PrototypeUi.Line);
            var fill = Rect("Timer", track, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(468, 7));
            fill.pivot = new Vector2(0, .5f);
            timerFill = fill.gameObject.AddComponent<Image>();
            PrototypeUi.SurfaceStyle(timerFill, Blue);
            for (int i = 0; i < cards.Length; i++)
            {
                int slot = i;
                cards[i] = Button("Card_" + i, sheet, Vector2.one * .5f,
                    new Vector2((i - 1) * 160, 72), new Vector2(148, 280), () => world.PreviewCard(slot), out cardText[i]);
                cardText[i].fontSize = 18;
            }
            var previewBox = Rect("PreviewBox", sheet, Vector2.one * .5f, Vector2.one * .5f, new Vector2(0, -108), new Vector2(468, 52));
            PrototypeUi.SurfaceStyle(previewBox.gameObject.AddComponent<Image>(), new Color(.88f, .94f, 1f));
            previewText = Label("Preview", previewBox, "", Vector2.zero, new Vector2(446, 46), 16);
            previewText.color = Blue;
            rerollButton = Button("Reroll", sheet, Vector2.one * .5f, new Vector2(-160, -176), new Vector2(148, PrototypeUi.CompactButtonHeight),
                () => world.RerollCards(), out rerollText);
            deleteButton = Button("Delete", sheet, Vector2.one * .5f, new Vector2(0, -176), new Vector2(148, PrototypeUi.CompactButtonHeight),
                () => world.DeleteCard(), out deleteText);
            excludeButton = Button("Exclude", sheet, Vector2.one * .5f, new Vector2(160, -176), new Vector2(148, PrototypeUi.CompactButtonHeight),
                () => world.ExcludeCard(), out excludeText);
            rerollText.fontSize = deleteText.fontSize = excludeText.fontSize = 15;
            rerollText.rectTransform.sizeDelta = deleteText.rectTransform.sizeDelta = excludeText.rectTransform.sizeDelta
                = new Vector2(132, 44);
            confirmButton = Button("Confirm", sheet, Vector2.one * .5f, new Vector2(0, -240), new Vector2(320, PrototypeUi.CompactButtonHeight),
                () => world.ResolveCard(), out confirmText);
            confirmText.text = "선택 확정";
            confirmText.fontSize = 18;
            var hint = Label("Hint", sheet, "선택 중에는 전투 정지\n창을 닫거나 선택을 미룰 수 없습니다", new Vector2(0, -310), new Vector2(468, 44), 16);
            hint.color = PrototypeUi.Muted;
            world.Skills.Changed += Refresh;
            Refresh();
        }

        RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
        Text Label(string name, Transform parent, string value, Vector2 position, Vector2 size, int fontSize)
        {
            var rect = Rect(name, parent, Vector2.one * .5f, Vector2.one * .5f, position, size);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.text = value;
            label.fontSize = fontSize;
            PrototypeUi.TextStyle(label);
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }
        Button Button(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size,
            UnityEngine.Events.UnityAction action, out Text text)
        {
            var rect = Rect(name, parent, anchor, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            PrototypeUi.SurfaceStyle(image, Color.white);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            PrototypeUi.ButtonStyle(button);
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            text = Label("Label", rect, "", Vector2.zero, size - new Vector2(16, 12), 19);
            return button;
        }
        void Update()
        {
            if (world == null)
                return;
            PrototypeUi.FitPortrait(canvas, viewport, world.BattleCamera);
            if (!Mathf.Approximately(fittedScale, canvas.scaleFactor))
            {
                fittedScale = canvas.scaleFactor;
                PrototypeUi.FitButtonText(levelText, 16);
            }
            Refresh();
        }
        void Refresh()
        {
            if (world == null || modal == null)
                return;
            SkillProgression progress = world.Skills;
            LevelUpRules rules = world.LevelBalance;
            levelButton.gameObject.SetActive(!world.InventoryOpen);
            resetButton.gameObject.SetActive(!world.InventoryOpen);
            levelButton.interactable = world.CanLevelUp;
            levelButton.GetComponent<Image>().color = levelButton.interactable ? Blue : new Color(.87f, .91f, .95f);
            levelText.color = levelButton.interactable ? new Color(1, .93f, .7f) : PrototypeUi.Muted;
            levelButton.GetComponent<Outline>().effectColor = levelButton.interactable
                ? new Color(.72f, .51f, .16f) : PrototypeUi.ButtonBorder;
            resetText.text = "<size=24>↺</size>\n재분배";
            resetButton.interactable = !world.CombatPaused && !world.InventoryOpen;
            modal.SetActive(progress.Choosing);
            if (!progress.Choosing)
                return;
            float now = Time.unscaledTime;
            bool ready = progress.Ready(rules, now);
            bool inputAllowed = ready && now < progress.SelectionDeadline;
            titleText.text = progress.Redistributing ? $"스킬 재분배 · 남은 {progress.RedistributionRemaining}회" : $"Lv.{progress.Level} · 스킬 선택";
            timerText.text = ready ? $"{Mathf.Max(0, progress.SelectionDeadline - now):0.0}초 후 무작위 선택\n카드 1장을 고르고 아래에서 확정하세요" : "카드를 펼치는 중입니다";
            timerFill.rectTransform.sizeDelta = new Vector2(468 * (ready ? Mathf.Clamp01((progress.SelectionDeadline - now) / LevelUpRules.SelectionSeconds) : 1), 7);
            timerFill.color = ready && progress.SelectionDeadline - now < 1.5f ? new Color(.76f, .27f, .18f) : Blue;
            float t = Mathf.Clamp01((now - progress.ChoiceStarted) / Mathf.Max(.1f, rules.CardEntranceDuration));
            float eased = Mathf.SmoothStep(0, 1, t);
            for (int i = 0; i < cards.Length; i++)
            {
                bool fusion = progress.Cards[i].IsFusion;
                var rect = cards[i].GetComponent<RectTransform>();
                rect.anchoredPosition = new Vector2((i - 1) * 160, 72);
                rect.localScale = Vector3.one * Mathf.Lerp(.12f, 1f, eased) * (fusion ? 1 + Mathf.Sin(t * Mathf.PI) * .08f : 1);
                rect.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp((fusion ? 720f : 360f) * (i == 1 ? -1 : 1), 0, eased));
                cards[i].interactable = inputAllowed;
                cards[i].GetComponent<Image>().color = progress.Selected == i ? new Color(.65f, .88f, 1f)
                    : fusion ? new Color(1, .95f, .77f) : Color.white;
                var outline = cards[i].GetComponent<Outline>();
                outline.effectColor = progress.Selected == i ? Blue : fusion ? new Color(.9f, .53f, .07f) : PrototypeUi.ButtonBorder;
                float border = fusion ? 5 + Mathf.Sin(now * 7) : progress.Selected == i ? 4 : 2.5f;
                outline.effectDistance = new Vector2(border, -border);
            }
            if (contentVersion != progress.Version)
            {
                contentVersion = progress.Version;
                for (int i = 0; i < cards.Length; i++)
                    cardText[i].text = CardDescription(progress.Cards[i]);
            }
            previewText.text = progress.Selected < 0 ? "카드를 눌러 강화 내용을 확인하세요"
                : "<b>선택: " + CardSummary(progress.Cards[progress.Selected]) + "</b>\n확정을 눌러 적용하세요";
            confirmButton.interactable = inputAllowed && progress.Selected >= 0;
            confirmText.text = progress.Selected < 0 ? "카드를 선택하세요" : progress.Cards[progress.Selected].IsGold ? "골드 받기"
                : progress.Cards[progress.Selected].IsFusion ? "합체 확정" : "이 스킬로 강화";
            confirmButton.GetComponent<Image>().color = confirmButton.interactable ? Blue : new Color(.88f, .91f, .95f);
            confirmText.color = confirmButton.interactable ? Color.white : PrototypeUi.Muted;
            rerollText.text = $"<b>재추첨</b>\n{progress.RerollsRemaining}회 남음";
            deleteText.text = rules.CardToolsConfigured ? $"<b>삭제·교체</b>\n{progress.DeletesRemaining}회 남음" : "<b>삭제·교체</b>\n준비 중";
            excludeText.text = rules.CardToolsConfigured ? $"<b>후보 제외</b>\n{progress.ExclusionsRemaining}회 남음" : "<b>후보 제외</b>\n준비 중";
            bool skillSelected = progress.Selected >= 0 && !progress.Cards[progress.Selected].IsGold;
            rerollButton.interactable = inputAllowed && progress.RerollsRemaining > 0;
            deleteButton.interactable = inputAllowed && skillSelected && progress.DeletesRemaining > 0;
            excludeButton.interactable = inputAllowed && skillSelected && progress.ExclusionsRemaining > 0;
        }
        string CardSummary(SkillCard card) => card.IsGold ? $"골드 +{world.LevelBalance.FallbackGold}"
            : card.IsFusion ? "합체 · " + world.Skills.Definitions[card.Skill].Name
            : $"{world.Skills.Definitions[card.Skill].Name} Lv.{world.Skills.Rank(card.Skill)} → Lv.{world.Skills.Rank(card.Skill) + 1}";
        string CardDescription(SkillCard card)
        {
            if (card.IsGold)
                return $"<b>골드</b>\n\n<size=30><b>+{world.LevelBalance.FallbackGold:N0}</b></size>\n\n보유 골드에\n즉시 더합니다";
            if (card.IsFusion)
            {
                FusionRecipe recipe = world.Skills.Recipe(card.Skill);
                string effect = card.Skill == SkillId.FlameWall ? "주변을 두르는\n회전 화염" : "관통 물방울\n주변 번개 방출";
                return $"<color=#985900><b>FUSION · 합체</b></color>\n\n<b>{world.Skills.Definitions[card.Skill].Name}</b>\n\n"
                    + $"{world.Skills.Definitions[recipe.FirstSkill].Name}\n+ {world.Skills.Definitions[recipe.SecondSkill].Name}\n\n{effect}\n\n<size=14>원본 2종 → 합체기 1종\n골드 환급·승계 없음</size>";
            }
            int rank = world.Skills.Rank(card.Skill);
            float basePower = world.BaseSkillPower(card.Skill) * world.Skills.DamageMultiplier(card.Skill);
            float from = rank > 0 ? basePower * world.LevelBalance.Multiplier(rank) : 0;
            float to = basePower * world.LevelBalance.Multiplier(rank + 1);
            string powerLabel = card.Skill == SkillId.WindWall ? "타격당 계수"
                : card.Skill == SkillId.ChainLightning ? "대상당 계수" : "공격력 계수";
            return $"<size=20><b>{world.Skills.Definitions[card.Skill].Name}</b></size>\n{(rank == 0 ? "신규 획득" : $"Lv.{rank} → Lv.{rank + 1}")}\n\n{powerLabel}\n{from * 100:0.#}% →\n<size=27><b>{to * 100:0.#}%</b></size>\n<color=#205FA3>+{(to - from) * 100:0.#}%p</color>\n\n<size=16>최대 Lv.{LevelUpRules.MaxRank}</size>";
        }
        void OnDestroy()
        {
            if (world != null && world.Skills != null)
                world.Skills.Changed -= Refresh;
            if (font != null && font.name != "LegacyRuntime")
                Destroy(font);
            if (levelFont != null && levelFont != font)
                Destroy(levelFont);
        }
    }
}
