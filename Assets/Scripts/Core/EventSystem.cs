using UnityEngine;
using System.Collections.Generic;

namespace TunnelInspection
{
    public class EventSystem : MonoBehaviour
    {
        public static EventSystem Instance { get; private set; }

        private Dictionary<string, List<Delegate>> eventHandlers = new Dictionary<string, List<Delegate>>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void Subscribe<T>(string eventName, Action<T> handler)
        {
            if (!eventHandlers.ContainsKey(eventName))
                eventHandlers[eventName] = new List<Delegate>();
            eventHandlers[eventName].Add(handler);
        }

        public void Subscribe(string eventName, Action handler)
        {
            if (!eventHandlers.ContainsKey(eventName))
                eventHandlers[eventName] = new List<Delegate>();
            eventHandlers[eventName].Add(handler);
        }

        public void Unsubscribe<T>(string eventName, Action<T> handler)
        {
            if (eventHandlers.ContainsKey(eventName))
                eventHandlers[eventName].Remove(handler);
        }

        public void Unsubscribe(string eventName, Action handler)
        {
            if (eventHandlers.ContainsKey(eventName))
                eventHandlers[eventName].Remove(handler);
        }

        public void Publish<T>(string eventName, T data)
        {
            if (!eventHandlers.ContainsKey(eventName)) return;
            foreach (var del in eventHandlers[eventName].ToArray())
            {
                if (del is Action<T> action)
                    action.Invoke(data);
            }
        }

        public void Publish(string eventName)
        {
            if (!eventHandlers.ContainsKey(eventName)) return;
            foreach (var del in eventHandlers[eventName].ToArray())
            {
                if (del is Action action)
                    action.Invoke();
            }
        }

        public static class Events
        {
            public const string INSPECTION_STARTED = "InspectionStarted";
            public const string INSPECTION_COMPLETED = "InspectionCompleted";
            public const string DEFECT_MARKED = "DefectMarked";
            public const string DEFECT_MISSED = "DefectMissed";
            public const string VEHICLE_STOPPED = "VehicleStopped";
            public const string VEHICLE_MOVING = "VehicleMoving";
            public const string SEGMENT_ENTERED = "SegmentEntered";
            public const string SEGMENT_INSPECTED = "SegmentInspected";
            public const string MARKING_MODE_ENTERED = "MarkingModeEntered";
            public const string MARKING_MODE_EXITED = "MarkingModeExited";
            public const string SCORE_UPDATED = "ScoreUpdated";
            public const string TIME_WARNING = "TimeWarning";
            public const string TRAINING_COMPLETE = "TrainingComplete";
        }
    }
}
