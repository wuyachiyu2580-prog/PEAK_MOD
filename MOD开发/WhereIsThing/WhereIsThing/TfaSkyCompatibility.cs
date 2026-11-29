using System;
using System.Reflection;
using UnityEngine;

namespace WhereIsThing
{
    internal static class TfaSkyCompatibility
    {
        private const string GalaxyNightTypeName = "TrueFinalAscent.FinalAscentShockFrostGalaxyNight";
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        private static FieldInfo _earthField;
        private static FieldInfo _nightTurnField;
        private static FieldInfo _armedFrameField;
        private static FieldInfo _swappedField;
        private static bool _typeResolved;
        private static float _nextLookupAt;
        private static int _preparedFrame = -1;
        private static Transform _preparedEarth;
        private static bool _rotationOverrideActive;
        private static Quaternion _rotationDelta = Quaternion.identity;

        internal static bool IsAvailable => _earthField != null && _nightTurnField != null &&
            _armedFrameField != null && _swappedField != null;

        internal static void Refresh(DayNightManager manager)
        {
            _preparedFrame = Time.frameCount;
            _preparedEarth = manager == null ? null : manager.earth;
            _rotationOverrideActive = false;
            _rotationDelta = Quaternion.identity;
            if (_preparedEarth == null) return;

            ResolveTfaFields();
            if (_earthField == null || _nightTurnField == null || _armedFrameField == null || _swappedField == null) return;
            try
            {
                Transform tfaEarth = _earthField.GetValue(null) as Transform;
                if (tfaEarth == null || tfaEarth != manager.earth ||
                    (int)_armedFrameField.GetValue(null) != Time.frameCount || (bool)_swappedField.GetValue(null))
                {
                    return;
                }

                Quaternion renderRotation = (Quaternion)_nightTurnField.GetValue(null);
                _rotationDelta = renderRotation * Quaternion.Inverse(manager.earth.rotation);
                _rotationOverrideActive = true;
            }
            catch
            {
                _earthField = null;
                _nightTurnField = null;
                _armedFrameField = null;
                _swappedField = null;
            }
        }

        internal static Vector3 AdjustDirection(DayNightManager manager, Transform celestialTransform, Vector3 worldDirection)
        {
            if (manager == null || manager.earth == null || celestialTransform == null ||
                !celestialTransform.IsChildOf(manager.earth))
            {
                return worldDirection;
            }

            if (_preparedFrame != Time.frameCount || _preparedEarth != manager.earth)
            {
                Refresh(manager);
            }

            return _rotationOverrideActive ? _rotationDelta * worldDirection : worldDirection;
        }

        private static void ResolveTfaFields()
        {
            if (_typeResolved || Time.unscaledTime < _nextLookupAt)
            {
                return;
            }

            _nextLookupAt = Time.unscaledTime + 5f;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(GalaxyNightTypeName, false);
                if (type == null)
                {
                    continue;
                }

                _typeResolved = true;
                _earthField = type.GetField("_earth", PrivateStatic);
                _nightTurnField = type.GetField("_nightTurn", PrivateStatic);
                _armedFrameField = type.GetField("_armed", PrivateStatic);
                _swappedField = type.GetField("_swapped", PrivateStatic);
                return;
            }
        }
    }
}
