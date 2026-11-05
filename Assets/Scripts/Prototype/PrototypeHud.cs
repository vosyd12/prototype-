using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MallowSpellpack
{
    public sealed partial class PrototypeHud : MonoBehaviour
    {
        MallowPrototype world;
        Canvas canvas;
        Font font;
        RectTransform viewport;
        Text nickname, status, progress, stageStatus, message;
        Image hpFill, stageFill;
        readonly Button[] skillButtons = new Button[LevelUpRules.ActiveSlots];
        readonly Text[] skillLabels = new Text[LevelUpRules.ActiveSlots];
        readonly Button[] automaticButtons = new Button[LevelUpRules.ActiveSlots];
        readonly Text[] automaticLabels = new Text[LevelUpRules.ActiveSlots];
        readonly RectTransform[] gutters = new RectTransform[4];
        Button inventoryButton, skillsMenuButton;
        GameObject shade, inventoryPanel, skillsPanel, resetPanel, activeMenu, permanentPanel;
        private Text permanentWallet;
        private Text permanentPreview, permanentCost;
        private ScrollRect permanentPreviewScroll;
        private bool attributeSelected;
        private UpgradeStat selectedAttribute = UpgradeStat.Strength;
        private int shownPermanentVersion = -1, shownPermanentGold = -1, shownPermanentInventory = -1;
        private float shownPermanentScale = -1;
        private UpgradeStat shownAttribute = UpgradeStat.Attack;
        private bool permanentCanBuy;
        private readonly Text[] permanentLabels = new Text[10];
        private readonly Button[] permanentButtons = new Button[10];
        private Button permanentMenuButton;
        Text inventoryStats, inventoryDetails, pageText, drawText, drawWallet, skillWallet, resetSummary;
        Button previousPage, nextPage, drawButton, removeButton, resetConfirm, sellButton;
        private int resetMode, saleItem;
        RectTransform boardViewport, boardContent, storageArea;
        ScrollRect boardScroll;
        readonly Dictionary<Vector2Int, Image> cells = new Dictionary<Vector2Int, Image>();
        readonly HashSet<Vector2Int> unlockCandidates = new HashSet<Vector2Int>();
        readonly Dictionary<int, InventoryItemMotion> itemMotions = new Dictionary<int, InventoryItemMotion>();
        private Vector2Int boardOrigin;
        private Vector2Int? revealCell;
        readonly List<GameObject> ownedRows = new List<GameObject>();
        readonly Dictionary<int, Image> boardTiles = new Dictionary<int, Image>();
        readonly Dictionary<int, Image> storageTiles = new Dictionary<int, Image>();
        readonly Dictionary<int, Text> storageChecks = new Dictionary<int, Text>();
        readonly List<EquipmentItem> stored = new List<EquipmentItem>();
        readonly Text[] skillDescriptions = new Text[7], powerLabels = new Text[7], sizeLabels = new Text[7];
        readonly Button[] powerButtons = new Button[7], sizeButtons = new Button[7];
        Button projectileUpgradeButton;
        Text projectileUpgradeText;
        Button speedUpgradeButton;
        Text speedUpgradeText;
        int selectedItem, inventoryPage, shownVersion = -1, shownPage = -1, draggedId;
        Vector2Int grabCell;
        RectTransform dragGhost;
        Image dragImage;
        float cellSize;
        private InventorySynergyGraphic synergyGraphic;
        bool dragging, draggingFood;
        const int OwnedPerPage = 6;
        private static readonly Vector2 BackpackViewportSize = new Vector2(432, 320);
        public bool InventoryOpen => inventoryPanel != null && inventoryPanel.activeSelf;
        public bool AnyMenuOpen => activeMenu != null && activeMenu.activeSelf;

        public void Initialize(MallowPrototype owner)
        {
            world = owner;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 20);
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("PrototypeHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = 100;
            go.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            if (EventSystem.current == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
            }
            for (int i = 0; i < 4; i++)
            {
                gutters[i] = Rect("Margin_" + i, canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var image = gutters[i].gameObject.AddComponent<Image>();
                image.color = new Color(.84f, .89f, .92f);
                image.raycastTarget = false;
            }
            viewport = Rect("PortraitHUD", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            BuildMain();
            var shadeRect = Rect("MenuShade", viewport, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            shade = shadeRect.gameObject;
            shade.AddComponent<Image>().color = new Color(.04f, .09f, .16f, .65f);
            shade.SetActive(false);
            BuildInventory();
            BuildSkills();
            BuildReset();
            BuildPermanent();
            BuildInventoryTooltip();
            Resize();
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
        Image Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color, bool blocks = false)
        {
            var rect = Rect(name, parent, anchor, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            PrototypeUi.SurfaceStyle(image, color);
            image.raycastTarget = blocks;
            return image;
        }
        Text Label(string name, Transform parent, string value, Vector2 anchor, Vector2 position, Vector2 size, int fontSize = 18, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var rect = Rect(name, parent, anchor, anchor, position, size);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            PrototypeUi.TextStyle(text);
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }
        Button Button(string name, Transform parent, string value, Vector2 anchor, Vector2 position, Vector2 size,
            UnityEngine.Events.UnityAction action, out Text label, bool transparentSurface = false)
        {
            var image = Panel(name, parent, anchor, position, size, Color.white, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            PrototypeUi.ButtonStyle(button, !transparentSurface);
            if (transparentSurface)
                PrototypeUi.AddSurfaceBorder(image, new Color(.15f, .48f, .4f, .72f));
            button.onClick.AddListener(action);
            label = Label("Label", image.transform, value, Vector2.one * .5f, Vector2.zero, size - new Vector2(16, 6));
            return button;
        }
        Image Icon(Transform parent, string id, Vector2 position, Vector2 size)
        {
            var rect = Rect("Icon_" + id, parent, Vector2.one * .5f, Vector2.one * .5f, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = PrototypeIcons.Get(id);
            image.preserveAspect = true;
            image.raycastTarget = false;
            PrototypeUi.IconStyle(image);
            return image;
        }
        void Band(Vector2 center, Vector2 size)
        {
            var rect = Rect("Shell", viewport, Vector2.zero, Vector2.zero, center, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = PrototypeUi.Surface;
            image.raycastTarget = false;
        }
        void BuildMain()
        {
            Band(new Vector2(270, 872), new Vector2(540, 176));
            Band(new Vector2(270, 96), new Vector2(540, 192));
            Band(new Vector2(6, 488), new Vector2(12, 592));
            Band(new Vector2(492, 488), new Vector2(96, 592));
            Vector2 top = new Vector2(.5f, 1), bottom = new Vector2(.5f, 0);
            var header = Panel("Status", viewport, top, new Vector2(0, -82), new Vector2(508, 148), Color.white);
            nickname = Label("Nickname", header.transform, "", Vector2.one * .5f, new Vector2(0, 50), new Vector2(468, 30), 24, TextAnchor.MiddleLeft);
            status = Label("Stats", header.transform, "", Vector2.one * .5f, new Vector2(0, 16), new Vector2(468, 26), 18, TextAnchor.MiddleLeft);
            var hpTrack = Panel("HPTrack", header.transform, Vector2.one * .5f, new Vector2(0, -4), new Vector2(468, 9), PrototypeUi.Line);
            hpFill = Panel("HP", hpTrack.transform, new Vector2(0, .5f), Vector2.zero, new Vector2(468, 9), new Color(.16f, .61f, .44f));
            hpFill.rectTransform.pivot = new Vector2(0, .5f);
            progress = Label("Resources", header.transform, "", Vector2.one * .5f, new Vector2(0, -26), new Vector2(468, 26), 17, TextAnchor.MiddleLeft);
            stageStatus = Label("Stage", header.transform, "", Vector2.one * .5f, new Vector2(0, -50), new Vector2(468, 24), 17, TextAnchor.MiddleLeft);
            var track = Panel("StageTrack", header.transform, Vector2.one * .5f, new Vector2(0, -66), new Vector2(468, 6), PrototypeUi.Line);
            stageFill = Panel("StageProgress", track.transform, new Vector2(0, .5f), Vector2.zero, new Vector2(468, 6), PrototypeUi.Blue);
            stageFill.rectTransform.pivot = new Vector2(0, .5f);
            inventoryButton = Button("Inventory", viewport, "", bottom, new Vector2(222, 744), PrototypeUi.MenuButtonSize, ToggleInventory, out Text bag);
            Icon(inventoryButton.transform, "bag", new Vector2(0, 10), new Vector2(34, 34));
            bag.rectTransform.anchoredPosition = new Vector2(0, -19);
            bag.rectTransform.sizeDelta = new Vector2(64, 22);
            bag.text = "배낭";
            bag.fontSize = 14;
            skillsMenuButton = Button("SkillsMenu", viewport, "", bottom, new Vector2(222, 668), PrototypeUi.MenuButtonSize, OpenSkills, out Text skillMenu);
            Icon(skillsMenuButton.transform, "water", new Vector2(0, 10), new Vector2(32, 32));
            skillMenu.rectTransform.anchoredPosition = new Vector2(0, -19);
            skillMenu.rectTransform.sizeDelta = new Vector2(64, 22);
            skillMenu.text = "스킬 강화";
            skillMenu.fontSize = 14;
            permanentMenuButton = Button("CharacterUpgrades", viewport, "캐릭터\n강화", bottom,
                new Vector2(222, 440), PrototypeUi.MenuButtonSize, OpenPermanent, out Text characterMenu);
            characterMenu.fontSize = 14;
            for (int i = 0; i < skillButtons.Length; i++)
            {
                int slotIndex = i;
                SkillId id = (SkillId)i;
                float x = (i - 2) * 100;
                string buttonName = i == 0 ? "ForwardSkill" : i == 1 ? "AreaSkill" : i == 2 ? "EarthSkill" : "Skill_" + id;
                skillButtons[i] = Button(buttonName, viewport, "", bottom, new Vector2(x, 78), new Vector2(92, 88),
                    () => world.UseSkill(world.Skills.SlotSkill(slotIndex)), out skillLabels[i]);
                skillLabels[i].fontSize = 14;
                Color tint = PrototypeVisuals.ElementColor(world.SkillElement(id));
                skillButtons[i].GetComponent<Image>().color = Color.Lerp(Color.white, tint, .2f);
                automaticButtons[i] = Button("Automatic_" + id, viewport, "", bottom, new Vector2(x, 156), new Vector2(92, 48),
                    () => world.ToggleSkillAutomatic(world.Skills.SlotSkill(slotIndex)), out automaticLabels[i]);
                automaticLabels[i].fontSize = 14;
            }
            message = Label("Message", viewport, "", bottom, new Vector2(0, 14), new Vector2(508, 24), 13);
        }
        GameObject Menu(string name, string title, float height)
        {
            var panel = Panel(name, viewport, Vector2.one * .5f, Vector2.zero, new Vector2(508, height), PrototypeUi.Surface, true);
            Label("Title", panel.transform, "<b>" + title + "</b>", new Vector2(.5f, 1), new Vector2(-34, -30), new Vector2(380, 40), 24, TextAnchor.MiddleLeft);
            Button("Close", panel.transform, "×", new Vector2(1, 1), new Vector2(-43, -30), new Vector2(64, PrototypeUi.CompactButtonHeight), CloseInventory, out Text close);
            close.fontSize = 26;
            panel.gameObject.SetActive(false);
            return panel.gameObject;
        }
        void BuildInventory()
        {
            inventoryPanel = Menu("InventoryPanel", "배낭", 840);
            Transform root = inventoryPanel.transform;
            inventoryStats = Label("InventoryStats", root, "", new Vector2(.5f, 1), new Vector2(0, -76), new Vector2(468, 40), 18);
            boardViewport = Rect("BoardViewport", root, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -260), BackpackViewportSize);
            PrototypeUi.SurfaceStyle(boardViewport.gameObject.AddComponent<Image>(), new Color(.15f, .22f, .24f));
            boardViewport.gameObject.AddComponent<RectMask2D>();
            boardContent = Rect("Board", boardViewport, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.zero);
            boardContent.pivot = new Vector2(0, 1);
            boardScroll = boardViewport.gameObject.AddComponent<ScrollRect>();
            boardScroll.viewport = boardViewport;
            boardScroll.content = boardContent;
            boardScroll.movementType = ScrollRect.MovementType.Clamped;
            boardScroll.scrollSensitivity = 28;
            AddScrollIndicator(boardScroll, boardViewport, new Vector2(210, 0), new Vector2(4, 304), true);
            AddScrollIndicator(boardScroll, boardViewport, new Vector2(0, -154), new Vector2(416, 4), false);
            inventoryDetails = Label("Details", root, "", new Vector2(.5f, 1), new Vector2(0, -446), new Vector2(468, 40), 16);
            removeButton = Button("Remove", root, "↩", new Vector2(.5f, 1), new Vector2(-198, -496), new Vector2(48, PrototypeUi.CompactButtonHeight),
                () => { world.RemoveEquipment(selectedItem); Refresh(); }, out Text removeLabel);
            removeLabel.fontSize = 26;
            Button("Deselect", root, "×", new Vector2(.5f, 1), new Vector2(198, -496), new Vector2(48, PrototypeUi.CompactButtonHeight),
                () => { HideInventoryTooltip(); selectedItem = 0; Refresh(); }, out Text deselectLabel);
            deselectLabel.fontSize = 26;
            sellButton = Button("Sell", root, "판매 +10 G", new Vector2(.5f, 1), new Vector2(0, -496), new Vector2(212, PrototypeUi.CompactButtonHeight),
                () => { saleItem = selectedItem; resetMode = 2; OpenMenu(resetPanel); }, out _);
            var storage = Panel("Storage", root, new Vector2(.5f, 1), new Vector2(0, -634), new Vector2(472, 168), new Color(.88f, .93f, .97f));
            storageArea = storage.rectTransform;
            Label("StorageTitle", root, "<b>보관함</b>", new Vector2(.5f, 1), new Vector2(0, -536), new Vector2(450, 24), 18);
            previousPage = Button("Previous", root, "이전", new Vector2(.5f, 1), new Vector2(-196, -748), new Vector2(72, PrototypeUi.CompactButtonHeight), () => { inventoryPage--; shownPage = -1; Refresh(); }, out _);
            nextPage = Button("Next", root, "다음", new Vector2(.5f, 1), new Vector2(196, -748), new Vector2(72, PrototypeUi.CompactButtonHeight), () => { inventoryPage++; shownPage = -1; Refresh(); }, out _);
            pageText = Label("Page", root, "", new Vector2(.5f, 1), new Vector2(0, -748), new Vector2(288, 32), 18);
            drawWallet = Label("DrawWallet", root, "", new Vector2(.5f, 1), new Vector2(-120, -802), new Vector2(216, 36), 18);
            drawButton = Button("Draw", root, "", new Vector2(.5f, 1), new Vector2(120, -802), new Vector2(216, PrototypeUi.CompactButtonHeight),
                () => { if (world.DrawEquipment()) { selectedItem = world.Inventory.Items[world.Inventory.Items.Count - 1].Id; inventoryPage = int.MaxValue; } Refresh(); }, out drawText);
        }
        void BuildSkills()
        {
            skillsPanel = Menu("SkillsPanel", "스킬 세부 강화", 760);
            skillWallet = Label("Wallet", skillsPanel.transform, "", new Vector2(.5f, 1),
                new Vector2(0, -76), new Vector2(468, 28), 18);
            Label("ScrollHint", skillsPanel.transform, "위아래로 밀어 스킬과 합체기 강화를 확인하세요", new Vector2(.5f, 1),
                new Vector2(0, -104), new Vector2(460, 22), 16);
            RectTransform listViewport = Rect("SkillListViewport", skillsPanel.transform, new Vector2(.5f, 1),
                new Vector2(.5f, 1), new Vector2(0, -392), new Vector2(472, 552));
            listViewport.gameObject.AddComponent<Image>().color = PrototypeUi.Surface;
            listViewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Rect("SkillList", listViewport, new Vector2(.5f, 1), new Vector2(.5f, 1),
                Vector2.zero, Vector2.zero);
            content.pivot = new Vector2(.5f, 1);
            ScrollRect scroll = listViewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = listViewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28;
            AddScrollIndicator(scroll, listViewport, new Vector2(232, 0), new Vector2(4, 536), true);
            float rowOffset = 0;
            for (int i = 0; i < skillDescriptions.Length; i++)
            {
                int index = i;
                float rowHeight = (SkillId)i == SkillId.ElectricOrb ? 208 : 112;
                var row = Panel("SkillUpgrade_" + i, content, new Vector2(.5f, 1),
                    new Vector2(0, -rowOffset - rowHeight * .5f), new Vector2(472, rowHeight), Color.white);
                rowOffset += rowHeight + 8;
                skillDescriptions[i] = Label("Description", row.transform, "", Vector2.one * .5f,
                    new Vector2(0, rowHeight * .5f - 26), new Vector2(442, 44), 17);
                powerButtons[i] = Button("Damage", row.transform, "", Vector2.one * .5f,
                    new Vector2(-114, rowHeight * .5f - 80), new Vector2(216, PrototypeUi.CompactButtonHeight),
                    () => world.EnhanceSkill((SkillId)index, false), out powerLabels[i]);
                sizeButtons[i] = Button("Size", row.transform, "", Vector2.one * .5f,
                    new Vector2(114, rowHeight * .5f - 80), new Vector2(216, PrototypeUi.CompactButtonHeight),
                    () => world.EnhanceSkill((SkillId)index, true), out sizeLabels[i]);
                powerLabels[i].fontSize = sizeLabels[i].fontSize = 17;
                powerLabels[i].rectTransform.sizeDelta = sizeLabels[i].rectTransform.sizeDelta = new Vector2(200, 46);
                if ((SkillId)i == SkillId.ElectricOrb)
                {
                    projectileUpgradeButton = Button("ProjectileCount", row.transform, "", Vector2.one * .5f,
                        new Vector2(0, -32), new Vector2(442, 40), () => world.EnhanceProjectileCount(), out projectileUpgradeText);
                    projectileUpgradeText.fontSize = 17;
                    speedUpgradeButton = Button("ProjectileSpeed", row.transform, "", Vector2.one * .5f,
                        new Vector2(0, -80), new Vector2(442, 40), () => world.EnhanceElectricSpeed(), out speedUpgradeText);
                    speedUpgradeText.fontSize = 17;
                }
                powerButtons[i].GetComponent<Image>().color = new Color(.87f, .94f, 1f);
                sizeButtons[i].GetComponent<Image>().color = new Color(.96f, .92f, .84f);
            }
            content.sizeDelta = new Vector2(472, rowOffset);
            Label("ResetHint", skillsPanel.transform, "투자 골드 전액 반환", new Vector2(.5f, 0),
                new Vector2(-120, 36), new Vector2(216, 36), 16);
            Button("Reset", skillsPanel.transform, "↺", new Vector2(.5f, 0),
                new Vector2(206, 36), new Vector2(48, PrototypeUi.CompactButtonHeight), OpenReset, out Text skillResetLabel);
            skillResetLabel.fontSize = 28;
        }

        void BuildReset()
        {
            resetPanel = Menu("ResetPanel", "스킬 재분배", 320);
            resetSummary = Label("Summary", resetPanel.transform, "", new Vector2(.5f, 1),
                new Vector2(0, -152), new Vector2(460, 140), 18);
            Button("Cancel", resetPanel.transform, "돌아가기", new Vector2(.5f, 0),
                new Vector2(-119, 36), new Vector2(228, PrototypeUi.CompactButtonHeight), () => { if (resetMode == 0) OpenSkills(); else if (resetMode == 1) OpenPermanent(); else OpenMenu(inventoryPanel); }, out _);
            resetConfirm = Button("Apply", resetPanel.transform, "확정", new Vector2(.5f, 0),
                new Vector2(119, 36), new Vector2(228, PrototypeUi.CompactButtonHeight),
                () => {
                    bool success = resetMode == 0 ? world.ResetSkillEnhancements()
                        : resetMode == 1 ? world.ResetCharacterUpgrades() : world.SellEquipment(saleItem);
                    if (!success) return;
                    if (resetMode == 2) { selectedItem = 0; OpenMenu(inventoryPanel); }
                    else if (resetMode == 1) OpenPermanent(); else OpenSkills();
                }, out _);
        }

        private void BuildPermanent()
        {
            permanentPanel = Menu("PermanentUpgrades", "기본 능력치 강화", 650);
            Button("CharacterReset", permanentPanel.transform, "↺", new Vector2(.5f, 0),
                new Vector2(206, 32), new Vector2(48, PrototypeUi.CompactButtonHeight), () => { resetMode = 1; OpenMenu(resetPanel); }, out Text characterResetLabel);
            characterResetLabel.fontSize = 28;
            permanentWallet = Label("Wallet", permanentPanel.transform, "", new Vector2(.5f, 1),
                new Vector2(0, -76), new Vector2(468, 28), 17);
            Image list = Panel("AttributeList", permanentPanel.transform, new Vector2(.5f, 1), new Vector2(-164, -292), new Vector2(148, 368), Color.white);
            list.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("Attributes", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(list.transform, false);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f, 1);
            content.sizeDelta = new Vector2(136, 640);
            var scroll = list.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = list.rectTransform; scroll.content = content; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            AddScrollIndicator(scroll, list.rectTransform, new Vector2(70, 0), new Vector2(4, 352), true);
            for (int index = 0; index < permanentButtons.Length; index++)
            {
                UpgradeStat stat = PermanentProgression.Purchasable[index];
                permanentButtons[index] = Button("Select_" + stat, content, "", new Vector2(.5f, 1),
                    new Vector2(0, -32 - index * 64), new Vector2(136, 58),
                    () => { if (attributeSelected && selectedAttribute == stat) world.BuyPermanentUpgrade(stat); else { selectedAttribute = stat; attributeSelected = true; } }, out permanentLabels[index]);
                permanentLabels[index].fontSize = 17;
            }
            Image previewSurface = Panel("PreviewBackground", permanentPanel.transform, new Vector2(.5f, 1),
                new Vector2(76, -292), new Vector2(320, 368), new Color(.94f, .97f, 1), true);
            RectTransform previewViewport = Rect("PreviewViewport", previewSurface.transform, Vector2.zero,
                Vector2.one, Vector2.zero, new Vector2(-24, -20));
            previewViewport.gameObject.AddComponent<RectMask2D>();
            permanentPreview = Label("StatPreview", previewViewport, "", new Vector2(0, 1),
                Vector2.zero, new Vector2(296, 348), 18, TextAnchor.UpperLeft);
            permanentPreview.rectTransform.pivot = new Vector2(0, 1);
            permanentPreview.verticalOverflow = VerticalWrapMode.Overflow;
            permanentPreviewScroll = previewSurface.gameObject.AddComponent<ScrollRect>();
            permanentPreviewScroll.viewport = previewViewport;
            permanentPreviewScroll.content = permanentPreview.rectTransform;
            permanentPreviewScroll.horizontal = false;
            permanentPreviewScroll.movementType = ScrollRect.MovementType.Clamped;
            permanentPreviewScroll.scrollSensitivity = 28;
            AddScrollIndicator(permanentPreviewScroll, previewSurface.rectTransform, new Vector2(154, 0), new Vector2(4, 348), true);
            permanentCost = Label("Cost", permanentPanel.transform, "", new Vector2(.5f, 0),
                new Vector2(0, 82), new Vector2(460, 36), 18);
            Label("Persistence", permanentPanel.transform, "선택 후 같은 항목을 다시 누르면 강화",
                new Vector2(.5f, 0), new Vector2(-38, 32), new Vector2(372, 32), 16);
        }

        private void OpenPermanent()
        {
            attributeSelected = false;
            OpenMenu(permanentPanel);
            permanentPreview.rectTransform.anchoredPosition = Vector2.zero;
            permanentPreviewScroll.velocity = Vector2.zero;
        }

        private void AddScrollIndicator(ScrollRect scroll, RectTransform parent, Vector2 position, Vector2 size, bool vertical)
        {
            Image track = Panel(vertical ? "VerticalPosition" : "HorizontalPosition", parent,
                Vector2.one * .5f, position, size, new Color(.22f, .40f, .49f, .14f));
            RectTransform handle = Rect("Handle", track.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image thumb = handle.gameObject.AddComponent<Image>();
            PrototypeUi.SurfaceStyle(thumb, new Color(.12f, .32f, .48f, .7f));
            thumb.raycastTarget = false;
            Scrollbar indicator = track.gameObject.AddComponent<Scrollbar>();
            indicator.handleRect = handle;
            indicator.targetGraphic = thumb;
            indicator.direction = vertical ? Scrollbar.Direction.BottomToTop : Scrollbar.Direction.LeftToRight;
            indicator.interactable = false;
            indicator.transition = Selectable.Transition.None;
            if (vertical)
            {
                scroll.verticalScrollbar = indicator;
                scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            }
            else
            {
                scroll.horizontalScrollbar = indicator;
                scroll.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            }
        }

        private static string StatChange(string name, int current, int next, string unit = "")
        {
            string change = current == next ? "" : $" <color=#176A48>(+{(long)next - current:N0})</color>";
            return $"{name}  {current:N0}{unit} → {next:N0}{unit}{change}\n";
        }

        private static string RangeChange(string name, int min, int max, int nextMin, int nextMax)
        {
            string change = min == nextMin && max == nextMax ? "" : $"\n  <color=#176A48>최소 +{(long)nextMin - min:N0} / 최대 +{(long)nextMax - max:N0}</color>";
            return $"{name}  {min:N0}~{max:N0} → {nextMin:N0}~{nextMax:N0}{change}\n";
        }

        private void RefreshPermanent()
        {
            if (shownPermanentVersion == world.Permanent.Version && shownPermanentGold == world.Gold
                && shownPermanentInventory == world.Inventory.Version && shownAttribute == selectedAttribute
                && Mathf.Approximately(shownPermanentScale, canvas.scaleFactor))
            {
                return;
            }
            bool resetPreview = shownAttribute != selectedAttribute;
            shownPermanentVersion = world.Permanent.Version;
            shownPermanentGold = world.Gold;
            shownPermanentInventory = world.Inventory.Version;
            shownPermanentScale = canvas.scaleFactor;
            shownAttribute = selectedAttribute;
            permanentWallet.text = $"보유 {world.Gold:N0}골드 · 펫 {world.Inventory.PlacedPetCount}/{world.Player.Stats.PetCapacity}";
            for (int index = 0; index < permanentButtons.Length; index++)
            {
                UpgradeStat stat = PermanentProgression.Purchasable[index];
                string name = world.Permanent.Definition(stat).Name;
                permanentLabels[index].text = $"{(stat == selectedAttribute ? "[" + name + "]" : name)}\nLv.{world.Permanent.Level(stat):N0}";
                permanentButtons[index].GetComponent<Image>().color = stat == selectedAttribute ? new Color(.72f, .86f, 1) : Color.white;
            }
            CharacterStatsDto a = world.Player.Stats;
            CharacterStatsDto b = world.Player.CalculateStats(world.Inventory, selectedAttribute);
            permanentPreview.text = "<b>현재 → 강화 후 최종 능력치</b>\n\n"
                + RangeChange("물리", a.PhysicalMinimum, a.PhysicalMaximum, b.PhysicalMinimum, b.PhysicalMaximum)
                + RangeChange("마법", a.MagicalMinimum, a.MagicalMaximum, b.MagicalMinimum, b.MagicalMaximum)
                + StatChange("최대 HP", a.MaxHealth, b.MaxHealth)
                + StatChange("물리 방어", a.PhysicalDefense, b.PhysicalDefense)
                + StatChange("마법 방어", a.MagicalDefense, b.MagicalDefense)
                + StatChange("기본 공속 보너스", a.AttackSpeedPercent, b.AttackSpeedPercent, "%")
                + StatChange("치명타 확률", a.CriticalChance, b.CriticalChance, "%")
                + StatChange("치명타 피해", a.CriticalDamage, b.CriticalDamage, "%")
                + StatChange("고정 피해 차감", a.FlatDamageReduction, b.FlatDamageReduction)
                + StatChange("펫 배치 한도", a.PetCapacity, b.PetCapacity)
                + StatChange("지속력", a.DurationPercent, b.DurationPercent, "%")
                + StatChange("유대", a.PetDamagePercent, b.PetDamagePercent, "%")
                + StatChange("공명", a.SynergyPercent, b.SynergyPercent, "%");
            permanentPreview.rectTransform.sizeDelta = new Vector2(296, Mathf.Max(348, permanentPreview.preferredHeight));
            if (resetPreview)
            {
                permanentPreview.rectTransform.anchoredPosition = Vector2.zero;
                permanentPreviewScroll.velocity = Vector2.zero;
            }
            bool canBuy = world.Permanent.CanBuy(selectedAttribute, world.Gold) && AttributeStats.Different(a, b);
            permanentCanBuy = canBuy;
            long cost = world.Permanent.Cost(selectedAttribute);
            UpgradeDefinitionDto definition = world.Permanent.Definition(selectedAttribute);
            bool capped = definition.MaximumLevel > 0 && world.Permanent.Level(selectedAttribute) >= definition.MaximumLevel;
            permanentCost.text = capped ? "최대 강화 도달" : !AttributeStats.Different(a, b) ? "추가 능력치 증가 없음"
                : world.Gold >= cost ? $"구매 비용 {cost:N0}골드" : $"비용 {cost:N0}골드 · {cost - world.Gold:N0}골드 부족";
        }
        void OpenMenu(GameObject menu)
        {
            if (world.CombatPaused)
                return;
            CancelDrag();
            world.CancelTargeting();
            if (activeMenu != null)
                activeMenu.SetActive(false);
            activeMenu = menu;
            menu.SetActive(true);
            shade.SetActive(true);
            world.RefreshMenuVisibility();
            Refresh();
        }
        public void ToggleInventory()
        {
            if (world.CombatPaused)
                return;
            if (InventoryOpen)
                CloseInventory();
            else
                OpenMenu(inventoryPanel);
        }
        public void OpenSkills() => OpenMenu(skillsPanel);
        public void OpenReset() { resetMode = 0; OpenMenu(resetPanel); }
        public void CloseInventory()
        {
            CancelDrag();
            if (activeMenu != null)
                activeMenu.SetActive(false);
            activeMenu = null;
            shade.SetActive(false);
            world.RefreshMenuVisibility();
        }
        public bool TryToggleAutomaticSkill(Vector2 point)
        {
            if (world.CombatPaused || AnyMenuOpen)
                return false;
            for (int i = 0; i < skillButtons.Length; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(skillButtons[i].GetComponent<RectTransform>(), point))
                {
                    world.ToggleSkillAutomatic(world.Skills.SlotSkill(i));
                    return true;
                }
            return false;
        }
        void Update()
        {
            if (world != null)
            {
                Resize();
                Refresh();
                UpdateInventoryTooltip();
            }
        }
        void Resize()
        {
            PrototypeUi.FitPortrait(canvas, viewport, world.BattleCamera);
            Vector2 min = viewport.anchorMin, max = viewport.anchorMax;
            gutters[0].anchorMin = Vector2.zero;
            gutters[0].anchorMax = new Vector2(min.x, 1);
            gutters[1].anchorMin = new Vector2(max.x, 0);
            gutters[1].anchorMax = Vector2.one;
            gutters[2].anchorMin = new Vector2(min.x, 0);
            gutters[2].anchorMax = new Vector2(max.x, min.y);
            gutters[3].anchorMin = new Vector2(min.x, max.y);
            gutters[3].anchorMax = new Vector2(max.x, 1);
        }
        void Refresh()
        {
            var player = world.Player;
            var skills = world.Skills;
            nickname.text = "<b>" + world.PlayerNickname + "</b>";
            status.text = $"<b>HP {player.Health} / {player.MaxHealth}</b>    공격 {player.Attack} · 방어 {player.Defense}";
            hpFill.rectTransform.sizeDelta = new Vector2(468f * player.Health / player.MaxHealth, 9);
            progress.text = $"<b>Lv. {skills.Level}</b>   경험치 {world.Experience:N0} / {skills.RequiredExperience:N0}   골드 {world.Gold:N0}";
            bool boss = world.Phase == BattlePhase.BossIntro || world.Phase == BattlePhase.BossBattle;
            stageStatus.text = boss ? $"스테이지 {world.Stage} · 보스 {(world.Phase == BattlePhase.BossIntro ? "등장" : "전투")}   HP {(world.Boss != null ? world.Boss.Health : 0)} / {(world.Boss != null ? world.Boss.MaxHealth : 0)}"
                : $"스테이지 {world.Stage}    보스 도전 {world.ProgressKills} / {world.KillGoal}";
            float ratio = boss ? (world.Boss != null ? world.Boss.HealthRatio : 0) : (float)world.ProgressKills / world.KillGoal;
            Vector2 fillAnchor = new Vector2(boss ? .5f : 0, .5f);
            stageFill.rectTransform.anchorMin = stageFill.rectTransform.anchorMax = fillAnchor;
            stageFill.rectTransform.pivot = fillAnchor;
            stageFill.rectTransform.anchoredPosition = Vector2.zero;
            stageFill.rectTransform.sizeDelta = new Vector2(468 * Mathf.Clamp01(ratio), 6);
            stageFill.color = boss ? new Color(.82f, .27f, .21f) : PrototypeUi.Blue;
            message.text = AnyMenuOpen || world.CardSelectionOpen ? "" : world.Message != null && world.Message.StartsWith("스킬 좌클릭:") ? "스킬 클릭: 수동 조준 · 우클릭: 자동 전환" : world.Message;
            bool usable = !world.CombatPaused && !AnyMenuOpen;
            inventoryButton.interactable = skillsMenuButton.interactable = permanentMenuButton.interactable = usable;
            for (int i = 0; i < skillButtons.Length; i++)
            {
                SkillId id = skills.SlotSkill(i);
                if (id == SkillId.None)
                {
                    skillLabels[i].text = "빈 슬롯";
                    skillButtons[i].interactable = automaticButtons[i].interactable = false;
                    automaticLabels[i].text = "—";
                    automaticButtons[i].GetComponent<Image>().color = Color.white;
                    automaticLabels[i].color = PrototypeUi.Muted;
                    continue;
                }
                skillButtons[i].GetComponent<Image>().color = Color.Lerp(Color.white,
                    PrototypeVisuals.ElementColor(world.SkillElement(id)), .2f);
                int rank = skills.Rank(id);
                float remaining = world.SkillRemaining(id);
                bool automatic = world.SkillAutomatic(id);
                bool targeting = world.BoltTargeting && world.TargetedProjectile == id || id == SkillId.FireArea && world.AreaTargeting;
                skillButtons[i].interactable = usable && rank > 0 && remaining <= 0;
                string action = id == SkillId.WaterBolt || id == SkillId.ElectricOrb ? "방향 조준" : id == SkillId.FireArea ? "지역 지정" : id == SkillId.Earthquake ? "전방 시전" : id == SkillId.ChainLightning ? "연쇄 타격" : "주변 회전";
                skillLabels[i].text = $"<b>{skills.Definitions[id].Name}</b>" + (rank == 0 ? "\n카드로 획득" : $"\nLv.{rank} [{i + 1}]\n"
                    + (targeting ? "조준 중" : remaining > 0 ? $"{remaining:0.0}초" : "사용 가능") + "\n" + action);
                automaticButtons[i].interactable = usable && rank > 0;
                automaticLabels[i].text = automatic ? "AUTO 켜짐" : "AUTO 꺼짐";
                automaticLabels[i].color = automatic ? Color.white : PrototypeUi.Ink;
                automaticButtons[i].GetComponent<Image>().color = automatic ? PrototypeUi.Blue : Color.white;
            }
            if (InventoryOpen)
                RefreshInventory();
            if (activeMenu == skillsPanel)
                RefreshSkills();
            if (activeMenu == permanentPanel)
                RefreshPermanent();
            if (activeMenu == resetPanel)
            {
                resetPanel.transform.Find("Title").GetComponent<Text>().text = resetMode == 0 ? "스킬 세부 강화 초기화" : resetMode == 1 ? "캐릭터 강화 초기화" : "아이템 판매";
                long refund = resetMode == 0 ? skills.SpentEnhancementGold : resetMode == 1 ? world.Permanent.Refund : world.ItemSellPrice(saleItem);
                resetSummary.text = resetMode == 0
                    ? $"세부 강화 골드 {refund:N0} 전액 반환\n강화 전 기본 단계로 복귀\n카드 레벨·합체·슬롯·쿨다운 유지"
                    : resetMode == 1 ? $"강화 골드 {refund:N0} 전액 반환\n현재 HP 비율 유지\n초과 펫은 보관함으로 이동"
                    : $"{world.Inventory.Find(saleItem)?.name ?? "판매 불가"}\n판매 금액 {refund:N0} G\n아이템 소멸 · 먹이/정화 추가 보상 없음";
                resetConfirm.interactable = !world.CombatPaused && refund > 0 && refund <= int.MaxValue - (long)world.Gold;
                if (refund > int.MaxValue - (long)world.Gold)
                    resetSummary.text += "\n골드 보유 상한으로 처리할 수 없습니다.";

            }
        }
        void RefreshSkills()
        {
            RefreshProjectileUpgrade();
            var skills = world.Skills;
            skillWallet.text = $"G {world.Gold:N0}";
            for (int i = 0; i < skillDescriptions.Length; i++)
            {
                SkillId id = (SkillId)i;
                int rank = skills.IsActive(id) ? skills.Rank(id) : 0, power = skills.Enhancement(id, false), size = skills.Enhancement(id, true);
                skillDescriptions[i].text = $"<b>{skills.Definitions[id].Name}</b> " + (rank == 0 ? (skills.IsConsumed(id) ? "· 합체 재료로 사용" : SkillProgression.IsFusionSkill(id) ? "· 합체 카드로 획득" : "· 카드로 획득") : $"Lv.{rank}\n피해 계수 {world.SkillPower(id) * 100:0.#}% · 크기 {world.SkillSize(id) * 100:0.#}%");
                if (rank == 0 && SkillProgression.IsFusionSkill(id))
                {
                    FusionRecipe recipe = skills.Recipe(id);
                    skillDescriptions[i].text = $"<b>{skills.Definitions[id].Name}</b> · 합체 카드\n"
                        + $"{skills.Definitions[recipe.FirstSkill].Name} {skills.Rank(recipe.FirstSkill)}/{recipe.RequiredRank} + "
                        + $"{skills.Definitions[recipe.SecondSkill].Name} {skills.Rank(recipe.SecondSkill)}/{recipe.RequiredRank}";
                }
                int powerCost = skills.EnhancementCost(id, false), sizeCost = skills.EnhancementCost(id, true);
                powerLabels[i].text = $"피해 Lv.{power + 1}\n" + (power >= SkillProgression.MaxEnhancement ? "최대 강화" : $"+5% · {powerCost}골드");
                sizeLabels[i].text = $"크기 Lv.{size + 1}\n" + (size >= SkillProgression.MaxEnhancement ? "최대 강화" : $"+5% · {sizeCost}골드");
                powerButtons[i].interactable = !world.CombatPaused && rank > 0 && power < SkillProgression.MaxEnhancement && world.Gold >= powerCost;
                sizeButtons[i].interactable = !world.CombatPaused && rank > 0 && size < SkillProgression.MaxEnhancement && world.Gold >= sizeCost;
            }
        }
        private void RefreshProjectileUpgrade()
        {
            SkillProgression skills = world.Skills;
            int speedLevel = skills.Enhancement(SkillId.ElectricOrb, SkillUpgradeType.Speed);
            int speedLimit = skills.UpgradeLimit(SkillId.ElectricOrb, SkillUpgradeType.Speed);
            int speedCost = skills.EnhancementCost(SkillId.ElectricOrb, SkillUpgradeType.Speed);
            speedUpgradeText.text = $"속도 {skills.ProjectileSpeed(SkillId.ElectricOrb):0.#} · " + (speedLevel >= speedLimit ? "최대 강화" : $"강화 {speedCost}골드 (+1)");
            speedUpgradeButton.interactable = !world.CombatPaused && skills.IsActive(SkillId.ElectricOrb) && speedLevel < speedLimit && world.Gold >= speedCost;
            int level = skills.Enhancement(SkillId.ElectricOrb, SkillUpgradeType.ProjectileCount);
            int limit = skills.UpgradeLimit(SkillId.ElectricOrb, SkillUpgradeType.ProjectileCount);
            int cost = skills.EnhancementCost(SkillId.ElectricOrb, SkillUpgradeType.ProjectileCount);
            projectileUpgradeText.text = $"투사체 {skills.ProjectileCount(SkillId.ElectricOrb)}발 · "
                + (level >= limit ? "최대 강화" : $"+1발 · {cost}골드");
            projectileUpgradeButton.interactable = !world.CombatPaused && skills.IsActive(SkillId.ElectricOrb)
                && level < limit && world.Gold >= cost;
        }
        void RefreshInventory()
        {
            var inventory = world.Inventory;
            inventoryStats.text = $"<b>사용 {inventory.UsedCells} / 81</b>";
            drawText.text = $"장비 뽑기 · {EquipmentCatalog.DrawPrice:N0}골드";
            drawWallet.text = $"G {world.Gold:N0}   ✦ {inventory.ExpansionCredits}";
            drawButton.interactable = !world.CombatPaused && !dragging && world.Gold >= EquipmentCatalog.DrawPrice;
            sellButton.GetComponentInChildren<Text>().text = world.ItemSellPrice(selectedItem) > 0 ? $"판매 +{world.ItemSellPrice(selectedItem)} G" : "판매";
            sellButton.interactable = !world.CombatPaused && !dragging && world.ItemSellPrice(selectedItem) > 0 && world.ItemSellPrice(selectedItem) <= int.MaxValue - world.Gold;
            removeButton.interactable = !world.CombatPaused && !dragging && inventory.IsPlaced(selectedItem);
            if ((shownVersion != inventory.Version || shownPage != inventoryPage) && !dragging)
                RebuildInventory();
            var selected = inventory.Find(selectedItem);
            if (!dragging)
                inventoryDetails.text = selected == null ? ""
                : $"<b>{selected.name}</b>\n" + (inventory.IsPlaced(selected.Id) ? "배치 중" : "보관 중");
            foreach (var tile in boardTiles)
                tile.Value.color = tile.Key == selectedItem ? new Color(.72f, .88f, 1) : Color.white;
            foreach (var tile in storageTiles)
                tile.Value.color = tile.Key == selectedItem ? new Color(.72f, .88f, 1) : Color.white;
            foreach (var check in storageChecks)
                check.Value.gameObject.SetActive(check.Key == selectedItem);
            if (!dragging && synergyGraphic != null)
                synergyGraphic.Show(inventory, cellSize, selectedItem, boardOrigin: boardOrigin);
        }
        private static string ElementLabel(Element element)
        {
            switch (element)
            {
                case Element.Water:
                    return "물";
                case Element.Fire:
                    return "불";
                case Element.Lightning:
                    return "번개";
                case Element.Wind:
                    return "바람";
                case Element.Earth:
                    return "땅";
                default:
                    return "무속성";
            }
        }
        void RebuildInventory()
        {
            HideInventoryTooltip();
            var inventory = world.Inventory;
            for (int i = boardContent.childCount - 1; i >= 0; i--)
            {
                boardContent.GetChild(i).gameObject.SetActive(false);
                Destroy(boardContent.GetChild(i).gameObject);
            }
            foreach (var row in ownedRows)
            {
                row.SetActive(false);
                Destroy(row);
            }
            ownedRows.Clear();
            cells.Clear();
            boardTiles.Clear();
            storageTiles.Clear();
            storageChecks.Clear();
            itemMotions.Clear();
            stored.Clear();
            foreach (var item in inventory.Items)
                if (!inventory.IsPlaced(item.Id))
                    stored.Add(item);
            int pages = Mathf.Max(1, (stored.Count + OwnedPerPage - 1) / OwnedPerPage);
            inventoryPage = Mathf.Clamp(inventoryPage, 0, pages - 1);
            Vector2 oldPosition = boardContent.anchoredPosition;
            Vector2Int oldOrigin = boardOrigin;
            float oldCellSize = cellSize;
            inventory.CopyUnlockCandidates(unlockCandidates);
            int minX = inventory.MinX, minY = inventory.MinY, maxX = inventory.MaxX, maxY = inventory.MaxY;
            foreach (Vector2Int candidate in unlockCandidates)
            {
                minX = Mathf.Min(minX, candidate.x);
                minY = Mathf.Min(minY, candidate.y);
                maxX = Mathf.Max(maxX, candidate.x);
                maxY = Mathf.Max(maxY, candidate.y);
            }
            boardOrigin = new Vector2Int(minX, minY);
            cellSize = inventory.UnlockedCount == EquipmentInventory.InitialCells && inventory.ExpansionCredits == 0 ? 96 : 64;
            float width = (maxX - minX + 1) * cellSize, height = (maxY - minY + 1) * cellSize;
            boardContent.sizeDelta = new Vector2(width, height);
            Vector2 centered = new Vector2(Mathf.Max(0, (BackpackViewportSize.x - width) * .5f), -Mathf.Max(0, (BackpackViewportSize.y - height) * .5f));
            Vector2 shifted = oldPosition + Vector2.Scale((Vector2)(boardOrigin - oldOrigin), new Vector2(cellSize, -cellSize));
            boardContent.anchoredPosition = oldCellSize == cellSize ? new Vector2(
                width <= BackpackViewportSize.x ? centered.x : Mathf.Clamp(shifted.x, BackpackViewportSize.x - width, 0),
                height <= BackpackViewportSize.y ? centered.y : Mathf.Clamp(shifted.y, 0, height - BackpackViewportSize.y)) : centered;
            boardScroll.horizontal = width > BackpackViewportSize.x;
            boardScroll.vertical = height > BackpackViewportSize.y;
            foreach (Vector2Int p in inventory.UnlockedCells)
            {
                var cell = Panel("Cell_" + p.x + "_" + p.y, boardContent, new Vector2(0, 1),
                    CellCenter(p), Vector2.one * (cellSize - 4), new Color(.94f, .98f, .96f), true);
                cells.Add(p, cell);
                if (revealCell == p)
                    cell.gameObject.AddComponent<BackpackCellReveal>();
            }
            revealCell = null;
            foreach (Vector2Int candidate in unlockCandidates)
            {
                Vector2Int position = candidate;
                Button button = Button("Unlock_" + position.x + "_" + position.y, boardContent, "+",
                    new Vector2(0, 1), CellCenter(position), Vector2.one * (cellSize - 8), () =>
                    {
                        if (!dragging && world.UnlockBackpackCell(position))
                        {
                            revealCell = position;
                            RebuildInventory();
                        }
                    }, out Text cost, transparentSurface: true);
                button.image.color = new Color(.35f, .72f, .62f, .20f);
                cost.fontSize = 22;
                button.interactable = inventory.ExpansionCredits > 0 && !world.CombatPaused;
            }
            foreach (var item in inventory.Items)
            {
                if (!inventory.Position(item.Id, out Vector2Int position))
                    continue;
                Vector2 size = new Vector2(item.Definition.Width * cellSize - 6, item.Definition.Height * cellSize - 6);
                Vector2Int local = position - boardOrigin;
                var tile = Panel("Placed_" + item.Id, boardContent, new Vector2(0, 1), new Vector2(local.x * cellSize + 3, -local.y * cellSize - 3), size, Color.white, true);
                tile.rectTransform.pivot = new Vector2(0, 1);
                boardTiles.Add(item.Id, tile);
                Image icon = Icon(tile.transform, item.Definition.Id, Vector2.zero, size - Vector2.one * 12);
                var motion = icon.gameObject.AddComponent<InventoryItemMotion>();
                motion.Initialize(icon, item.Definition.Kind == EquipmentKind.Pet, item.Id, item.Definition.Id);
                itemMotions.Add(item.Id, motion);
                if (item.Definition.Kind == EquipmentKind.Stone || item.Definition.Kind == EquipmentKind.Pet
                    || item.Definition.Effect == EquipmentEffect.WeaponDamageLeft
                    || item.Definition.Effect == EquipmentEffect.EmptyNeighborDefense
                    || item.Definition.Effect == EquipmentEffect.FeedPet)
                {
                    string badge = item.Definition.Kind == EquipmentKind.Stone ? $"+{item.elementalBonus * 100:0}%"
                        : item.Definition.Effect == EquipmentEffect.WeaponDamageLeft ? $"+{item.Definition.EffectValue * 100:0}%"
                        : item.Definition.Effect == EquipmentEffect.EmptyNeighborDefense
                            ? $"방어+{inventory.EmptyNeighborCount(item.Id, position) * item.Definition.EffectValue:0}"
                        : item.Definition.Effect == EquipmentEffect.FeedPet ? "간식" : $"먹이 +{item.PetAttackBonus}";
                    var band = Panel("EffectBadge", tile.transform, new Vector2(.5f, 0), new Vector2(0, 13),
                        new Vector2(Mathf.Max(40, size.x - 8), 22), new Color(.94f, .98f, 1f, .94f));
                    Label("Effect", band.transform, badge, Vector2.one * .5f, Vector2.zero, band.rectTransform.sizeDelta, 11);
                }
                tile.gameObject.AddComponent<InventoryDragItem>().Initialize(this, item.Id, true);
            }
            for (int i = 0; i < OwnedPerPage; i++)
            {
                int index = inventoryPage * OwnedPerPage + i;
                if (index >= stored.Count)
                    break;
                var item = stored[index];
                var row = Panel("Owned_" + item.Id, inventoryPanel.transform, new Vector2(.5f, 1), new Vector2(i % 2 == 0 ? -117 : 117, -578 - i / 2 * 54), new Vector2(224, 48), Color.white, true);
                ownedRows.Add(row.gameObject);
                storageTiles.Add(item.Id, row);
                Image icon = Icon(row.transform, item.Definition.Id, new Vector2(-84, 0), new Vector2(44, 44));
                icon.gameObject.AddComponent<InventoryItemMotion>().Initialize(icon, false, item.Id, idleMotion: false);
                Label("Name", row.transform, $"<b>{item.name}</b>", Vector2.one * .5f, new Vector2(18, 0), new Vector2(148, 44), 18, TextAnchor.MiddleLeft);
                Text check = Label("Selected", row.transform, "✓", Vector2.one * .5f, new Vector2(100, 0), new Vector2(22, 32), 18);
                check.horizontalOverflow = HorizontalWrapMode.Overflow;
                storageChecks.Add(item.Id, check);
                row.gameObject.AddComponent<InventoryDragItem>().Initialize(this, item.Id, false);
                InventoryItemMotion storedMotion = row.GetComponentInChildren<InventoryItemMotion>();
                if (storedMotion != null) itemMotions[item.Id] = storedMotion;
            }
            previousPage.interactable = inventoryPage > 0;
            nextPage.interactable = inventoryPage < pages - 1;
            synergyGraphic = CreateSynergyGraphic(boardContent, boardContent.sizeDelta);
            synergyGraphic.Show(inventory, cellSize, selectedItem, boardOrigin: boardOrigin);
            pageText.text = $"{inventoryPage + 1} / {pages}";
            shownVersion = inventory.Version;
            shownPage = inventoryPage;
        }

        private Vector2 CellCenter(Vector2Int p) => new Vector2(
            (p.x - boardOrigin.x + .5f) * cellSize, -(p.y - boardOrigin.y + .5f) * cellSize);

        private void ShowFoodRequests(int foodId)
        {
            foreach (var pair in itemMotions)
                pair.Value.SetFoodRequest(world.Inventory.CanFeedPet(foodId, pair.Key));
            draggingFood = world.Inventory.Find(foodId)?.Definition.Effect == EquipmentEffect.FeedPet;
            world.PetFoodPreview = world.Inventory.CanFeedPet(foodId, world.Inventory.ActivePetId);
        }

        private InventorySynergyGraphic CreateSynergyGraphic(Transform parent, Vector2 size)
        {
            var overlay = Rect("SynergyConnections", parent, new Vector2(0, 1), new Vector2(0, 1),
                Vector2.zero, size);
            overlay.pivot = new Vector2(0, 1);
            // Graphic 활성화 전에 네이티브 UI 출력 컴포넌트를 준비한다.
            overlay.gameObject.AddComponent<CanvasRenderer>();
            var graphic = overlay.gameObject.AddComponent<InventorySynergyGraphic>();
            graphic.raycastTarget = false;
            return graphic;
        }
        public void SelectInventoryItem(int id)
        {
            selectedItem = id;
            Refresh();
        }
        public void BeginItemDrag(int id, bool placed, RectTransform source, PointerEventData data)
        {
            HideInventoryTooltip();
            if (!InventoryOpen || world.CombatPaused || dragging)
                return;
            var item = world.Inventory.Find(id);
            if (item == null)
                return;
            draggedId = selectedItem = id;
            grabCell = Vector2Int.zero;
            if (placed && RectTransformUtility.ScreenPointToLocalPointInRectangle(source, data.position, null, out Vector2 point))
                grabCell = new Vector2Int(Mathf.Clamp(Mathf.FloorToInt(point.x / cellSize), 0, item.Definition.Width - 1), Mathf.Clamp(Mathf.FloorToInt(-point.y / cellSize), 0, item.Definition.Height - 1));
            dragging = true;
            ShowFoodRequests(id);
            dragGhost = Rect("DragGhost", viewport, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(item.Definition.Width, item.Definition.Height) * cellSize - Vector2.one * 6);
            dragGhost.pivot = new Vector2(0, 1);
            dragImage = dragGhost.gameObject.AddComponent<Image>();
            dragImage.sprite = PrototypeIcons.Get(item.Definition.Id);
            dragImage.preserveAspect = true;
            dragImage.raycastTarget = false;
            MoveItemDrag(data);
        }
        bool DropCell(Vector2 screen, out Vector2Int cell)
        {
            cell = default;
            if (!RectTransformUtility.RectangleContainsScreenPoint(boardViewport, screen))
                return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(boardContent, screen, null, out Vector2 point))
                return false;
            cell = boardOrigin + new Vector2Int(Mathf.FloorToInt(point.x / cellSize) - grabCell.x, Mathf.FloorToInt(-point.y / cellSize) - grabCell.y);
            return true;
        }
        public void MoveItemDrag(PointerEventData data)
        {
            if (!dragging || dragGhost == null)
                return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, data.position, null, out Vector2 point);
            dragGhost.anchoredPosition = point - new Vector2((grabCell.x + .5f) * cellSize, -(grabCell.y + .5f) * cellSize);
            foreach (var cell in cells)
                cell.Value.color = new Color(.96f, .98f, 1);
            if (!DropCell(data.position, out Vector2Int target))
            {
                dragImage.color = new Color(1, 1, 1, .75f);
                synergyGraphic?.Show(world.Inventory, cellSize, selectedItem,
                    draggingFood ? draggedId : 0, boardOrigin: boardOrigin);
                return;
            }
            int petId = world.Inventory.AtCell(target.x, target.y);
            if (world.Inventory.CanFeedPet(draggedId, petId))
            {
                dragImage.color = new Color(.7f, 1, .8f, .85f);
                synergyGraphic?.Show(world.Inventory, cellSize, selectedItem, draggedId, target, petId, boardOrigin);
                inventoryDetails.text = $"먹이 효과 · 공격력 +{world.Inventory.Find(draggedId).Definition.EffectValue:0}";
                return;
            }
            bool valid = world.Inventory.CanPlace(draggedId, target.x, target.y);
            dragImage.color = valid ? new Color(.7f, 1, .8f, .9f) : new Color(1, .5f, .5f, .8f);
            var item = world.Inventory.Find(draggedId);
            for (int y = target.y; y < target.y + item.Definition.Height; y++)
                for (int x = target.x; x < target.x + item.Definition.Width; x++)
                    if (cells.TryGetValue(new Vector2Int(x, y), out Image cell))
                        cell.color = valid ? new Color(.65f, .95f, .75f) : new Color(1, .65f, .65f);
            synergyGraphic?.Show(world.Inventory, cellSize, selectedItem,
                valid || draggingFood ? draggedId : 0, target, boardOrigin: boardOrigin);
            string effect = "";
            if (valid && item.Definition.Effect == EquipmentEffect.EmptyNeighborDefense)
                effect = $" · 빈칸 {world.Inventory.EmptyNeighborCount(item.Id, target, item.Id, target)}개 / 방어 증가";
            else if (valid && (item.Definition.Kind == EquipmentKind.Stone || item.Definition.Effect == EquipmentEffect.WeaponDamageLeft))
            {
                int recipient = world.Inventory.EffectTarget(item.Id, target, item.Id, target);
                effect = recipient == 0 ? " · 왼쪽 연결 대상 없음" : " · 왼쪽 대상에 적용";
            }
            inventoryDetails.text = valid ? "배치 가능 · 놓으면 장착" + effect : "배치 불가 · 경계 또는 다른 장비와 겹칩니다";
        }
        public void EndItemDrag(PointerEventData data)
        {
            if (!dragging)
                return;
            int id = draggedId;
            bool petLimit = world.Inventory.Find(id)?.Definition.Kind == EquipmentKind.Pet
                && !world.Inventory.IsPlaced(id) && world.Inventory.PlacedPetCount >= world.Inventory.PetCapacity;
            bool onBoard = DropCell(data.position, out Vector2Int target);
            bool intoStorage = RectTransformUtility.RectangleContainsScreenPoint(storageArea, data.position);
            int petId = onBoard ? world.Inventory.AtCell(target.x, target.y) : 0;
            bool feeding = world.Inventory.CanFeedPet(id, petId);
            CancelDrag();
            if (onBoard && petLimit && itemMotions.TryGetValue(id, out InventoryItemMotion rejected)) rejected.RejectPlacement();
            if (!world.CombatPaused && InventoryOpen)
            {
                if (feeding)
                {
                    world.FeedPet(id, petId);
                    selectedItem = petId;
                }
                else if (onBoard)
                    world.PlaceEquipment(id, target.x, target.y);
                else if (intoStorage && world.Inventory.IsPlaced(id))
                    world.RemoveEquipment(id);
            }
            Refresh();
        }
        void CancelDrag()
        {
            HideInventoryTooltip();
            dragging = false;
            ShowFoodRequests(0);
            draggedId = 0;
            if (dragGhost != null)
                Destroy(dragGhost.gameObject);
            dragGhost = null;
            foreach (var cell in cells)
                if (cell.Value != null)
                    cell.Value.color = new Color(.96f, .98f, 1);
        }
        void OnDestroy()
        {
            if (font != null && font.name != "LegacyRuntime")
                Destroy(font);
        }
    }
}
