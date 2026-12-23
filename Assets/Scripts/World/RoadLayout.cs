using UnityEngine;
using IranHighway.Core;

namespace IranHighway.World
{
    /// <summary>Fixed dimensions of the highway. Every system reads lane data from here.</summary>
    public static class RoadLayout
    {
        public const int LaneCount = 4;
        public const float LaneWidth = 3.5f;
        public const float SegmentLength = 60f;
        public const float ShoulderWidth = 2.2f;
        public const float GuardRailOffset = 9.6f;
        public const float EdgeLineOffset = 6.9f;

        public static float RoadHalfWidth => LaneCount * LaneWidth * 0.5f;   // 7.0
        public static float RoadWidth => LaneCount * LaneWidth;              // 14.0

        /// <summary>World X of a lane centre. Lane 0 is the left lane when driving towards +Z.</summary>
        public static float LaneCenterX(int lane)
        {
            lane = Mathf.Clamp(lane, 0, LaneCount - 1);
            return (lane - (LaneCount - 1) * 0.5f) * LaneWidth;
        }

        public static int LaneFromX(float x)
        {
            float lane = x / LaneWidth + (LaneCount - 1) * 0.5f;
            return Mathf.Clamp(Mathf.RoundToInt(lane), 0, LaneCount - 1);
        }

        public static bool IsOnRoad(float x)
        {
            return Mathf.Abs(x) <= RoadHalfWidth + ShoulderWidth * 0.5f;
        }
    }

    public static class QualityProfile
    {
        public static int SegmentCount(QualityPreset q)
        {
            switch (q)
            {
                case QualityPreset.Low: return 8;
                case QualityPreset.Medium: return 10;
                default: return 13;
            }
        }

        public static float FogEnd(QualityPreset q)
        {
            switch (q)
            {
                case QualityPreset.Low: return 330f;
                case QualityPreset.Medium: return 480f;
                default: return 650f;
            }
        }

        public static float TreeDensity(QualityPreset q)
        {
            switch (q)
            {
                case QualityPreset.Low: return 0.25f;
                case QualityPreset.Medium: return 0.6f;
                default: return 1f;
            }
        }

        public static float ShadowDistance(QualityPreset q)
        {
            switch (q)
            {
                case QualityPreset.Low: return 45f;
                case QualityPreset.Medium: return 80f;
                default: return 130f;
            }
        }

        public static int AntiAliasing(QualityPreset q)
        {
            switch (q)
            {
                case QualityPreset.Low: return 0;
                case QualityPreset.Medium: return 2;
                default: return 4;
            }
        }

        public static bool RealTimeShadows(QualityPreset q) => q != QualityPreset.Low;
        public static bool CastTreeShadows(QualityPreset q) => q == QualityPreset.High;
    }
}
