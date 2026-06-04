using UnityEngine;

namespace TunnelInspection
{
    public enum DefectType
    {
        Crack,
        WaterLeakage,
        Spalling,
        Corrosion,
        Deformation,
        JointDamage
    }

    public enum DefectSeverity
    {
        None = 0,
        Minor = 1,
        Moderate = 2,
        Severe = 3,
        Critical = 4
    }

    public enum InspectionState
    {
        MainMenu,
        Briefing,
        Inspecting,
        Marking,
        Report,
        Complete
    }

    public enum VehicleState
    {
        Stopped,
        Moving,
        Decelerating,
        Accelerating
    }

    public enum TunnelSegmentType
    {
        Straight,
        Curve,
        Junction,
        Station
    }

    public static class GameConstants
    {
        public const float TUNNEL_RADIUS = 3.0f;
        public const float TUNNEL_SEGMENT_LENGTH = 2.0f;
        public const float TRACK_WIDTH = 1.435f;
        public const float VEHICLE_MAX_SPEED = 5.0f;
        public const float VEHICLE_ACCELERATION = 2.0f;
        public const float VEHICLE_DECELERATION = 3.0f;
        public const float MARKING_RANGE = 8.0f;
        public const float CAMERA_ROTATION_SPEED = 60f;
        public const int MAX_DEFECTS_PER_SEGMENT = 3;
        public const float INSPECTION_TIME_LIMIT = 600f;
    }
}
