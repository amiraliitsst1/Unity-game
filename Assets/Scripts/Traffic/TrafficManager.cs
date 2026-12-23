using System.Collections.Generic;
using UnityEngine;
using IranHighway.Core;
using IranHighway.Vehicle;
using IranHighway.World;

namespace IranHighway.Traffic
{
    /// <summary>
    /// Pools traffic vehicles, spawns them ahead of the player in free gaps, keeps them in their
    /// lanes and prevents them from driving through each other.
    /// </summary>
    public class TrafficManager : MonoBehaviour
    {
        public List<TrafficCar> Active { get; } = new List<TrafficCar>();
        public int PoolSize => _pool.Count + Active.Count;

        readonly Stack<TrafficCar> _pool = new Stack<TrafficCar>();
        readonly System.Random _rng = new System.Random(9127);
        Transform _holder;
        Transform _player;
        PlayerVehicle _car;
        GameSettings _settings;
        float _spawnCooldown;

        const float SpawnAheadMin = 150f;
        const float SpawnAheadMax = 340f;
        const float DespawnBehind = 80f;

        public void Initialize(Transform player, PlayerVehicle playerCar, GameSettings settings)
        {
            _player = player;
            _car = playerCar;
            _settings = settings;
            _holder = new GameObject("Traffic").transform;
            _holder.SetParent(transform, false);

            MaterialLibrary.Initialize();
            int count = Mathf.Clamp(settings.TrafficCount, 6, 30);
            for (int i = 0; i < count; i++)
            {
                var car = CreateCar(i);
                car.SetActive(false, _holder);
                _pool.Push(car);
            }

            // start with a full road
            for (int i = 0; i < count; i++) TrySpawnAhead(true);
        }

        TrafficCar CreateCar(int index)
        {
            int variant = _rng.Next(8);
            var go = new GameObject("TrafficCar");
            go.transform.SetParent(_holder, false);
            var model = TrafficModelBuilder.Build(go.transform, variant, MaterialLibrary.TrafficPaint(index + _rng.Next(7)));
            return new TrafficCar
            {
                Go = go,
                T = go.transform,
                Model = model,
                Variant = variant,
            };
        }

        /// <summary>Vehicles in oncoming lanes only when two way traffic is on.</summary>
        public bool IsLaneOncoming(int lane)
        {
            return _settings != null && _settings.TwoWayTraffic && lane < 2;
        }

        public bool LaneAllowed(int lane)
        {
            return lane >= 0 && lane < RoadLayout.LaneCount;
        }

        void Update()
        {
            if (_player == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            MoveTraffic(dt);
            Recycle();
            _spawnCooldown -= dt;
            if (_spawnCooldown <= 0f)
            {
                TrySpawnAhead(false);
                _spawnCooldown = 0.35f;
            }
        }

        void MoveTraffic(float dt)
        {
            for (int i = 0; i < Active.Count; i++)
            {
                var car = Active[i];
                if (!car.Active) continue;

                // keep a natural gap to the vehicle in front
                float target = car.DesiredSpeedMs;
                TrafficCar ahead = FindAhead(car);
                if (ahead != null)
                {
                    float gap = (ahead.Z - car.Z) * car.Direction - (ahead.Length + car.Length) * 0.5f;
                    if (gap < 6f)
                        target = Mathf.Min(target, Mathf.Max(0f, ahead.SpeedMs - 1.5f));
                    else if (gap < 18f)
                        target = Mathf.Min(target, ahead.SpeedMs);
                }

                // also slow down for the player when it is directly in front
                Vector3 p = _player.position;
                if (Mathf.Abs(p.x - car.X) < (car.Width + 1.8f) * 0.5f)
                {
                    float gapToPlayer = (p.z - car.Z) * car.Direction - (car.Length * 0.5f + 2.3f);
                    if (gapToPlayer > 0f && gapToPlayer < 14f && _car != null)
                        target = Mathf.Min(target, Mathf.Max(0f, _car.Velocity.magnitude * Vector3.Dot(_car.Velocity.normalized, new Vector3(0f, 0f, car.Direction)) - 1f));
                }

                car.SpeedMs = Mathf.MoveTowards(car.SpeedMs, target, (target > car.SpeedMs ? 2.2f : 7.5f) * dt);

                Vector3 pos = car.T.position;
                pos.z += car.SpeedMs * car.Direction * dt;
                pos.x = RoadLayout.LaneCenterX(car.Lane);
                car.T.position = pos;
            }

            // hard separation so traffic never overlaps during lane merges or slow downs
            for (int i = 0; i < Active.Count; i++)
            {
                var a = Active[i];
                if (!a.Active) continue;
                for (int j = i + 1; j < Active.Count; j++)
                {
                    var b = Active[j];
                    if (!b.Active || b.Direction != a.Direction) continue;
                    if (Mathf.Abs(a.X - b.X) > 0.5f) continue;
                    float dz = (b.Z - a.Z) * a.Direction;
                    float minGap = (a.Length + b.Length) * 0.5f + 1.5f;
                    if (Mathf.Abs(dz) < minGap)
                    {
                        var back = dz > 0f ? a : b;
                        var front = dz > 0f ? b : a;
                        Vector3 bp = back.T.position;
                        bp.z = front.T.position.z - back.Direction * minGap;
                        back.T.position = bp;
                        back.SpeedMs = Mathf.Min(back.SpeedMs, front.SpeedMs * 0.9f);
                    }
                }
            }
        }

        TrafficCar FindAhead(TrafficCar car)
        {
            TrafficCar best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < Active.Count; i++)
            {
                var other = Active[i];
                if (other == car || !other.Active) continue;
                if (Mathf.Abs(other.X - car.X) > 1.4f) continue;
                float dz = (other.Z - car.Z) * car.Direction;
                if (dz > 0.1f && dz < bestDist)
                {
                    bestDist = dz;
                    best = other;
                }
            }
            return best;
        }

        void Recycle()
        {
            float playerZ = _player.position.z;
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var car = Active[i];
                if (!car.Active) continue;
                float rel = (car.Z - playerZ) * car.Direction;
                bool tooFar = rel < -DespawnBehind;
                bool tooAhead = rel > SpawnAheadMax + 220f;
                if (tooFar || tooAhead)
                {
                    Active.RemoveAt(i);
                    car.SetActive(false, _holder);
                    _pool.Push(car);
                }
            }
        }

        void TrySpawnAhead(bool initial)
        {
            if (Active.Count >= (_settings != null ? _settings.TrafficCount : 18)) return;
            if (_pool.Count == 0) return;

            for (int attempt = 0; attempt < 8; attempt++)
            {
                int lane = _rng.Next(RoadLayout.LaneCount);
                if (!LaneAllowed(lane)) continue;
                int dir = IsLaneOncoming(lane) ? -1 : 1;

                float z = _player.position.z + (dir > 0
                    ? SpawnAheadMin + (float)_rng.NextDouble() * (SpawnAheadMax - SpawnAheadMin)
                    : SpawnAheadMin + (float)_rng.NextDouble() * (SpawnAheadMax - SpawnAheadMin));

                if (!HasRoom(lane, z, 34f)) continue;
                if (initial && z - _player.position.z < 60f) continue;

                var car = _pool.Pop();
                car.Lane = lane;
                car.Direction = dir;
                car.Passed = false;
                car.WasCounted = false;
                car.SpeedMs = RandomSpeed();
                car.DesiredSpeedMs = car.SpeedMs;
                car.TargetSpeedMs = car.SpeedMs;
                car.SpawnTime = Time.time;
                car.SetActive(true, _holder);
                car.T.position = new Vector3(RoadLayout.LaneCenterX(lane), 0f, z);
                car.T.rotation = Quaternion.Euler(0f, dir > 0 ? 0f : 180f, 0f);
                Active.Add(car);
                return;
            }
        }

        float RandomSpeed()
        {
            float scale = _settings != null ? _settings.TrafficSpeedScale : 1f;
            float kmh = 62f + (float)_rng.NextDouble() * 52f;
            return kmh * scale / 3.6f;
        }

        bool HasRoom(int lane, float z, float minGap)
        {
            for (int i = 0; i < Active.Count; i++)
            {
                var c = Active[i];
                if (!c.Active) continue;
                if (c.Lane != lane) continue;
                if (Mathf.Abs(c.Z - z) < minGap) return false;
            }
            // keep the spawn away from the player as well
            if (Mathf.Abs(_player.position.z - z) < 45f && Mathf.Abs(_player.position.x - RoadLayout.LaneCenterX(lane)) < 2.5f)
                return false;
            return true;
        }

        /// <summary>Finds a traffic car that overlaps the player's box.</summary>
        public TrafficCar FindCollision(Vector3 playerPos, Vector3 halfExtents)
        {
            for (int i = 0; i < Active.Count; i++)
            {
                var c = Active[i];
                if (!c.Active) continue;
                float dx = Mathf.Abs(c.X - playerPos.x);
                float dz = Mathf.Abs(c.Z - playerPos.z);
                if (dx < halfExtents.x + c.Width * 0.5f - 0.12f && dz < halfExtents.z + c.Length * 0.5f - 0.25f)
                    return c;
            }
            return null;
        }

        /// <summary>Clears all traffic, used when a new run starts.</summary>
        public void ClearTraffic()
        {
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var car = Active[i];
                car.SetActive(false, _holder);
                _pool.Push(car);
            }
            Active.Clear();
        }

        /// <summary>Rebuilds the pool when the player changes the traffic settings in the menu.</summary>
        public void Rebuild(GameSettings settings)
        {
            _settings = settings;
            for (int i = 0; i < Active.Count; i++)
                if (Active[i].Go != null) Destroy(Active[i].Go);
            Active.Clear();
            while (_pool.Count > 0)
            {
                var c = _pool.Pop();
                if (c.Go != null) Destroy(c.Go);
            }

            int count = Mathf.Clamp(settings.TrafficCount, 6, 30);
            for (int i = 0; i < count; i++)
            {
                var car = CreateCar(i);
                car.SetActive(false, _holder);
                _pool.Push(car);
            }
            for (int i = 0; i < count; i++) TrySpawnAhead(true);
        }
    }
}
