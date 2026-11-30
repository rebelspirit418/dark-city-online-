using System.Collections.Generic;
using DarkCity.Combat;
using UnityEngine;

namespace DarkCity.Progression
{
    /// <summary>
    /// Sends enemies based on SystemAlert: calm = occasional street thugs, watched = security,
    /// hunted = operatives, lockdown = Agents. Spawns out of view around the player.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        public Transform player;
        public GameObject enemyPrefab;          // needs CharacterController + Health + AgentAI; capsule fallback otherwise
        public Material[] rankMaterials;        // Thug, Security, Operative, Agent
        public int maxAlive = 6;
        public float minDistance = 16f, maxDistance = 30f, despawnDistance = 110f;
        public float calmInterval = 40f, alertInterval = 12f;

        readonly List<AgentAI> _alive = new List<AgentAI>();
        float _timer;

        void Update()
        {
            _alive.RemoveAll(a => !a);
            if (!player) { var p = GameObject.FindGameObjectWithTag("Player"); if (p) player = p.transform; else return; }
            for (int i = _alive.Count - 1; i >= 0; i--)
                if (Vector3.Distance(_alive[i].transform.position, player.position) > despawnDistance) { Destroy(_alive[i].gameObject); _alive.RemoveAt(i); }

            int level = SystemAlert.Instance ? SystemAlert.Instance.Level : 0;
            float interval = level == 0 ? calmInterval : alertInterval / level;
            _timer += Time.deltaTime;
            if (_timer < interval || _alive.Count >= maxAlive) return;
            _timer = 0f;

            EnemyRank rank = level switch
            {
                0 => EnemyRank.Thug,
                1 => Random.value < 0.6f ? EnemyRank.Security : EnemyRank.Thug,
                2 => Random.value < 0.6f ? EnemyRank.Operative : EnemyRank.Security,
                _ => Random.value < 0.35f ? EnemyRank.Agent : EnemyRank.Operative
            };
            int count = level == 0 ? Random.Range(1, 3) : Random.Range(1, 2 + level);
            Vector2 dir = Random.insideUnitCircle.normalized;
            Vector3 center = player.position + new Vector3(dir.x, 0f, dir.y) * Random.Range(minDistance, maxDistance);
            for (int i = 0; i < count && _alive.Count < maxAlive; i++)
                _alive.Add(Spawn(center + new Vector3(Random.Range(-2f, 2f), 1.1f, Random.Range(-2f, 2f)), rank));
        }

        public AgentAI Spawn(Vector3 pos, EnemyRank rank)
        {
            GameObject go;
            if (enemyPrefab) go = Instantiate(enemyPrefab, pos, Quaternion.identity);
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(go.GetComponent<CapsuleCollider>());
                go.transform.position = pos;
                var cc = go.AddComponent<CharacterController>();
                cc.height = 1.9f; cc.radius = 0.35f;
                go.AddComponent<Health>();
                go.AddComponent<AgentAI>();
                go.AddComponent<Animation.ProceduralHumanoid>();
                go.AddComponent<Animation.ProceduralAnimator>();
            }
            int r = (int)rank;
            if (rankMaterials != null && r < rankMaterials.Length && rankMaterials[r])
                go.GetComponent<Renderer>().sharedMaterial = rankMaterials[r];
            go.name = rank.ToString();
            var ai = go.GetComponent<AgentAI>();
            ai.ApplyRank(rank);
            ai.target = player;
            return ai;
        }
    }
}
