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

    [Serializable]
    public sealed class EquipmentItem
    {
        public string name;
        public int attack, health, defense;
        public Element element;
        public float elementalBonus;
        public EquipmentItem(string name, int attack, int health, int defense,
            Element element = Element.Neutral, float elementalBonus = 0f)
        {
            this.name = name; this.attack = attack; this.health = health;
            this.defense = defense; this.element = element; this.elementalBonus = elementalBonus;
        }
    }

    public sealed class EquipmentInventory
    {
        readonly List<EquipmentItem> items = new List<EquipmentItem>();
        readonly HashSet<int> equipped = new HashSet<int>();
        public IReadOnlyList<EquipmentItem> Items => items;
        public int Capacity { get; }
        public int EquippedCount => equipped.Count;
        public EquipmentInventory(int capacity) { Capacity = Mathf.Max(1, capacity); }
        public void Add(EquipmentItem item) { if (item != null) items.Add(item); }
        public bool IsEquipped(int index) => equipped.Contains(index);
        public bool Toggle(int index)
        {
            if (index < 0 || index >= items.Count) return false;
            if (equipped.Remove(index)) return true;
            if (equipped.Count >= Capacity) return false;
            equipped.Add(index);
            return true;
        }
        public void Stats(out int attack, out int health, out int defense, out ElementValues bonus)
        {
            attack = health = defense = 0;
            bonus = new ElementValues();
            foreach (int index in equipped)
            {
                EquipmentItem item = items[index];
                attack += item.attack; health += item.health; defense += item.defense;
                switch (item.element)
                {
                    case Element.Water: bonus.water += item.elementalBonus; break;
                    case Element.Fire: bonus.fire += item.elementalBonus; break;
                    case Element.Lightning: bonus.lightning += item.elementalBonus; break;
                    case Element.Wind: bonus.wind += item.elementalBonus; break;
                }
            }
        }
    }
}
