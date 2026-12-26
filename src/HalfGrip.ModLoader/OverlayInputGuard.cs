using System.Collections.Generic;
using UnityEngine;

namespace HalfGrip.ModLoader
{
    /// <summary>
    /// Ref-counted cursor and GameInput mute guard shared across ModLoader and mods
    /// so closing one overlay while another is open never re-locks the cursor or unmutes input.
    /// </summary>
    public static class OverlayInputGuard
    {
        private static readonly HashSet<string> ActiveOwners = new HashSet<string>();
        private static bool _savedCursorValid;
        private static CursorLockMode _savedLockMode;
        private static bool _savedCursorVisible;
        private static UnityEngine.Object _muteToken;

        public static bool AnyOpen => ActiveOwners.Count > 0;

        public static void SetOpen(string ownerId, bool open, UnityEngine.Object hostToken)
        {
            if (string.IsNullOrEmpty(ownerId))
            {
                return;
            }

            bool wasAny = ActiveOwners.Count > 0;
            if (open)
            {
                ActiveOwners.Add(ownerId);
            }
            else
            {
                ActiveOwners.Remove(ownerId);
            }

            bool isAny = ActiveOwners.Count > 0;
            if (!wasAny && isAny)
            {
                _savedLockMode = Cursor.lockState;
                _savedCursorVisible = Cursor.visible;
                _savedCursorValid = true;
                _muteToken = hostToken;
            }

            if (isAny)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (_muteToken != null)
                {
                    GameInput.Mute(_muteToken, true);
                }
            }
            else if (wasAny)
            {
                if (_muteToken != null)
                {
                    GameInput.Mute(_muteToken, false);
                    _muteToken = null;
                }
                if (_savedCursorValid)
                {
                    Cursor.lockState = _savedLockMode;
                    Cursor.visible = _savedCursorVisible;
                    _savedCursorValid = false;
                }
            }
        }

        public static void Maintain()
        {
            if (ActiveOwners.Count > 0)
            {
                if (Cursor.lockState != CursorLockMode.None)
                {
                    Cursor.lockState = CursorLockMode.None;
                }
                if (!Cursor.visible)
                {
                    Cursor.visible = true;
                }
                if (_muteToken != null)
                {
                    GameInput.Mute(_muteToken, true);
                }
            }
        }

        public static void ReleaseAll()
        {
            if (_muteToken != null)
            {
                GameInput.Mute(_muteToken, false);
                _muteToken = null;
            }
            ActiveOwners.Clear();
            if (_savedCursorValid)
            {
                Cursor.lockState = _savedLockMode;
                Cursor.visible = _savedCursorVisible;
                _savedCursorValid = false;
            }
        }
    }
}
