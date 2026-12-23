using UnityEngine;

namespace IranHighway.Core
{
    public enum QualityPreset { Low = 0, Medium = 1, High = 2 }

    /// <summary>
    /// Player choices from the start menu. Saved with PlayerPrefs and applied to the world at
    /// start, so the traffic and quality can be tuned before driving.
    /// </summary>
    [System.Serializable]
    public class GameSettings
    {
        public int TrafficCount = 18;          // 6 .. 30
        public float TrafficSpeedScale = 1f;   // 0.6 .. 1.6 of the usual highway speed
        public bool TwoWayTraffic = false;
        public QualityPreset Quality = QualityPreset.High;
        public bool CameraShake = true;

        const string KeyTrafficCount = "ih.trafficCount";
        const string KeyTrafficSpeed = "ih.trafficSpeed";
        const string KeyTwoWay = "ih.twoWay";
        const string KeyQuality = "ih.quality";
        const string KeyShake = "ih.cameraShake";

        public static GameSettings CreateDefault()
        {
            var s = new GameSettings();
            s.TrafficCount = PlayerPrefs.GetInt(KeyTrafficCount, s.TrafficCount);
            s.TrafficSpeedScale = PlayerPrefs.GetFloat(KeyTrafficSpeed, s.TrafficSpeedScale);
            s.TwoWayTraffic = PlayerPrefs.GetInt(KeyTwoWay, 0) == 1;
            s.Quality = (QualityPreset)PlayerPrefs.GetInt(KeyQuality, (int)QualityPreset.High);
            s.CameraShake = PlayerPrefs.GetInt(KeyShake, 1) == 1;
            s.Clamp();
            return s;
        }

        public void Clamp()
        {
            TrafficCount = Mathf.Clamp(TrafficCount, 6, 30);
            TrafficSpeedScale = Mathf.Clamp(TrafficSpeedScale, 0.6f, 1.6f);
        }

        public void Save()
        {
            PlayerPrefs.SetInt(KeyTrafficCount, TrafficCount);
            PlayerPrefs.SetFloat(KeyTrafficSpeed, TrafficSpeedScale);
            PlayerPrefs.SetInt(KeyTwoWay, TwoWayTraffic ? 1 : 0);
            PlayerPrefs.SetInt(KeyQuality, (int)Quality);
            PlayerPrefs.SetInt(KeyShake, CameraShake ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Local records. Only local PlayerPrefs data is stored in phase one.</summary>
    public static class SaveData
    {
        const string KeyBestScore = "ih.bestScore";
        const string KeyBestChain = "ih.bestChain";
        const string KeyBestSpeed = "ih.bestSpeed";
        const string KeyTotalNearMiss = "ih.totalNearMiss";
        const string KeyTotalDistance = "ih.totalDistance";

        public static int BestScore => PlayerPrefs.GetInt(KeyBestScore, 0);
        public static int BestChain => PlayerPrefs.GetInt(KeyBestChain, 0);
        public static float BestSpeedKmh => PlayerPrefs.GetFloat(KeyBestSpeed, 0f);
        public static int TotalNearMiss => PlayerPrefs.GetInt(KeyTotalNearMiss, 0);
        public static float TotalDistanceKm => PlayerPrefs.GetFloat(KeyTotalDistance, 0f);

        public static bool SubmitScore(int score, int chain, float topSpeedKmh)
        {
            bool record = false;
            if (score > BestScore)
            {
                PlayerPrefs.SetInt(KeyBestScore, score);
                record = true;
            }
            if (chain > BestChain) PlayerPrefs.SetInt(KeyBestChain, chain);
            if (topSpeedKmh > BestSpeedKmh) PlayerPrefs.SetFloat(KeyBestSpeed, topSpeedKmh);
            PlayerPrefs.Save();
            return record;
        }

        public static void AddProgress(int nearMisses, float distanceKm)
        {
            PlayerPrefs.SetInt(KeyTotalNearMiss, TotalNearMiss + Mathf.Max(0, nearMisses));
            PlayerPrefs.SetFloat(KeyTotalDistance, TotalDistanceKm + Mathf.Max(0f, distanceKm));
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(KeyBestScore);
            PlayerPrefs.DeleteKey(KeyBestChain);
            PlayerPrefs.DeleteKey(KeyBestSpeed);
            PlayerPrefs.DeleteKey(KeyTotalNearMiss);
            PlayerPrefs.DeleteKey(KeyTotalDistance);
            PlayerPrefs.Save();
        }
    }
}
