using System;
using System.Collections.Generic;
using UnityEngine;

namespace MallowSpellpack
{
    public enum SkillId
    {
        WaterBolt = 0, FireArea = 1, Earthquake = 2
    }

    [Serializable]
    public sealed class LevelUpRules
    {
        // 2026-10-31 사용 가능한 프로토타입 완성 요청에 따른 조정 가능한 임시 기준.
        [Min(1)] public int FirstExperienceCost = 70;
        [Min(0)] public int ExperienceIncrement = 70;
        [Min(0)] public float ExperienceCorrection = .01f;
        public float[] RankPower = { 1f, 1.1f, 1.2f, 1.3f, 1.4f };
        [Min(1)] public int FallbackGold = 10;
        public bool SelectionTimingConfigured = true;
        [Min(.1f)] public float CardEntranceDuration = .6f;
        public bool CardToolsConfigured = true;
        [Min(0)] public int DeletesPerChoice = 1, ExclusionsPerChoice = 1;
        public bool RedistributionConfigured = true;
        public const int MaxRank = 5, ActiveSlots = 5;
        public const float SelectionSeconds = 5f;

        public void ApplyPrototypeDefaults()
        {
            // 이전 '준비 중' 직렬화 값만 이행한다. 유효한 사용자 조정값은 유지한다.
            if (Configured && CardToolsConfigured && RedistributionConfigured)
                return;
            if (FirstExperienceCost <= 0)
                FirstExperienceCost = 70;
            if (ExperienceIncrement <= 0)
                ExperienceIncrement = 70;
            if (ExperienceCorrection <= 0)
                ExperienceCorrection = .01f;
            if (!RankTableConfigured)
                RankPower = new[] { 1f, 1.1f, 1.2f, 1.3f, 1.4f };
            if (FallbackGold <= 0)
                FallbackGold = 10;
            if (!CardToolsConfigured)
            {
                DeletesPerChoice = 1;
                ExclusionsPerChoice = 1;
            }
            SelectionTimingConfigured = CardToolsConfigured = RedistributionConfigured = true;
        }

        public bool Configured => FirstExperienceCost > 0 && RankTableConfigured && FallbackGold > 0
            && SelectionTimingConfigured;
        public bool RankTableConfigured
        {
            get
            {
                if (RankPower == null || RankPower.Length != MaxRank)
                    return false;
                for (int i = 0; i < RankPower.Length; i++)
                    if (float.IsNaN(RankPower[i]) || float.IsInfinity(RankPower[i]) || RankPower[i] <= 0)
                        return false;
                return true;
            }
        }
        public int NextCost(int current)
        {
            double value = (double)current + Math.Max(0, ExperienceIncrement)
                + current * Math.Max(0, ExperienceCorrection);
            return (int)Math.Min(int.MaxValue, Math.Max(1, Math.Ceiling(value)));
        }
        public float Multiplier(int rank) => RankTableConfigured
            ? RankPower[Mathf.Clamp(rank, 1, MaxRank) - 1] : 1f;
    }

    public sealed class SkillDefinition
    {
        public readonly SkillId Id;
        public readonly string Name;
        public readonly Element Element;
        public SkillDefinition(SkillId id, string name, Element element)
        {
            Id = id;
            Name = name;
            Element = element;
        }
    }

    public readonly struct SkillCard
    {
        public readonly bool IsGold;
        public readonly SkillId Skill;
        public SkillCard(SkillId skill)
        {
            Skill = skill;
            IsGold = false;
        }
        public static SkillCard Gold => new SkillCard(true);
        SkillCard(bool gold)
        {
            Skill = default;
            IsGold = gold;
        }
    }

    // 소규모 프로토타입: ID 조회는 Dictionary, 추첨은 유효 ID 목록에서 처리한다.
    public sealed class SkillProgression
    {
        public readonly Dictionary<SkillId, SkillDefinition> Definitions = new Dictionary<SkillId, SkillDefinition>
        {
            { SkillId.WaterBolt, new SkillDefinition(SkillId.WaterBolt, "물방울", Element.Water) },
            { SkillId.FireArea, new SkillDefinition(SkillId.FireArea, "불꽃 장판", Element.Fire) }
        };
        readonly Dictionary<SkillId, int> ranks = new Dictionary<SkillId, int>();
        readonly HashSet<SkillId> excluded = new HashSet<SkillId>();
        readonly List<SkillId> candidates = new List<SkillId>();
        readonly SkillCard[] cards = new SkillCard[3];
        readonly Dictionary<SkillId, int[]> enhancements = new Dictionary<SkillId, int[]>();
        public long SpentEnhancementGold
        {
            get; private set;
        }
        public const int MaxEnhancement = 10;
        public IReadOnlyList<SkillCard> Cards => cards;
        public int Level { get; private set; } = 1;
        public int RequiredExperience
        {
            get; private set;
        }
        public int Selected { get; private set; } = -1;
        public bool Choosing
        {
            get; private set;
        }
        public bool Redistributing
        {
            get; private set;
        }
        public int RedistributionRemaining
        {
            get; private set;
        }
        public int SkillChoices
        {
            get; private set;
        }
        public int Version
        {
            get; private set;
        }
        public int RerollsRemaining
        {
            get; private set;
        }
        public int DeletesRemaining
        {
            get; private set;
        }
        public int ExclusionsRemaining
        {
            get; private set;
        }
        public float ChoiceStarted
        {
            get; private set;
        }
        public float SelectionDeadline
        {
            get; private set;
        }
        public event Action Changed;

        public SkillProgression(LevelUpRules rules, bool earthAvailable = false)
        {
            RequiredExperience = Math.Max(0, rules.FirstExperienceCost);
            if (earthAvailable)
                Definitions.Add(SkillId.Earthquake, new SkillDefinition(SkillId.Earthquake, "땅울림", Element.Earth));
            foreach (SkillDataDto definition in GameData.Current.Skills)
            {
                if (Definitions.ContainsKey(definition.Id))
                {
                    Definitions[definition.Id] = new SkillDefinition(definition.Id, definition.Name, definition.Element);
                }
            }
            RestoreInitialSkills();
        }

        public SkillProgressDto Capture(LevelUpRules rules, float now)
        {
            var saved = new SkillProgressDto
            {
                Level = Level,
                RequiredExperience = RequiredExperience,
                SkillChoices = SkillChoices,
                SpentGold = SpentEnhancementGold,
                Choosing = Choosing,
                Redistributing = Redistributing,
                RedistributionRemaining = RedistributionRemaining,
                Skills = new SkillStateDto[Definitions.Count]
            };
            int index = 0;
            foreach (SkillId id in Definitions.Keys)
            {
                saved.Skills[index++] = new SkillStateDto
                {
                    Id = id,
                    Rank = Rank(id),
                    DamageLevel = Enhancement(id, false),
                    SizeLevel = Enhancement(id, true),
                    Excluded = excluded.Contains(id)
                };
            }

            if (Choosing)
            {
                float entranceDuration = Mathf.Max(.1f, rules.CardEntranceDuration);
                saved.Selection = new CardStateDto
                {
                    Gold = new bool[cards.Length],
                    Skills = new SkillId[cards.Length],
                    Selected = Selected,
                    Rerolls = RerollsRemaining,
                    Deletes = DeletesRemaining,
                    Exclusions = ExclusionsRemaining,
                    EntranceRemaining = Mathf.Clamp(ChoiceStarted + entranceDuration - now, 0, entranceDuration),
                    SelectionRemaining = Mathf.Clamp(SelectionDeadline - now, 0,
                        entranceDuration + LevelUpRules.SelectionSeconds)
                };
                for (int slot = 0; slot < cards.Length; slot++)
                {
                    saved.Selection.Gold[slot] = cards[slot].IsGold;
                    saved.Selection.Skills[slot] = cards[slot].Skill;
                }
            }

            return saved;
        }

        public void Restore(SkillProgressDto saved, LevelUpRules rules, float now,
            int schemaVersion = PlayerSaveDto.CurrentSchemaVersion)
        {
            if (schemaVersion < 1 || schemaVersion > PlayerSaveDto.CurrentSchemaVersion
                || saved == null || saved.Level < 1 || saved.RequiredExperience < 1 || saved.SkillChoices < 0
                || saved.SpentGold < 0 || saved.Skills == null || saved.Skills.Length != Definitions.Count
                || saved.RedistributionRemaining < 0 || saved.RedistributionRemaining > saved.SkillChoices)
            {
                throw new System.IO.InvalidDataException("스킬 저장 상태가 올바르지 않습니다.");
            }

            ranks.Clear();
            excluded.Clear();
            enhancements.Clear();
            var seen = new HashSet<SkillId>();
            foreach (SkillStateDto state in saved.Skills)
            {
                if (state == null || !Definitions.ContainsKey(state.Id) || !seen.Add(state.Id)
                    || state.Rank < 0 || state.Rank > LevelUpRules.MaxRank || state.DamageLevel < 0
                    || state.DamageLevel > MaxEnhancement || state.SizeLevel < 0 || state.SizeLevel > MaxEnhancement)
                {
                    throw new System.IO.InvalidDataException("스킬 저장 ID/강화 단계가 올바르지 않습니다.");
                }

                if (state.Rank > 0)
                {
                    ranks[state.Id] = state.Rank;
                }

                enhancements[state.Id] = new[] { state.DamageLevel, state.SizeLevel };
                if (state.Excluded)
                {
                    excluded.Add(state.Id);
                }
            }

            Level = saved.Level;
            RequiredExperience = saved.RequiredExperience;
            SkillChoices = saved.SkillChoices;
            SpentEnhancementGold = saved.SpentGold;
            Redistributing = saved.Redistributing;
            RedistributionRemaining = saved.RedistributionRemaining;
            // Unity의 인라인 직렬화는 null을 기본 필드가 채워진 빈 객체로 기록할 수 있다.
            // 이전 형식만 엄격한 빈 객체 판정으로 이행하고, 새 형식은 명시적 상태를 사용한다.
            Choosing = schemaVersion == 1 ? !EmptySelection(saved.Selection) : saved.Choosing;
            if (!Choosing && !EmptySelection(saved.Selection))
            {
                throw new System.IO.InvalidDataException("선택 진행 여부와 카드 저장 내용이 일치하지 않습니다.");
            }
            if (Redistributing && (!Choosing || RedistributionRemaining == 0))
            {
                throw new System.IO.InvalidDataException("재분배 저장 회차가 올바르지 않습니다.");
            }

            if (Choosing)
            {
                CardStateDto selection = saved.Selection;
                float entranceDuration = Mathf.Max(.1f, rules.CardEntranceDuration);
                float selectionDuration = entranceDuration + LevelUpRules.SelectionSeconds;
                const float timeTolerance = .01f;
                if (selection == null || selection.Gold == null || selection.Skills == null || selection.Gold.Length != cards.Length
                    || selection.Skills.Length != cards.Length || selection.Selected < -1 || selection.Selected >= cards.Length
                    || selection.Rerolls < 0 || selection.Rerolls > 1 || selection.Deletes < 0
                    || selection.Deletes > rules.DeletesPerChoice || selection.Exclusions < 0
                    || selection.Exclusions > rules.ExclusionsPerChoice || !Finite(selection.EntranceRemaining)
                    || !Finite(selection.SelectionRemaining) || selection.EntranceRemaining < 0
                    || selection.SelectionRemaining < 0 || selection.EntranceRemaining > entranceDuration + timeTolerance
                    || selection.SelectionRemaining > selectionDuration + timeTolerance)
                {
                    throw new System.IO.InvalidDataException("카드 선택 저장 상태가 올바르지 않습니다.");
                }

                for (int slot = 0; slot < cards.Length; slot++)
                {
                    SkillId id = selection.Skills[slot];
                    if (!selection.Gold[slot] && (!Definitions.ContainsKey(id) || Rank(id) >= LevelUpRules.MaxRank || excluded.Contains(id)))
                    {
                        throw new System.IO.InvalidDataException("저장된 카드 후보가 현재 상태와 맞지 않습니다.");
                    }

                    cards[slot] = selection.Gold[slot] ? SkillCard.Gold : new SkillCard(id);
                }

                Selected = selection.Selected;
                RerollsRemaining = selection.Rerolls;
                DeletesRemaining = selection.Deletes;
                ExclusionsRemaining = selection.Exclusions;
                ChoiceStarted = now - entranceDuration + Mathf.Min(selection.EntranceRemaining, entranceDuration);
                SelectionDeadline = now + Mathf.Min(selection.SelectionRemaining, selectionDuration);
            }
            else
            {
                Selected = -1;
                RerollsRemaining = DeletesRemaining = ExclusionsRemaining = 0;
                ChoiceStarted = SelectionDeadline = 0;
                Array.Clear(cards, 0, cards.Length);
            }

            Version++;
        }

        private static bool EmptySelection(CardStateDto selection)
        {
            return selection == null || ((selection.Gold == null || selection.Gold.Length == 0)
                && (selection.Skills == null || selection.Skills.Length == 0) && selection.Selected == -1
                && selection.Rerolls == 0 && selection.Deletes == 0 && selection.Exclusions == 0
                && selection.EntranceRemaining == 0 && selection.SelectionRemaining == 0);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        public int Rank(SkillId id) => ranks.TryGetValue(id, out int rank) ? rank : 0;
        public bool IsExcluded(SkillId id) => excluded.Contains(id);
        public int Enhancement(SkillId id, bool size) => enhancements.TryGetValue(id, out int[] values) ? values[size ? 1 : 0] : 0;
        public int EnhancementCost(SkillId id, bool size) => 20 * (Enhancement(id, size) + 1);
        public float DamageMultiplier(SkillId id) => 1 + Enhancement(id, false) * .05f;
        public float SizeMultiplier(SkillId id) => 1 + Enhancement(id, true) * .05f;
        public bool Enhance(SkillId id, bool size, int gold, out int cost)
        {
            cost = 0;
            if (Choosing || Rank(id) <= 0 || Enhancement(id, size) >= MaxEnhancement)
                return false;
            int required = EnhancementCost(id, size);
            if (gold < required)
                return false;
            if (!enhancements.TryGetValue(id, out int[] values))
                enhancements[id] = values = new int[2];
            values[size ? 1 : 0]++;
            cost = required;
            SpentEnhancementGold += cost;
            Version++;
            return true;
        }
        public void DelayChoice(float duration)
        {
            if (!Choosing || duration <= 0)
                return;
            ChoiceStarted += duration;
            SelectionDeadline += duration;
        }
        void RestoreInitialSkills()
        {
            ranks.Clear();
            ranks[SkillId.WaterBolt] = 1;
            ranks[SkillId.FireArea] = 1;
        }
        public bool CanBegin(int experience, LevelUpRules rules) => rules.Configured && !Choosing
            && Level < int.MaxValue && RequiredExperience > 0 && experience >= RequiredExperience;
        // 통화 변경은 월드가 단일 진입점에서 처리하고, 알림은 반영 이후에만 보낸다.
        public bool Begin(int experience, LevelUpRules rules, float now, out int cost)
        {
            cost = 0;
            if (!CanBegin(experience, rules))
                return false;
            cost = RequiredExperience;
            Level++;
            RequiredExperience = rules.NextCost(RequiredExperience);
            OpenChoice(rules, now);
            return true;
        }
        void OpenChoice(LevelUpRules rules, float now)
        {
            Choosing = true;
            Selected = -1;
            RerollsRemaining = 1;
            DeletesRemaining = rules.CardToolsConfigured ? rules.DeletesPerChoice : 0;
            ExclusionsRemaining = rules.CardToolsConfigured ? rules.ExclusionsPerChoice : 0;
            ChoiceStarted = now;
            SelectionDeadline = now + Mathf.Max(.1f, rules.CardEntranceDuration) + LevelUpRules.SelectionSeconds;
            FillCandidates();
            for (int i = 0; i < cards.Length; i++)
                cards[i] = Draw();
            Version++;
        }
        void FillCandidates(SkillId? skip = null)
        {
            candidates.Clear();
            foreach (SkillId id in Definitions.Keys)
            {
                if (excluded.Contains(id) || Rank(id) >= LevelUpRules.MaxRank || (skip.HasValue && skip.Value == id))
                    continue;
                if (Rank(id) == 0 && ranks.Count >= LevelUpRules.ActiveSlots)
                    continue;
                candidates.Add(id);
            }
        }
        SkillCard Draw() => candidates.Count == 0 ? SkillCard.Gold
            : new SkillCard(candidates[UnityEngine.Random.Range(0, candidates.Count)]);
        public bool Ready(LevelUpRules rules, float now) => Choosing
            && now >= ChoiceStarted + Mathf.Max(.1f, rules.CardEntranceDuration);
        public bool Select(int slot, LevelUpRules rules, float now)
        {
            if (!Ready(rules, now) || slot < 0 || slot >= cards.Length || now >= SelectionDeadline)
                return false;
            Selected = slot;
            Publish();
            return true;
        }
        public bool Reroll(LevelUpRules rules, float now)
        {
            if (!Ready(rules, now) || now >= SelectionDeadline || RerollsRemaining <= 0)
                return false;
            RerollsRemaining--;
            FillCandidates();
            for (int i = 0; i < cards.Length; i++)
                cards[i] = Draw();
            Selected = -1;
            Version++;
            Publish();
            return true;
        }
        public bool Delete(LevelUpRules rules, float now)
        {
            if (!Ready(rules, now) || now >= SelectionDeadline || DeletesRemaining <= 0 || Selected < 0 || cards[Selected].IsGold)
                return false;
            FillCandidates(cards[Selected].Skill);
            cards[Selected] = Draw();
            DeletesRemaining--;
            Selected = -1;
            Version++;
            Publish();
            return true;
        }
        public bool Exclude(LevelUpRules rules, float now)
        {
            if (!Ready(rules, now) || now >= SelectionDeadline || ExclusionsRemaining <= 0 || Selected < 0 || cards[Selected].IsGold)
                return false;
            SkillId id = cards[Selected].Skill;
            excluded.Add(id);
            FillCandidates();
            ExclusionsRemaining--;
            // 제외한 스킬은 이미 표시한 다른 칸에서도 제거한다.
            for (int i = 0; i < cards.Length; i++)
                if (!cards[i].IsGold && cards[i].Skill == id)
                    cards[i] = Draw();
            Selected = -1;
            Version++;
            Publish();
            return true;
        }
        public bool Resolve(bool automatic, LevelUpRules rules, float now, out SkillCard chosen)
        {
            chosen = default;
            if (!Ready(rules, now))
                return false;
            if (automatic)
            {
                if (now < SelectionDeadline)
                    return false;
                Selected = UnityEngine.Random.Range(0, cards.Length);
            }
            else if (Selected < 0 || now >= SelectionDeadline)
                return false;
            chosen = cards[Selected];
            if (!chosen.IsGold)
            {
                ranks[chosen.Skill] = Math.Min(LevelUpRules.MaxRank, Rank(chosen.Skill) + 1);
                if (!Redistributing)
                    SkillChoices++;
            }
            Choosing = false;
            Selected = -1;
            if (Redistributing)
            {
                if (chosen.IsGold)
                    SkillChoices = Math.Max(0, SkillChoices - 1);
                RedistributionRemaining--;
                if (RedistributionRemaining > 0)
                    OpenChoice(rules, now);
                else
                    Redistributing = false;
            }
            return true;
        }
        public bool BeginRedistribution(LevelUpRules rules, float now, out long refund)
        {
            refund = 0;
            if (!rules.Configured || !rules.RedistributionConfigured || Choosing
                || (SkillChoices <= 0 && SpentEnhancementGold == 0 && excluded.Count == 0))
                return false;
            refund = SpentEnhancementGold;
            SpentEnhancementGold = 0;
            enhancements.Clear();
            RestoreInitialSkills();
            excluded.Clear();
            RedistributionRemaining = SkillChoices;
            Redistributing = RedistributionRemaining > 0;
            if (Redistributing)
                OpenChoice(rules, now);
            Version++;
            return true;
        }
        public bool CanRedistribute => !Choosing && (SkillChoices > 0 || SpentEnhancementGold > 0 || excluded.Count > 0);
        public void Publish() => Changed?.Invoke();
    }
}
