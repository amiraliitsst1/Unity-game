using UnityEngine;

namespace IranHighway.Vehicle
{
    /// <summary>Real-world figures for a Dena Plus sedan, using Unity metres.</summary>
    public static class CarSpec
    {
        public const float Length = 4.56f;
        public const float Width = 1.82f;
        public const float Height = 1.49f;
        public const float Wheelbase = 2.67f;
        public const float TrackWidth = 1.55f;
        public const float WheelRadius = 0.325f;
        public const float WheelWidth = 0.24f;
        public const float RideHeight = 0.28f;

        public const float FrontAxleZ = 1.335f;
        public const float RearAxleZ = -1.335f;
        public const float AxleX = 0.81f;

        // Engine and drivetrain (EF7 1.7 with automatic gearbox feel).
        public const float MaxSpeedKmh = 195f;
        public const float MaxEngineRpm = 6500f;
        public const float IdleRpm = 850f;
        public const float MaxDriveForce = 9.6f;        // m/s^2 at low speed
        public static float MaxSpeedMs => MaxSpeedKmh / 3.6f;

        /// <summary>Six speed gear ratios plus final drive, used by the gearbox model.</summary>
        public static readonly float[] GearRatios = { 3.62f, 2.15f, 1.48f, 1.12f, 0.90f, 0.74f };
        public const float FinalDrive = 4.05f;
    }
}
