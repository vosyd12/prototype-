using System;
using System.Collections.Generic;
using UnityEngine;

namespace MallowSpellpack
{
    public enum Element { Neutral, Water, Fire, Lightning, Wind }

    [Serializable]
    public struct ElementValues
    {
        public float water, fire, lightning, wind;
        public float Get(Element element)
        {
            switch (element)
            {
                case Element.Water: return water;
                case Element.Fire: return fire;
                case Element.Lightning: return lightning;
                case Element.Wind: return wind;
                default: return 0f;
            }
        }
    }

    public static class CombatRules
    {
        // 임시 공식. 상성표 대신 공격 속성별 보너스와 대상 저항을 사용한다.
        public static int Damage(float attack, float power, Element element,
            ElementValues bonus, ElementValues resistance, float defense = 0f)
        {
            if (attack <= 0f || power <= 0f) return 0;
            float elemental = Mathf.Max(0f, 1f + bonus.Get(element));
            float reduction = 1f - Mathf.Clamp(resistance.Get(element), -1f, .9f);
            float damage = attack * power * elemental * reduction - Mathf.Max(0f, defense);
            return (int)Math.Min(int.MaxValue, Math.Max(1, Math.Ceiling(damage)));
        }
    }

    public enum EquipmentKind { Equipment, Staff, Stone, Pet }

    public sealed class EquipmentDefinition
    {
        public readonly string Id, Name;
        public readonly int Width, Height, Attack, Health, Defense;
        public readonly EquipmentKind Kind;
        public readonly Element Element;
        public readonly float ElementalBonus;
        public EquipmentDefinition(string id, string name, int width, int height, int attack, int health,
            int defense, EquipmentKind kind = EquipmentKind.Equipment, Element element = Element.Neutral, float bonus = 0)
        {
            Id = id; Name = name; Width = width; Height = height;
            Attack = attack; Health = health; Defense = defense; Kind = kind;
            Element = element; ElementalBonus = bonus;
        }
    }

    public static class EquipmentCatalog
    {
        public const int DrawPrice = 30;
        static readonly string[] order = { "staff", "slime", "shoes", "water", "fire" };
        static readonly Dictionary<string, EquipmentDefinition> definitions = new Dictionary<string, EquipmentDefinition>
        {
            { "staff", new EquipmentDefinition("staff", "지팡이", 1, 2, 5, 0, 0, EquipmentKind.Staff) },
            { "slime", new EquipmentDefinition("slime", "슬라임 펫", 2, 2, 0, 0, 0, EquipmentKind.Pet) },
            { "shoes", new EquipmentDefinition("shoes", "신발", 2, 1, 0, 0, 3) },
            { "water", new EquipmentDefinition("water", "물속성석", 1, 1, 0, 0, 0, EquipmentKind.Stone, Element.Water, .1f) },
            { "fire", new EquipmentDefinition("fire", "불속성석", 1, 1, 0, 0, 0, EquipmentKind.Stone, Element.Fire, .1f) }
        };
        public static int Count => order.Length;
        public static EquipmentDefinition At(int index) => definitions[order[index]];
    }

    public sealed class EquipmentItem
    {
        public int Id { get; internal set; }
        public EquipmentDefinition Definition { get; }
        public string name => Definition.Name;
        public int attack => Definition.Attack;
        public int health => Definition.Health;
        public int defense => Definition.Defense;
        public Element element => Definition.Element;
        public float elementalBonus => Definition.ElementalBonus;
        public EquipmentItem(EquipmentDefinition definition) { Definition = definition; }
        // 기존 검사·호출부의 1칸 장비 생성 경로를 보존한다.
        public EquipmentItem(string name, int attack, int health, int defense,
            Element element = Element.Neutral, float elementalBonus = 0f)
            : this(new EquipmentDefinition(name, name, 1, 1, attack, health, defense,
                EquipmentKind.Equipment, element, elementalBonus)) { }
    }

    public sealed class EquipmentInventory
    {
        public const int Width = 3, Height = 3;
        readonly List<EquipmentItem> items = new List<EquipmentItem>();
        readonly System.Collections.ObjectModel.ReadOnlyCollection<EquipmentItem> view;
        readonly Dictionary<int, EquipmentItem> owned = new Dictionary<int, EquipmentItem>();
        readonly Dictionary<int, Vector2Int> placements = new Dictionary<int, Vector2Int>();
        readonly Dictionary<int, ElementValues> attachments = new Dictionary<int, ElementValues>();
        readonly int[,] cells = new int[Width, Height];
        int nextId = 1, cachedAttack, cachedHealth, cachedDefense;
        ElementValues cachedBonus;
        bool dirty = true;
        public IReadOnlyList<EquipmentItem> Items => view;
        public int Capacity { get; }
        public int EquippedCount => placements.Count;
        public int Version { get; private set; }
        public int UsedCells { get; private set; }
        public int AttackSourceId { get; private set; }
        public EquipmentInventory(int capacity = Width * Height)
        {
            Capacity = Mathf.Clamp(capacity, 1, Width * Height);
            view = items.AsReadOnly();
        }
        public int Add(EquipmentItem item)
        {
            if (item == null || item.Definition == null) return 0;
            // 동일 객체를 전달해도 별도의 개별 장비로 보유한다.
            var copy = new EquipmentItem(item.Definition) { Id = nextId++ };
            owned.Add(copy.Id, copy); items.Add(copy); Changed(); return copy.Id;
        }
        public EquipmentItem Find(int id) => owned.TryGetValue(id, out EquipmentItem item) ? item : null;
        public int AtCell(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height ? cells[x, y] : 0;
        public bool IsPlaced(int id) => placements.ContainsKey(id);
        public bool IsEquipped(int index) => index >= 0 && index < items.Count && IsPlaced(items[index].Id);
        public bool CanPlace(int id, int x, int y)
        {
            EquipmentItem item = Find(id);
            if (item == null || (!IsPlaced(id) && placements.Count >= Capacity)) return false;
            EquipmentDefinition definition = item.Definition;
            if (x < 0 || y < 0 || definition.Width < 1 || definition.Height < 1
                || definition.Width > Width || definition.Height > Height
                || x > Width - definition.Width || y > Height - definition.Height) return false;
            for (int row = y; row < y + definition.Height; row++)
                for (int col = x; col < x + definition.Width; col++)
                    if (cells[col, row] != 0 && cells[col, row] != id) return false;
            return true;
        }
        public bool Place(int id, int x, int y)
        {
            if (!CanPlace(id, x, y)) return false;
            if (placements.TryGetValue(id, out Vector2Int old) && old == new Vector2Int(x, y)) return true;
            ClearCells(id);
            EquipmentDefinition definition = owned[id].Definition;
            for (int row = y; row < y + definition.Height; row++)
                for (int col = x; col < x + definition.Width; col++) cells[col, row] = id;
            placements[id] = new Vector2Int(x, y); Changed(); return true;
        }
        public bool Remove(int id)
        {
            if (!placements.Remove(id)) return false;
            ClearCells(id); Changed(); return true;
        }
        void ClearCells(int id)
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++) if (cells[x, y] == id) cells[x, y] = 0;
        }
        public bool Toggle(int index)
        {
            if (index < 0 || index >= items.Count) return false;
            int id = items[index].Id;
            if (IsPlaced(id)) return Remove(id);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++) if (Place(id, x, y)) return true;
            return false;
        }
        void Changed() { Version++; dirty = true; }
        public int StoneTarget(int id)
        {
            EquipmentItem item = Find(id);
            if (item == null || item.Definition.Kind != EquipmentKind.Stone
                || !placements.TryGetValue(id, out Vector2Int position)) return 0;
            int target = AtCell(position.x - 1, position.y);
            if (target == 0) return 0;
            EquipmentKind kind = owned[target].Definition.Kind;
            return kind == EquipmentKind.Equipment || kind == EquipmentKind.Staff ? target : 0;
        }
        public ElementValues Attachment(int id)
        {
            Rebuild(); return attachments.TryGetValue(id, out ElementValues value) ? value : new ElementValues();
        }
        static void AddBonus(ref ElementValues values, Element element, float amount)
        {
            switch (element)
            {
                case Element.Water: values.water += amount; break;
                case Element.Fire: values.fire += amount; break;
                case Element.Lightning: values.lightning += amount; break;
                case Element.Wind: values.wind += amount; break;
            }
        }
        void Rebuild()
        {
            if (!dirty) return;
            cachedAttack = cachedHealth = cachedDefense = UsedCells = AttackSourceId = 0;
            cachedBonus = new ElementValues(); attachments.Clear();
            foreach (var placement in placements)
            {
                EquipmentItem item = owned[placement.Key];
                UsedCells += item.Definition.Width * item.Definition.Height;
                if (item.Definition.Kind == EquipmentKind.Stone)
                {
                    int target = StoneTarget(item.Id);
                    if (target == 0) continue;
                    attachments.TryGetValue(target, out ElementValues value);
                    AddBonus(ref value, item.element, item.elementalBonus);
                    attachments[target] = value;
                    continue;
                }
                if (item.Definition.Kind == EquipmentKind.Pet) continue;
                if (item.Definition.Kind == EquipmentKind.Staff && (AttackSourceId == 0 || item.Id < AttackSourceId))
                    AttackSourceId = item.Id;
                cachedAttack += item.attack; cachedHealth += item.health; cachedDefense += item.defense;
                AddBonus(ref cachedBonus, item.element, item.elementalBonus);
            }
            // 현재 단일 공격 경로는 가장 먼저 획득한 배치 지팡이를 출처로 삼는다.
            // 다른 장비에 붙은 효과를 전역 공격 보너스로 합산하지 않는다.
            if (attachments.TryGetValue(AttackSourceId, out ElementValues sourceBonus))
            {
                cachedBonus.water += sourceBonus.water; cachedBonus.fire += sourceBonus.fire;
                cachedBonus.lightning += sourceBonus.lightning; cachedBonus.wind += sourceBonus.wind;
            }
            dirty = false;
        }
        public void Stats(out int attack, out int health, out int defense, out ElementValues bonus)
        {
            Rebuild(); attack = cachedAttack; health = cachedHealth; defense = cachedDefense; bonus = cachedBonus;
        }
    }
}
