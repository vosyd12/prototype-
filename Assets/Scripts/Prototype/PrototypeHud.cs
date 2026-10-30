using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MallowSpellpack
{
    public sealed class PrototypeHud : MonoBehaviour
    {
        MallowPrototype world;
        Canvas canvas;
        Font font;
        Text status, progress, stageStatus, message, inventoryStats, boltText, areaText;
        Image hpFill, stageFill;
        Button boltButton, areaButton, inventoryButton;
        GameObject inventoryPanel;
        readonly System.Collections.Generic.List<Text> itemLabels = new System.Collections.Generic.List<Text>();
        readonly System.Collections.Generic.List<Text> equipLabels = new System.Collections.Generic.List<Text>();
        readonly Button[] bagCells = new Button[9], itemButtons = new Button[3];
        readonly Text[] cellLabels = new Text[9];
        Text selectionText, pageText, drawText;
        Button drawButton, removeButton, previousPage, nextPage;
        int selectedItem, inventoryPage, inventoryVersion = -1, displayedSelection = -1, displayedPage = -1;
        int displayedGold = -1;
        RectTransform viewport;
        public bool InventoryOpen => inventoryPanel != null && inventoryPanel.activeSelf;
        static readonly Color Ink = new Color(.12f, .2f, .35f);
        static readonly Color Blue = new Color(.16f, .35f, .68f);

        public void Initialize(MallowPrototype owner)
        {
            world = owner;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 20);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("PrototypeHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            go.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            if (EventSystem.current == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
            }
            viewport = Rect("PortraitHUD", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            BuildMain(); BuildInventory(); Resize(); Refresh();
        }
        RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = min; rect.anchorMax = max;
            rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
        Image Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color, bool blocks = false)
        {
            var rect = Rect(name, parent, anchor, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = blocks;
            var outline = rect.gameObject.AddComponent<Outline>(); outline.effectColor = Blue; outline.effectDistance = new Vector2(2, -2);
            return image;
        }
        Text Label(string name, Transform parent, string value, Vector2 anchor, Vector2 position, Vector2 size, int fontSize = 20, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var rect = Rect(name, parent, anchor, anchor, position, size);
            var text = rect.gameObject.AddComponent<Text>(); text.font = font; text.text = value;
            text.fontSize = fontSize; text.color = Ink; text.alignment = alignment; text.raycastTarget = false;
            return text;
        }
        Button Button(string name, Transform parent, string value, Vector2 anchor, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action, out Text label)
        {
            var image = Panel(name, parent, anchor, position, size, Color.white, true);
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(.8f, .9f, 1); colors.disabledColor = new Color(.65f, .7f, .75f); button.colors = colors;
            button.onClick.AddListener(action);
            label = Label("Label", image.transform, value, Vector2.one * .5f, Vector2.zero, size - new Vector2(8, 4), 19);
            return button;
        }
        void BuildMain()
        {
            Vector2 top = new Vector2(.5f, 1), bottom = new Vector2(.5f, 0);
            var header = Panel("Status", viewport, top, new Vector2(0, -75), new Vector2(504, 126), new Color(1, 1, 1, .96f));
            Label("Title", header.transform, "말랑 스펠팩", new Vector2(.5f, 1), new Vector2(0, -22), new Vector2(470, 32), 26);
            status = Label("Stats", header.transform, "", new Vector2(.5f, .5f), new Vector2(0, 7), new Vector2(470, 30), 19);
            var hpTrack = Panel("HPTrack", header.transform, new Vector2(.5f, .5f), new Vector2(0, -19), new Vector2(464, 13), new Color(.8f, .85f, .9f));
            hpFill = Panel("HP", hpTrack.transform, new Vector2(0, .5f), Vector2.zero, new Vector2(464, 13), new Color(.3f, .72f, .55f));
            hpFill.rectTransform.pivot = new Vector2(0, .5f);
            progress = Label("Resources", header.transform, "", new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(480, 25), 17);
            var stagePanel = Panel("Stage", viewport, top, new Vector2(0, -188), new Vector2(504, 78), new Color(1, 1, 1, .96f));
            stageStatus = Label("StageStatus", stagePanel.transform, "", Vector2.one * .5f, new Vector2(0, 10), new Vector2(480, 46), 17);
            var stageTrack = Panel("StageTrack", stagePanel.transform, Vector2.one * .5f, new Vector2(0, -25), new Vector2(464, 10), new Color(.8f, .85f, .9f));
            stageFill = Panel("StageProgress", stageTrack.transform, new Vector2(0, .5f), Vector2.zero, new Vector2(464, 10), Blue);
            stageFill.rectTransform.pivot = new Vector2(0, .5f);
            message = Label("Message", viewport, "", top, new Vector2(0, -262), new Vector2(490, 60), 18);
            boltButton = Button("ForwardSkill", viewport, "", bottom, new Vector2(-128, 108), new Vector2(242, 74),
                () => world.BeginBoltTargeting(), out boltText);
            areaButton = Button("AreaSkill", viewport, "", bottom, new Vector2(128, 108), new Vector2(242, 74),
                () => world.BeginAreaTargeting(), out areaText);
            inventoryButton = Button("Inventory", viewport, "장비 인벤토리", bottom, new Vector2(0, 40), new Vector2(498, 46), ToggleInventory, out _);
            Label("Hint", viewport, "스킬 좌클릭: 조준 · 우클릭: 자동 켜기/끄기", bottom, new Vector2(0, 166), new Vector2(500, 30), 16);
        }
        void BuildInventory()
        {
            var panel = Panel("InventoryPanel", viewport, Vector2.one * .5f, Vector2.zero, new Vector2(504, 820), new Color(.97f, .98f, 1), true);
            inventoryPanel = panel.gameObject;
            Label("Title", panel.transform, "배낭 빌드 · 3×3", new Vector2(.5f, 1), new Vector2(0, -32), new Vector2(470, 45), 27);
            inventoryStats = Label("Stats", panel.transform, "", new Vector2(.5f, 1), new Vector2(0, -92), new Vector2(460, 70), 18);
            for (int i = 0; i < bagCells.Length; i++)
            {
                int cell = i;
                bagCells[i] = Button("Cell_" + i, panel.transform, "", new Vector2(.5f, 1),
                    new Vector2((i % 3 - 1) * 106, -168 - i / 3 * 68), new Vector2(100, 62),
                    () => ClickCell(cell % 3, cell / 3), out cellLabels[i]);
                cellLabels[i].fontSize = 15;
            }
            selectionText = Label("Selection", panel.transform, "", new Vector2(.5f, 1), new Vector2(0, -372), new Vector2(470, 58), 17);
            removeButton = Button("Remove", panel.transform, "선택 오브젝트 제거", new Vector2(.5f, 1), new Vector2(-117, -420), new Vector2(220, 42),
                () => { world.RemoveEquipment(selectedItem); Refresh(); }, out _);
            Button("Deselect", panel.transform, "선택 취소", new Vector2(.5f, 1), new Vector2(117, -420), new Vector2(220, 42),
                () => { selectedItem = 0; Refresh(); }, out _);
            for (int i = 0; i < itemButtons.Length; i++)
            {
                int slot = i;
                var row = Panel("ItemSlot_" + i, panel.transform, new Vector2(.5f, 1), new Vector2(0, -478 - i * 66), new Vector2(466, 60), Color.white);
                itemLabels.Add(Label("Item", row.transform, "", Vector2.one * .5f, new Vector2(-48, 0), new Vector2(340, 58), 15, TextAnchor.MiddleLeft));
                itemButtons[i] = Button("Select", row.transform, "", Vector2.one * .5f, new Vector2(171, 0), new Vector2(100, 42),
                    () => SelectSlot(slot), out Text equip);
                equipLabels.Add(equip);
            }
            previousPage = Button("Previous", panel.transform, "이전", new Vector2(.5f, 1), new Vector2(-170, -662), new Vector2(110, 40),
                () => { inventoryPage--; Refresh(); }, out _);
            pageText = Label("Page", panel.transform, "", new Vector2(.5f, 1), new Vector2(0, -662), new Vector2(220, 38), 17);
            nextPage = Button("Next", panel.transform, "다음", new Vector2(.5f, 1), new Vector2(170, -662), new Vector2(110, 40),
                () => { inventoryPage++; Refresh(); }, out _);
            drawButton = Button("Draw", panel.transform, "장비 뽑기 · 30골드", new Vector2(.5f, 1), new Vector2(0, -710), new Vector2(460, 44),
                () =>
                {
                    if (world.DrawEquipment())
                    {
                        inventoryPage = (world.Inventory.Items.Count - 1) / itemButtons.Length;
                        selectedItem = world.Inventory.Items[world.Inventory.Items.Count - 1].Id;
                    }
                    Refresh();
                }, out drawText);
            Button("Close", panel.transform, "전투로 돌아가기", new Vector2(.5f, 0), new Vector2(0, 39), new Vector2(460, 49), ToggleInventory, out _);
            inventoryPanel.SetActive(false);
        }
        void SelectSlot(int slot)
        {
            int index = inventoryPage * itemButtons.Length + slot;
            if (index >= world.Inventory.Items.Count) return;
            int id = world.Inventory.Items[index].Id;
            selectedItem = selectedItem == id ? 0 : id; Refresh();
        }
        void ClickCell(int x, int y)
        {
            if (world.CombatPaused) return;
            if (selectedItem == 0) selectedItem = world.Inventory.AtCell(x, y);
            else world.PlaceEquipment(selectedItem, x, y);
            Refresh();
        }
        public void ToggleInventory()
        {
            if (world.CombatPaused) return;
            world.CancelTargeting(); inventoryPanel.SetActive(!InventoryOpen); Refresh();
        }
        public void CloseInventory()
        {
            inventoryPanel.SetActive(false); Refresh();
        }
        public bool TryToggleAutomaticSkill(Vector2 screenPoint)
        {
            if (world.CombatPaused || InventoryOpen) return false;
            if (RectTransformUtility.RectangleContainsScreenPoint(boltButton.GetComponent<RectTransform>(), screenPoint))
                world.ToggleAutomaticSkill(true);
            else if (RectTransformUtility.RectangleContainsScreenPoint(areaButton.GetComponent<RectTransform>(), screenPoint))
                world.ToggleAutomaticSkill(false);
            else return false;
            Refresh(); return true;
        }
        void Update() { if (world != null) { Resize(); Refresh(); } }
        void Resize()
        {
            canvas.scaleFactor = Mathf.Max(.1f, Mathf.Min(Screen.width / 540f, Screen.height / 960f));
            viewport.anchorMin = world.BattleCamera.rect.min; viewport.anchorMax = world.BattleCamera.rect.max;
            viewport.offsetMin = Vector2.zero; viewport.offsetMax = Vector2.zero;
        }
        void Refresh()
        {
            PlayerAgent player = world.Player;
            status.text = $"HP {player.Health}/{player.MaxHealth}     공격 {player.Attack}     방어 {player.Defense}";
            hpFill.rectTransform.sizeDelta = new Vector2(464f * player.Health / player.MaxHealth, 13);
            progress.text = $"처치 {world.Kills}    경험치 {world.Experience}    골드 {world.Gold}    회복 {player.Revivals}";
            RefreshStage();
            message.text = world.Message;
            boltButton.interactable = !world.CombatPaused && !InventoryOpen && world.BoltRemaining <= 0;
            areaButton.interactable = !world.CombatPaused && !InventoryOpen && world.AreaRemaining <= 0;
            inventoryButton.interactable = !world.CombatPaused;
            boltText.text = world.BoltTargeting ? "빨간 실선 조준 중\n다시 눌러 취소"
                : world.BoltRemaining > 0 ? $"물방울  {world.BoltRemaining:0.0}초" : "물방울 [1]\n방향 조준 후 발사";
            areaText.text = world.AreaTargeting ? "위치 선택 중\n다시 눌러 취소" : world.AreaRemaining > 0 ? $"불꽃 장판  {world.AreaRemaining:0.0}초" : "불꽃 장판 [2]\n지역 지정";
            boltText.text = (world.BoltAutomatic ? "[자동] " : "[수동] ") + boltText.text;
            areaText.text = (world.AreaAutomatic ? "[자동] " : "[수동] ") + areaText.text;
            if (!InventoryOpen) return;
            RefreshInventory();
        }
        void RefreshInventory()
        {
            EquipmentInventory inventory = world.Inventory;
            if (displayedGold != world.Gold)
            {
                displayedGold = world.Gold;
                drawText.text = $"뽑기 30골드 · 보유 {world.Gold}골드";
            }
            drawButton.interactable = !world.CombatPaused && world.Gold >= EquipmentCatalog.DrawPrice;
            removeButton.interactable = !world.CombatPaused && inventory.IsPlaced(selectedItem);
            int pages = Mathf.Max(1, (inventory.Items.Count + itemButtons.Length - 1) / itemButtons.Length);
            inventoryPage = Mathf.Clamp(inventoryPage, 0, pages - 1);
            previousPage.interactable = inventoryPage > 0;
            nextPage.interactable = inventoryPage < pages - 1;
            foreach (Button cell in bagCells) cell.interactable = !world.CombatPaused;
            if (inventoryVersion == inventory.Version && displayedSelection == selectedItem && displayedPage == inventoryPage) return;
            inventory.Stats(out _, out _, out _, out _);
            inventoryVersion = inventory.Version; displayedSelection = selectedItem; displayedPage = inventoryPage;
            PlayerAgent player = world.Player;
            inventoryStats.text = $"사용 칸 {inventory.UsedCells}/9 · 배치 {inventory.EquippedCount}개\n공격 {player.Attack} · 최대 HP {player.MaxHealth} · 방어 {player.Defense}";
            EquipmentItem selected = inventory.Find(selectedItem);
            selectionText.text = selected == null ? "보유 장비 선택 → 기준이 될 왼쪽 위 칸 클릭\n속성석은 바로 왼쪽 장비에만 효과 부착"
                : $"선택: {selected.name} #{selected.Id} · {selected.Definition.Width}×{selected.Definition.Height}\n초록: 배치 가능 · 빨강: 불가 · 효과는 장비별 표시";
            pageText.text = $"{inventoryPage + 1}/{pages} · 보유 {inventory.Items.Count}개";
            for (int i = 0; i < bagCells.Length; i++)
            {
                int id = inventory.AtCell(i % 3, i / 3);
                EquipmentItem item = inventory.Find(id);
                cellLabels[i].text = item == null ? "빈 칸" : $"{item.name}\n#{id}";
                Color color = item == null ? Color.white : PrototypeVisuals.ElementColor(item.element);
                if (selected != null) color = inventory.CanPlace(selectedItem, i % 3, i / 3)
                    ? new Color(.65f, .95f, .7f) : new Color(1f, .7f, .7f);
                bagCells[i].GetComponent<Image>().color = color;
            }
            for (int i = 0; i < itemLabels.Count; i++)
            {
                int index = inventoryPage * itemButtons.Length + i;
                itemButtons[i].transform.parent.gameObject.SetActive(index < inventory.Items.Count);
                if (index >= inventory.Items.Count) continue;
                EquipmentItem item = inventory.Items[index];
                ElementValues effect = inventory.Attachment(item.Id);
                string stats = item.Definition.Kind == EquipmentKind.Stone
                    ? $"왼쪽 장비에 {(item.element == Element.Water ? "물" : "불")} +10%p → #{inventory.StoneTarget(item.Id)}"
                    : item.Definition.Kind == EquipmentKind.Pet ? "펫 · 전투 효과 미정 · 속성석 부착 대상 아님"
                    : $"공격 +{item.attack} HP +{item.health} 방어 +{item.defense} · 부착 물 {effect.water:P0}/불 {effect.fire:P0}";
                itemLabels[i].text = $"{item.name} #{item.Id} ({item.Definition.Width}×{item.Definition.Height})\n{stats}";
                equipLabels[i].text = selectedItem == item.Id ? "선택됨" : inventory.IsPlaced(item.Id) ? "배치됨" : "선택";
            }
        }
        void RefreshStage()
        {
            bool bossPhase = world.Phase == BattlePhase.BossIntro || world.Phase == BattlePhase.BossBattle;
            float ratio;
            if (bossPhase)
            {
                SlimeEnemy boss = world.Boss;
                string state = world.Phase == BattlePhase.BossIntro ? "보스 등장" : "보스 전투";
                stageStatus.text = $"스테이지 {world.Stage} · {state}\n보스 HP {(boss != null ? boss.Health : 0)}/{(boss != null ? boss.MaxHealth : 0)}";
                ratio = boss != null ? (float)boss.Health / boss.MaxHealth : 0;
            }
            else
            {
                stageStatus.text = $"스테이지 {world.Stage} · 보스 도전 {world.ProgressKills}/{world.KillGoal}";
                ratio = (float)world.ProgressKills / world.KillGoal;
            }
            stageFill.color = bossPhase ? new Color(.95f, .35f, .3f) : Blue;
            stageFill.rectTransform.sizeDelta = new Vector2(464f * Mathf.Clamp01(ratio), 10);
        }
        void OnDestroy() { if (font != null && font.name != "LegacyRuntime") Destroy(font); }
    }
}
