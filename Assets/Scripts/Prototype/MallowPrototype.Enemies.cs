using System.Collections.Generic;
using UnityEngine;

namespace MallowSpellpack
{
    public sealed partial class MallowPrototype
    {
        private readonly Dictionary<string, EnemyDefinitionDto> enemyDefinitions = new Dictionary<string, EnemyDefinitionDto>();
        private readonly Dictionary<string, EnemyAttackDto> enemyAttacks = new Dictionary<string, EnemyAttackDto>();
        private readonly Dictionary<string, Queue<SlimeEnemy>> enemyPools = new Dictionary<string, Queue<SlimeEnemy>>();
        private ulong nextEnemySpawnId;
        public int CreatedEnemyCount { get; private set; }

        private void PrepareEnemies()
        {
            foreach (EnemyAttackDto attack in gameData.EnemyAttacks)
                enemyAttacks.Add(attack.Id, attack);
            foreach (EnemyDefinitionDto definition in gameData.Enemies)
            {
                enemyDefinitions.Add(definition.Id, definition);
                var pool = new Queue<SlimeEnemy>(MaxEnemies);
                enemyPools.Add(definition.Id, pool);
                int warmCount = definition.Id == "slime" || definition.Id == "swarm_slime" ? 6 : 2;
                for (int i = 0; i < warmCount; i++)
                {
                    SlimeEnemy enemy = NewEnemy(definition.Id, false);
                    enemy.BuildVisuals(this, false, definition.Id);
                    enemy.ReturnToPool();
                    pool.Enqueue(enemy);
                }
            }
            enemyPools.Add("boss", new Queue<SlimeEnemy>(1));
        }

        private SlimeEnemy NewEnemy(string id, bool boss)
        {
            var go = new GameObject(boss ? "BossSlime" : id);
            go.SetActive(false);
            go.transform.SetParent(runtimeRoot, false);
            CreatedEnemyCount++;
            return go.AddComponent<SlimeEnemy>();
        }

        private void ReleaseInactiveEnemies()
        {
            // 피해 처리 중에는 목록을 바꾸지 않는다. 모든 공격의 순회를 마친 경계에서 회수한다.
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                SlimeEnemy enemy = enemies[i];
                if (enemy != null && enemy.Alive)
                    continue;
                enemies.RemoveAt(i);
                if (enemy != null)
                    RecycleEnemy(enemy);
            }
        }

        private void RecycleEnemy(SlimeEnemy enemy)
        {
            if (enemy.InPool)
                return;
            string key = enemy.IsBoss ? "boss" : enemy.DefinitionId;
            enemy.ReturnToPool();
            if (enemyPools.TryGetValue(key, out Queue<SlimeEnemy> pool) && pool.Count < (enemy.IsBoss ? 1 : MaxEnemies))
                pool.Enqueue(enemy);
            else
                Destroy(enemy.gameObject);
        }

        private SlimeEnemy CreatePooledEnemy(Vector2 point, Element element, bool boss, string id)
        {
            string key = boss ? "boss" : id;
            Queue<SlimeEnemy> pool = enemyPools[key];
            SlimeEnemy enemy = null;
            while (pool.Count > 0 && enemy == null)
                enemy = pool.Dequeue();
            if (enemy == null)
                enemy = NewEnemy(id, boss);
            EnemyDefinitionDto definition = boss ? null : enemyDefinitions[id];
            EnemyStats stats = boss ? StageBalance.Stats(Stage, EnemyHealth, true)
                : StageBalance.Stats(Stage, EnemyHealth, definition);
            enemy.transform.position = point;
            enemy.Initialize(this, element, stats.Health,
                EnemySpeed * (boss ? 1 : definition.SpeedMultiplier), boss, stats.Gold, stats.Experience,
                definition, enemyAttacks[boss ? enemyDefinitions["slime"].AttackId : definition.AttackId], ++nextEnemySpawnId);
            enemy.ContactDamage = stats.Attack;
            enemy.Resistance = EnemyResistance;
            enemy.gameObject.SetActive(true);
            enemies.Add(enemy);
            return enemy;
        }

        public SlimeEnemy SpawnEnemy(Vector2 point, Element element, string definitionId)
        {
            if (!Farming || CombatPaused || !enemyDefinitions.ContainsKey(definitionId))
                return null;
            ReleaseInactiveEnemies();
            if (enemies.Count >= Mathf.Clamp(EnemyLimit, 1, MaxEnemies))
                return null;
            return CreatePooledEnemy(point, element, false, definitionId);
        }

        private SlimeEnemy SpawnGroupAt(Vector2 point)
        {
            ReleaseInactiveEnemies();
            int limit = Mathf.Clamp(EnemyLimit, 1, MaxEnemies);
            if (enemies.Count >= limit)
                return null;
            int total = 0;
            foreach (EnemySpawnDto row in gameData.EnemySpawns)
                if (Stage >= row.FirstStage && (row.LastStage == 0 || Stage <= row.LastStage))
                    total += row.Weight;
            int roll = Random.Range(0, total);
            EnemySpawnDto chosen = null;
            foreach (EnemySpawnDto row in gameData.EnemySpawns)
            {
                if (Stage < row.FirstStage || (row.LastStage != 0 && Stage > row.LastStage))
                    continue;
                roll -= row.Weight;
                if (roll < 0)
                {
                    chosen = row;
                    break;
                }
            }
            if (chosen == null)
                return null;
            int count = Mathf.Min(Random.Range(chosen.GroupMin, chosen.GroupMax + 1), limit - enemies.Count);
            SlimeEnemy first = null;
            for (int i = 0; i < count; i++)
            {
                Vector2 position = point + Random.insideUnitCircle * (i == 0 ? 0 : .55f);
                position.x = Mathf.Clamp(position.x, ArenaBounds.xMin, ArenaBounds.xMax);
                position.y = Mathf.Clamp(position.y, ArenaBounds.yMin, ArenaBounds.yMax);
                SlimeEnemy enemy = CreatePooledEnemy(position, (Element)Random.Range(1, 5), false, chosen.EnemyId);
                if (first == null)
                    first = enemy;
            }
            return first;
        }
    }
}
