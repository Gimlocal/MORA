using System;
using System.Collections.Generic;
using System.Linq;
using Database;
using UnityEngine;
using static UnityEngine.Mathf;
using Random = UnityEngine.Random;

namespace Stage
{
    public class StageGenerator : MonoBehaviour
    {
        private GameObject _player;
        
        [Header("Database")]
        public RoomDatabase roomDB;

        [Header("Stage Layout")]
        public Vector2Int gridSize = new Vector2Int(6, 6);
        public int minRooms = 10;
        public int maxRooms = 18;
        public Vector2 roomStride = new Vector2(16f, 9f);
        

        [Header("Random")]
        public bool randomSeed = true;
        public int seed;

        [Header("Room Settings")]
        [SerializeField] private GameObject startScanner;
        [SerializeField] private Vector2 startScannerOffset = new Vector2(0f, -1.5f);
        [SerializeField] private int stage = 1;
        [SerializeField, Min(0)] private int specialCount = 2;
        [SerializeField, Range(0f, 1f)] private float normalBias = 0.7f;
        
        private MiniMapController _minimap;
        
        private System.Random _rng;
        
        private class Node
        {
            public Vector2Int GridPos;
            public DoorMask Direction;
            public RoomInfo Type;
            public GameObject Room;
        }

        Dictionary<Vector2Int, Node> _nodes = new();

        private void Start()
        {
            _player = Player.Player.Instance.gameObject;
            _minimap = GameManager.MiniMapController;
            
            SetSeed();
            GenerateRoom();
        }

        private void SetSeed()
        {
            if (randomSeed) seed = Random.Range(int.MinValue, int.MaxValue);
            _rng = new System.Random(seed);
        }

        #region Room Settings
        private void GenerateRoom()
        {
            // 방 초기화
            foreach (Transform c in transform)
            {
                Destroy(c.gameObject);
            }
            _nodes.Clear();

            int targetRooms = Clamp(_rng.Next(minRooms, maxRooms + 1), 1, gridSize.x * gridSize.y);

            Vector2Int start = new Vector2Int(_rng.Next(gridSize.x), _rng.Next(gridSize.y));
            AddNode(start);

            // 네 방향 (위, 오른쪽, 아래, 왼쪽)
            Vector2Int[] four = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
            // 각 노드가 어떤 방향으로 확장됐는지 기록
            Dictionary<Vector2Int, Vector2Int> lastDirOf = new(); 

            while (_nodes.Count < targetRooms)
            {
                var baseCell = _nodes.Keys.ElementAt(_rng.Next(_nodes.Count));
                Vector2Int prevDir = Vector2Int.zero;
                if (lastDirOf.TryGetValue(baseCell, out var value))
                {
                    prevDir = value;
                }
                
                Vector2Int dir = WeightedDirection(four, prevDir);

                var next = baseCell + dir;
                if (!Inside(next)) continue;
                if (_nodes.ContainsKey(next)) continue;

                AddNode(next);
                lastDirOf[next] = dir; // 다음 노드도 이동 방향 기록
            }

            Vector2Int exit = start;
            float farthestDistance = -1f;
            foreach (Vector2Int cell in _nodes.Keys)
            {
                float distance = (cell - start).sqrMagnitude;
                if (distance > farthestDistance)
                {
                    farthestDistance = distance;
                    exit = cell;
                }
            }

            // 문 방향 세팅
            foreach (var n in _nodes.Values)
            {
                DoorMask m = DoorMask.None;
                if (_nodes.ContainsKey(n.GridPos + Vector2Int.up)) m |= DoorMask.N;
                if (_nodes.ContainsKey(n.GridPos + Vector2Int.right)) m |= DoorMask.E;
                if (_nodes.ContainsKey(n.GridPos + Vector2Int.down)) m |= DoorMask.S;
                if (_nodes.ContainsKey(n.GridPos + Vector2Int.left)) m |= DoorMask.W;
                n.Direction = m;
            }

            AssignTypes(start, exit);
            BuildWorld();
            Transform startRoom = _nodes[start].Room.transform;
            if (startScanner != null && !Player.Player.Instance.playerItem.HasItem(ItemId.Scanner))
            {
                Vector3 scannerPosition = startRoom.position + (Vector3)startScannerOffset;
                Instantiate(startScanner, scannerPosition, Quaternion.identity, startRoom);
            }

            SetMiniMap(start);

            _player.transform.position = new Vector3(
                (start.x - (gridSize.x - 1) / 2f) * roomStride.x,
                (start.y - (gridSize.y - 1) / 2f) * roomStride.y,
                0f);
            
            Debug.Log($"GridStage generated: seed {seed}, rooms {_nodes.Count}, start {start}, exit {exit}");
        }
        
        public Vector2Int WorldToGrid(Vector3 world) 
        {
            float gx = world.x / roomStride.x + (gridSize.x - 1) / 2f;
            float gy = world.y / roomStride.y + (gridSize.y - 1) / 2f;
            return new Vector2Int(Mathf.RoundToInt(gx), Mathf.RoundToInt(gy));
        }
        
        // 가중치 기반 방향 선택
        private Vector2Int WeightedDirection(Vector2Int[] dirs, Vector2Int prevDir)
        {
            float[] weights = { 1f, 1f, 1f, 1f };

            if (prevDir != Vector2Int.zero)
            {
                for (int i = 0; i < dirs.Length; i++)
                {
                    // 이전과 같은 방향 → 가중치 크게
                    if (dirs[i] == prevDir)
                        weights[i] = 3.5f;
                    // 반대 방향 → 가중치 작게
                    else if (dirs[i] == -prevDir)
                        weights[i] = 0.5f;
                }
            }

            // 가중치 랜덤 선택
            float total = weights.Sum();
            float rand = (float)_rng.NextDouble() * total;
            float cum = 0f;
            for (int i = 0; i < dirs.Length; i++)
            {
                cum += weights[i];
                if (rand <= cum)
                    return dirs[i];
            }
            return dirs[0];
        }


        private bool Inside(Vector2Int g) => (uint)g.x < (uint)gridSize.x && (uint)g.y < (uint)gridSize.y;

        private void AddNode(Vector2Int pos)
        {
            _nodes[pos] = new Node { GridPos = pos, Direction = DoorMask.None };
        }

        // 방 타입 설정
        private void AssignTypes(Vector2Int start, Vector2Int exit)
        {
            var all = roomDB.Rooms ?? new List<RoomInfo>();
            if (all.Count == 0)
            {
                Debug.LogError("RoomDatabase is empty"); 
                return;
            }

            var startCandidates = all.Where(r => r.roomType == RoomType.Start && r.stage == stage).ToList();
            var exitCandidates  = all.Where(r => r.roomType == RoomType.Exit && r.stage == stage).ToList();
            var normalCandidates = all.Where(r => r.roomType == RoomType.Normal && r.stage == stage).ToList();
            var specialCandidates = all.Where(r => r.roomType == RoomType.Special && r.stage == stage).ToList();
            var trapCandidates = all.Where(r => r.roomType == RoomType.Trap && r.stage == stage).ToList();

            // 특수방이 사용됐는지 체크
            var usedUniques = new HashSet<int>();

            _nodes[start].Type = WeightedPickWithDoors(startCandidates, _nodes[start].Direction, usedUniques);
            _nodes[exit].Type  = WeightedPickWithDoors(exitCandidates,  _nodes[exit].Direction,  usedUniques);

            var remainingKeys = _nodes.Keys
                .Where(k => k != start && k != exit)
                .ToList();
            
            int specialsToPlace = Min(specialCount, remainingKeys.Count);

            ShuffleInPlace(remainingKeys);
            
            for (int i = 0, placed = 0; i < remainingKeys.Count && placed < specialsToPlace; i++)
            {
                var key = remainingKeys[i];
                var dir = _nodes[key].Direction;

                var picked = WeightedPickWithDoors(specialCandidates, dir, usedUniques)
                             ?? WeightedPickRelaxed(specialCandidates, usedUniques);

                if (picked == null) continue;

                _nodes[key].Type = picked;
                Debug.Log(key);
                placed++;
            }
            
            // 나머지
            foreach (var kv in _nodes)
            {
                if (kv.Value.Type != null) continue;
                float prob = (float)_rng.NextDouble();
                
                var picked = (prob < normalBias ? 
                    WeightedPickWithDoors(normalCandidates, kv.Value.Direction, usedUniques) :
                    WeightedPickWithDoors(trapCandidates, kv.Value.Direction, usedUniques)) ?? 
                             (prob < normalBias ?
                    WeightedPickRelaxed(normalCandidates, usedUniques) :
                    WeightedPickRelaxed(trapCandidates, usedUniques));

                kv.Value.Type = picked;
            }
        }

        // 문 방향을 모두 만족하는 후보만
        private RoomInfo WeightedPickWithDoors(List<RoomInfo> candidates, DoorMask need, HashSet<int> usedUniques)
        {
            var pool = new List<RoomInfo>();
            foreach (var r in candidates)
            {
                if ((r.allowedDoors & need) != need)
                {
                    continue;
                }
                if (r.uniquePerStage && usedUniques.Contains(r.id))
                {
                    continue;
                }
                
                int w = Max(1, r.weight);
                for (int i = 0; i < w; i++)
                {
                    pool.Add(r);
                }
            }
            if (pool.Count == 0)
            {
                return null;
            }
            var chosen = pool[_rng.Next(pool.Count)];
            if (chosen.uniquePerStage)
            {
                usedUniques.Add(chosen.id);
            }
            return chosen;
        }

        // 문 방향이 안맞아도 사용
        private RoomInfo WeightedPickRelaxed(List<RoomInfo> candidates, HashSet<int> usedUniques)
        {
            var pool = new List<RoomInfo>();
            foreach (var r in candidates)
            {
                if (r.uniquePerStage && usedUniques.Contains(r.id))
                {
                    continue;
                }
                
                int w = Max(1, r.weight);
                for (int i = 0; i < w; i++)
                {
                    pool.Add(r);
                }
            }
            if (pool.Count == 0)
            {
                return null;
            }
            var chosen = pool[_rng.Next(pool.Count)];
            if (chosen.uniquePerStage)
            {
                usedUniques.Add(chosen.id);
            }
            return chosen;
        }
        
        private void ShuffleInPlace<T>(IList<T> list)
        {
            for (int i = 0; i < list.Count - 1; i++)
            {
                int j = _rng.Next(i, list.Count);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private void BuildWorld()
        {
            foreach (var n in _nodes.Values)
            {
                if (n.Type == null || n.Type.roomPrefab == null)
                {
                    Debug.LogError("Room type or prefab missing at " + n.GridPos);
                    continue;
                }

                Vector3 pos = new Vector3(
                    (n.GridPos.x - (gridSize.x - 1) / 2f) * roomStride.x,
                    (n.GridPos.y - (gridSize.y - 1) / 2f) * roomStride.y,
                    0f);

                n.Room = Instantiate(n.Type.roomPrefab, pos, Quaternion.identity, transform);

                // 문 활성화/비활성
                foreach (var door in n.Room.GetComponentsInChildren<DoorMarker>(true))
                {
                    bool on = (n.Direction & door.direction) != 0;
                    door.gameObject.SetActive(on);
                    door.wall.enabled = !on;
                }
            }
        }
        #endregion

        #region Minimap Settings
        public struct NodeSnapshot 
        {
            public Vector2Int gridPos;
            public DoorMask doors;
            public RoomType roomType; // Start/Normal/Special/Trap/Exit
        }

        private NodeSnapshot MakeSnapshot(Node n) => new NodeSnapshot 
        {
            gridPos = n.GridPos,
            doors = n.Direction,
            roomType = n.Type?.roomType ?? RoomType.Normal
        };
        
        private void SetMiniMap(Vector2Int start)
        {
            var list = _nodes.Values.Select(MakeSnapshot).ToList();
            _minimap.SetMiniMap(list, start, this);
        }
        #endregion
    }
}
