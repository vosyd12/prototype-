using System;
using System.Collections.Generic;
using UnityEngine;

namespace MallowSpellpack
{
    public enum Element
    {
        Neutral = 0, Water = 1, Fire = 2, Lightning = 3, Wind = 4, Earth = 5
    }

    [Serializable]
    public struct ElementValues
    {
        public float water, fire, lightning, wind, earth;
        public float Get(Element element)
        {
            switch (element)
            {
                case Element.Water:
                    return water;
                case Element.Fire:
                    return fire;
                case Element.Lightning:
                    return lightning;
                case Element.Wind:
                    return wind;
                case Element.Earth:
                    return earth;
                default:
                    return 0f;
            }
        }
    }

    public static class CombatRules
    {
        public static int Damage(AttackSnapshot attack, float power, Element element,
            ElementValues bonus, ElementValues resistance)
            => attack.Damage(power, element, bonus, resistance);
        // 임시 공식. 상성표 대신 공격 속성별 보너스와 대상 저항을 사용한다.
        public static int Damage(float attack, float power, Element element,
            ElementValues bonus, ElementValues resistance, float defense = 0f)
        {
            if (attack <= 0f || power <= 0f)
                return 0;
            float elemental = Mathf.Max(0f, 1f + bonus.Get(element));
            float reduction = 1f - Mathf.Clamp(resistance.Get(element), -1f, .9f);
            float damage = attack * power * elemental * reduction - Mathf.Max(0f, defense);
            return (int)Math.Min(int.MaxValue, Math.Max(1, Math.Ceiling(damage)));
        }
    }

    public enum EquipmentKind
    {
        Equipment = 0, Staff = 1, Stone = 2, Pet = 3, Support = 4, Food = 5
    }

    public enum EquipmentEffect
    {
        None = 0, WeaponDamageLeft = 1, EmptyNeighborDefense = 2, FeedPet = 3,
        MagicSkillDamage = 4, CooldownReduction = 5, PetDamageAdjacent = 6, AmplifySupportAdjacent = 7
    }

    public enum PetAppearance { Slime = 0, Goblin = 1 }

    public sealed class EquipmentDefinition
    {
        public readonly string Id, Name;
        public readonly int Width, Height, Attack, Health, Defense;
        public readonly EquipmentKind Kind;
        public readonly Element Element;
        public readonly float ElementalBonus;
        public readonly EquipmentEffect Effect;
        public readonly float EffectValue;
        public readonly int Strength, MinimumAttack, CriticalChance, CriticalDamage, DurationPercent, PetDamagePercent, MagicalDefense;
        public readonly PetAppearance PetAppearance;
        public readonly float PetAttackScale = .35f, PetAttackInterval = 1.5f;

        public EquipmentDefinition(EquipmentDataDto data)
            : this(data.Id, data.Name, data.Width, data.Height, data.Attack, data.Health, data.Defense,
                data.Kind, data.Element, data.ElementalBonus, data.Effect, data.EffectValue)
        {
            Strength = data.Strength;
            MinimumAttack = data.MinimumAttack;
            CriticalChance = data.CriticalChance;
            CriticalDamage = data.CriticalDamage;
            DurationPercent = data.DurationPercent;
            PetDamagePercent = data.PetDamagePercent;
            MagicalDefense = data.MagicalDefense;
            PetAppearance = data.PetAppearance;
            PetAttackScale = data.PetAttackScale;
            PetAttackInterval = data.PetAttackInterval;
        }
        public EquipmentDefinition(string id, string name, int width, int height, int attack, int health,
            int defense, EquipmentKind kind = EquipmentKind.Equipment, Element element = Element.Neutral, float bonus = 0,
            EquipmentEffect effect = EquipmentEffect.None, float effectValue = 0)
        {
            Id = id;
            Name = name;
            Width = width;
            Height = height;
            Attack = attack;
            Health = health;
            Defense = defense;
            Kind = kind;
            Element = element;
            ElementalBonus = bonus;
            Effect = effect;
            EffectValue = effectValue;
        }
    }

    public static class EquipmentCatalog
    {
        private static GameTablesDto source;
        private static readonly List<EquipmentDefinition> definitions = new List<EquipmentDefinition>();
        private static readonly Dictionary<string, EquipmentDefinition> byId = new Dictionary<string, EquipmentDefinition>();
        public static int DrawPrice => GameData.Current.DrawPrice;
        public static int Count => GameData.Current.Equipment.Length;

        public static EquipmentDefinition At(int index)
        {
            EnsureDefinitions();
            return definitions[index];
        }

        public static EquipmentDefinition Find(string id)
        {
            EnsureDefinitions();
            return id != null && byId.TryGetValue(id, out EquipmentDefinition definition) ? definition : null;
        }

        private static void EnsureDefinitions()
        {
            GameTablesDto current = GameData.Current;
            if (ReferenceEquals(source, current))
            {
                return;
            }

            definitions.Clear();
            byId.Clear();
            foreach (EquipmentDataDto row in current.Equipment)
            {
                var definition = new EquipmentDefinition(row);
                definitions.Add(definition);
                byId.Add(row.Id, definition);
            }

            source = current;
        }
    }

    public sealed class EquipmentItem
    {
        public int PetAttackBonus { get; internal set; }
        public int Id
        {
            get; internal set;
        }
        public EquipmentDefinition Definition
        {
            get;
        }
        public string name => Definition.Name;
        public int attack => Definition.Attack;
        public int health => Definition.Health;
        public int defense => Definition.Defense;
        public Element element => Definition.Element;
        public float elementalBonus => Definition.ElementalBonus;
        public EquipmentItem(EquipmentDefinition definition)
        {
            Definition = definition;
        }
        // 기존 검사·호출부의 1칸 장비 생성 경로를 보존한다.
        public EquipmentItem(string name, int attack, int health, int defense,
            Element element = Element.Neutral, float elementalBonus = 0f)
            : this(new EquipmentDefinition(name, name, 1, 1, attack, health, defense,
                EquipmentKind.Equipment, element, elementalBonus))
        {
        }
    }

    public sealed partial class EquipmentInventory
    {
        public const int Width = 3, Height = 3;
        // 이전 직사각형 생성/확장 API의 한도다. 현행 칸 해금은 MaximumCells를 사용한다.
        public const int MaximumDimension = 9;
        public int Columns
        {
            get; private set;
        }
        public int Rows
        {
            get; private set;
        }
        readonly List<EquipmentItem> items = new List<EquipmentItem>();
        readonly System.Collections.ObjectModel.ReadOnlyCollection<EquipmentItem> view;
        readonly Dictionary<int, EquipmentItem> owned = new Dictionary<int, EquipmentItem>();
        readonly Dictionary<int, Vector2Int> placements = new Dictionary<int, Vector2Int>();
        readonly Dictionary<int, ElementValues> attachments = new Dictionary<int, ElementValues>();
        readonly Dictionary<Vector2Int, int> cells = new Dictionary<Vector2Int, int>();
        int nextId = 1, cachedAttack, cachedHealth, cachedDefense;
        public int PetCapacity { get; private set; } = int.MaxValue;
        public int PlacedPetCount
        {
            get
            {
                int count = 0;
                foreach (int id in placements.Keys)
                    if (owned[id].Definition.Kind == EquipmentKind.Pet) count++;
                return count;
            }
        }

        public void SetPetCapacity(int value)
        {
            value = Math.Max(1, value);
            if (PetCapacity == value) return;
            // Existing over-capacity saves keep every placement; only new placements are blocked.
            PetCapacity = value;
            Changed();
        }
        ElementValues cachedBonus;
        bool dirty = true;
        public IReadOnlyList<EquipmentItem> Items => view;
        public int Capacity
        {
            get; private set;
        }
        public int EquippedCount => placements.Count;
        public int Version
        {
            get; private set;
        }
        public int UsedCells
        {
            get; private set;
        }
        public int AttackSourceId
        {
            get; private set;
        }
        public bool PetEquipped
        {
            get
            {
                foreach (var placement in placements)
                    if (owned[placement.Key].Definition.Kind == EquipmentKind.Pet)
                        return true;
                return false;
            }
        }
        public EquipmentInventory(int capacity = Width * Height, int columns = Width, int rows = Height)
        {
            Columns = Mathf.Clamp(columns, 1, MaximumDimension);
            Rows = Mathf.Clamp(rows, 1, MaximumDimension);
            InitializeRectangle(Columns, Rows);
            Capacity = Mathf.Clamp(capacity, 1, Columns * Rows);
            view = items.AsReadOnly();
        }
        public int Add(EquipmentItem item)
        {
            if (item == null || item.Definition == null)
                return 0;
            // 동일 객체를 전달해도 별도의 개별 장비로 보유한다.
            var copy = new EquipmentItem(item.Definition) { Id = nextId++ };
            owned.Add(copy.Id, copy);
            items.Add(copy);
            Changed();
            return copy.Id;
        }

        public EquipmentStateDto[] Capture()
        {
            var result = new EquipmentStateDto[items.Count];
            for (int index = 0; index < items.Count; index++)
            {
                EquipmentItem item = items[index];
                bool placed = placements.TryGetValue(item.Id, out Vector2Int position);
                result[index] = new EquipmentStateDto
                {
                    InstanceId = item.Id,
                    DefinitionId = item.Definition.Id,
                    Placed = placed,
                    X = position.x,
                    Y = position.y,
                    PetAttackBonus = item.PetAttackBonus
                };
            }

            return result;
        }

        public static EquipmentInventory Restore(EquipmentStateDto[] data, int columns, int rows)
            => Restore(data, columns, rows, 5);

        public static EquipmentInventory Restore(EquipmentStateDto[] data, int columns, int rows,
            int schemaVersion, GridCellDto[] shape = null, int expansionCredits = 0)
        {
            if (data == null || columns < Width || rows < Height
                || columns > (schemaVersion < 6 ? MaximumDimension : MaximumCells)
                || rows > (schemaVersion < 6 ? MaximumDimension : MaximumCells))
            {
                throw new System.IO.InvalidDataException("배낭 저장 크기 또는 목록이 올바르지 않습니다.");
            }

            var inventory = new EquipmentInventory();
            if (schemaVersion < 6)
                inventory.InitializeRectangle(columns, rows);
            else
                inventory.RestoreShape(shape, expansionCredits, columns, rows);
            foreach (EquipmentStateDto saved in data)
            {
                EquipmentDefinition definition = saved == null ? null : EquipmentCatalog.Find(saved.DefinitionId);
                if (definition == null || saved.InstanceId < 1 || saved.InstanceId == int.MaxValue
                    || inventory.owned.ContainsKey(saved.InstanceId) || saved.PetAttackBonus < 0
                    || (definition.Kind != EquipmentKind.Pet && saved.PetAttackBonus != 0))
                {
                    throw new System.IO.InvalidDataException("배낭 저장 ID가 중복되거나 정의가 없습니다.");
                }

                var item = new EquipmentItem(definition)
                {
                    Id = saved.InstanceId,
                    PetAttackBonus = schemaVersion < 5 ? 0 : saved.PetAttackBonus
                };
                inventory.owned.Add(item.Id, item);
                inventory.items.Add(item);
                inventory.nextId = Math.Max(inventory.nextId, item.Id + 1);
                if (saved.Placed && !inventory.Place(item.Id, saved.X, saved.Y))
                {
                    throw new System.IO.InvalidDataException("저장된 배낭 배치가 현재 장비 크기와 맞지 않습니다: " + definition.Id);
                }
            }

            inventory.Changed();
            return inventory;
        }
        public EquipmentItem Find(int id) => owned.TryGetValue(id, out EquipmentItem item) ? item : null;
        public int AtCell(int x, int y) => cells.TryGetValue(new Vector2Int(x, y), out int id) ? id : 0;
        public bool Position(int id, out Vector2Int position) => placements.TryGetValue(id, out position);
        public bool Expand(int columns, int rows)
        {
            if (columns < Columns || rows < Rows || columns > MaximumDimension || rows > MaximumDimension)
                return false;
            if (columns == Columns && rows == Rows)
                return true;
            if (MinX != 0 || MinY != 0 || columns * rows > MaximumCells)
                return false;
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                    unlockedCells.Add(new Vector2Int(x, y));
            RefreshBounds();
            ExpansionCredits = Math.Min(ExpansionCredits, MaximumCells - UnlockedCount);
            Changed();
            return true;
        }
        public bool IsPlaced(int id) => placements.ContainsKey(id);
        public bool IsEquipped(int index) => index >= 0 && index < items.Count && IsPlaced(items[index].Id);
        public bool CanPlace(int id, int x, int y)
        {
            EquipmentItem item = Find(id);
            if (item == null || (!IsPlaced(id) && placements.Count >= Capacity))
                return false;
            EquipmentDefinition definition = item.Definition;
            if (definition.Kind == EquipmentKind.Pet && !IsPlaced(id) && PlacedPetCount >= PetCapacity)
                return false;
            if (definition.Width < 1 || definition.Height < 1
                || definition.Width > Columns || definition.Height > Rows
                || x < MinX || y < MinY || x > MaxX - definition.Width + 1 || y > MaxY - definition.Height + 1)
                return false;
            for (int row = y; row < y + definition.Height; row++)
                for (int col = x; col < x + definition.Width; col++)
                    if (!IsUnlocked(col, row) || (AtCell(col, row) != 0 && AtCell(col, row) != id))
                        return false;
            return true;
        }
        public bool Place(int id, int x, int y)
        {
            if (!CanPlace(id, x, y))
                return false;
            if (placements.TryGetValue(id, out Vector2Int old) && old == new Vector2Int(x, y))
                return true;
            ClearCells(id);
            EquipmentDefinition definition = owned[id].Definition;
            for (int row = y; row < y + definition.Height; row++)
                for (int col = x; col < x + definition.Width; col++)
                    cells[new Vector2Int(col, row)] = id;
            placements[id] = new Vector2Int(x, y);
            Changed();
            return true;
        }
        public bool Remove(int id)
        {
            if (!placements.Remove(id))
                return false;
            ClearCells(id);
            Changed();
            return true;
        }
        public bool Sell(int id)
        {
            EquipmentItem item = Find(id);
            if (item == null) return false;
            ClearCells(id);
            placements.Remove(id);
            owned.Remove(id);
            items.Remove(item);
            Changed();
            return true;
        }
        void ClearCells(int id)
        {
            foreach (Vector2Int position in unlockedCells)
                if (AtCell(position.x, position.y) == id)
                    cells.Remove(position);
        }
        public bool Toggle(int index)
        {
            if (index < 0 || index >= items.Count)
                return false;
            int id = items[index].Id;
            if (IsPlaced(id))
                return Remove(id);
            for (int y = MinY; y <= MaxY; y++)
                for (int x = MinX; x <= MaxX; x++)
                    if (Place(id, x, y))
                        return true;
            return false;
        }
        void Changed()
        {
            Version++;
            dirty = true;
        }
        public int StoneTarget(int id)
        {
            EquipmentItem item = Find(id);
            if (item == null || item.Definition.Kind != EquipmentKind.Stone
                || !placements.TryGetValue(id, out Vector2Int position))
                return 0;
            int target = AtCell(position.x - 1, position.y);
            if (target == 0)
                return 0;
            EquipmentKind kind = owned[target].Definition.Kind;
            return kind == EquipmentKind.Equipment || kind == EquipmentKind.Staff ? target : 0;
        }
        public ElementValues Attachment(int id)
        {
            Rebuild();
            return attachments.TryGetValue(id, out ElementValues value) ? value : new ElementValues();
        }
        static void AddBonus(ref ElementValues values, Element element, float amount)
        {
            switch (element)
            {
                case Element.Water:
                    values.water += amount;
                    break;
                case Element.Fire:
                    values.fire += amount;
                    break;
                case Element.Lightning:
                    values.lightning += amount;
                    break;
                case Element.Wind:
                    values.wind += amount;
                    break;
                case Element.Earth:
                    values.earth += amount;
                    break;
            }
        }
        void Rebuild()
        {
            if (!dirty)
                return;
            cachedAttack = cachedHealth = cachedDefense = UsedCells = AttackSourceId = 0;
            cachedBonus = new ElementValues();
            attachments.Clear();
            foreach (var placement in placements)
            {
                EquipmentItem item = owned[placement.Key];
                UsedCells += item.Definition.Width * item.Definition.Height;
                if (item.Definition.Kind == EquipmentKind.Stone)
                {
                    int target = StoneTarget(item.Id);
                    if (target == 0)
                        continue;
                    attachments.TryGetValue(target, out ElementValues value);
                    AddBonus(ref value, item.element, item.elementalBonus);
                    attachments[target] = value;
                    continue;
                }
                if (item.Definition.Kind == EquipmentKind.Pet)
                    continue;
                if (item.Definition.Kind == EquipmentKind.Staff && (AttackSourceId == 0 || item.Id < AttackSourceId))
                    AttackSourceId = item.Id;
                cachedAttack = StageRules.Add(cachedAttack, item.attack);
                cachedHealth = StageRules.Add(cachedHealth, item.health);
                cachedDefense = StageRules.Add(cachedDefense, item.defense);
                AddBonus(ref cachedBonus, item.element, item.elementalBonus);
            }
            // 현재 단일 공격 경로는 가장 먼저 획득한 배치 지팡이를 출처로 삼는다.
            // 다른 장비에 붙은 효과를 전역 공격 보너스로 합산하지 않는다.
            if (attachments.TryGetValue(AttackSourceId, out ElementValues sourceBonus))
            {
                cachedBonus.water += sourceBonus.water;
                cachedBonus.fire += sourceBonus.fire;
                cachedBonus.lightning += sourceBonus.lightning;
                cachedBonus.wind += sourceBonus.wind;
                cachedBonus.earth += sourceBonus.earth;
            }
            RebuildBuildBonuses();
            RebuildSynergies();
            dirty = false;
        }
        public void Stats(out int attack, out int health, out int defense, out ElementValues bonus)
        {
            Rebuild();
            attack = cachedAttack;
            health = cachedHealth;
            defense = cachedDefense;
            bonus = cachedBonus;
        }
    }
}
