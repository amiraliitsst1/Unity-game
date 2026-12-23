using System;
using System.Collections.Generic;
using UnityEngine;
using IranHighway.Core;
using IranHighway.Traffic;
using IranHighway.Vehicle;

namespace IranHighway.Gameplay
{
    /// <summary>
    /// Scores high speed passing (Persian "laei"). A pass counts when the player clears a traffic
    /// car with a small lateral gap. Bigger speed and smaller gap give more points. Every pass
    /// raises the chain multiplier, and a crash drops the chain back to one.
    /// </summary>
    public class NearMissSystem : MonoBehaviour
    {
        public event Action<int, int, float> OnNearMiss;   // points, chain, quality 0..1
        public event Action<int> OnChainBroken;            // chain that was lost
        public event Action<int> OnNewBest;                // best score

        public int Score { get; private set; }
        public int Chain { get; private set; }
        public int NearMissCount { get; private set; }
        public int BestScore { get; private set; }
        public int BestChain { get; private set; }
        public float LastGain { get; private set; }
        public float LastGainTime { get; private set; } = -10f;

        public float ComboMultiplier => Mathf.Clamp(1f + Chain * 0.18f, 1f, 5f);

        const float MinSpeedMs = 12f;          // about 43 km/h
        const float MaxClearance = 1.75f;      // metres of free space for a near miss
        const float PlayerHalfWidth = 0.92f;

        TrafficManager _traffic;
        PlayerVehicle _car;
        float _bestSaveTimer;
        readonly List<TrafficCar> _evaluated = new List<TrafficCar>();

        public void Initialize(TrafficManager traffic, PlayerVehicle car)
        {
            _traffic = traffic;
            _car = car;
            BestScore = SaveData.BestScore;
            BestChain = SaveData.BestChain;
        }

        public void ResetRun()
        {
            CommitBest();
            Score = 0;
            Chain = 0;
            NearMissCount = 0;
            LastGain = 0f;
            LastGainTime = -10f;
        }

        void Update()
        {
            if (_traffic == null || _car == null) return;

            _bestSaveTimer += Time.deltaTime;
            if (_bestSaveTimer > 2f)
            {
                _bestSaveTimer = 0f;
                if (Score > BestScore) CommitBest();
            }

            if (Score > BestScore)
            {
                BestScore = Score;
                OnNewBest?.Invoke(BestScore);
            }

            float speedMs = _car.Velocity.magnitude;
            float playerZ = _car.transform.position.z;
            float playerX = _car.transform.position.x;

            for (int i = 0; i < _traffic.Active.Count; i++)
            {
                var car = _traffic.Active[i];
                if (!car.Active || car.WasCounted) continue;

                float relZ = car.Z - playerZ;
                float relX = car.X - playerX;

                // mark cars that have been safely or unsafely left behind
                if (relZ < -3f && Mathf.Abs(car.Direction) > 0)
                {
                    car.WasCounted = true;
                    if (speedMs < MinSpeedMs) continue;

                    float clearance = Mathf.Abs(relX) - (car.Width * 0.5f + PlayerHalfWidth);
                    if (clearance < MaxClearance && clearance > -0.6f)
                        RegisterNearMiss(car, clearance, speedMs);
                }
            }

            for (int i = _evaluated.Count - 1; i >= 0; i--)
                if (!_evaluated[i].Active) _evaluated.RemoveAt(i);
        }

        void RegisterNearMiss(TrafficCar car, float clearance, float speedMs)
        {
            float quality = Mathf.Clamp01(1f - Mathf.Max(0f, clearance) / MaxClearance);
            float speedKmh = speedMs * 3.6f;

            // points: speed matters most, closeness doubles the reward
            int points = Mathf.RoundToInt((speedKmh * 0.55f) * (0.55f + quality) * ComboMultiplier);
            points = Mathf.Max(5, points);

            Score += points;
            Chain++;
            NearMissCount++;
            LastGain = points;
            LastGainTime = Time.time;
            _evaluated.Add(car);

            OnNearMiss?.Invoke(points, Chain, quality);
        }

        public void BreakChain()
        {
            int lost = Chain;
            Chain = 0;
            CommitBest();
            OnChainBroken?.Invoke(lost);
        }

        public void CommitBest()
        {
            SaveData.SubmitScore(Score, Chain, _car != null ? _car.TopSpeedKmh : 0f);
            BestScore = Mathf.Max(BestScore, SaveData.BestScore);
            BestChain = Mathf.Max(BestChain, SaveData.BestChain);
        }
    }
}
