using System;
using CountingStar.Save;
using UnityEngine;

namespace CountingStar.Sky
{
    /// <summary>
    /// The game's date and time. Runs at <see cref="NormalRate"/> (one day per 20 real minutes) from the
    /// real moment the player first entered the game, or follows the real clock while
    /// <see cref="SyncWithReality"/> is on. Stored in the save file.
    /// Keeps the real year internally; player-facing UI must show month and day only.
    /// </summary>
    [DefaultExecutionOrder(-200)] // before SkyDriver and everything that reads the sky
    public class GameClock : MonoBehaviour
    {
        /// <summary>The village keeps UTC+8, which suits its longitude (about 121° E).</summary>
        static readonly TimeSpan VillageOffset = TimeSpan.FromHours(8);

        // The sky is only meant to be right for modern dates.
        static readonly DateTime MinUtc = new(1900, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        static readonly DateTime MaxUtc = new(2100, 12, 31, 0, 0, 0, DateTimeKind.Utc);

        [Tooltip("Real minutes per game day.")]
        [SerializeField, Min(0.1f)] float realMinutesPerDay = 20f;

        bool syncWithReality;

        public DateTime Utc { get; private set; }
        public DateTime VillageTime => Utc + VillageOffset;

        /// <summary>Game seconds per real second at normal speed.</summary>
        public double NormalRate => 1440.0 / realMinutesPerDay;
        /// <summary>Current game seconds per real second. Ignored while synced with reality.</summary>
        public double Rate { get; set; }

        /// <summary>On: jump to the real current time and follow it. Off: carry on from there at <see cref="Rate"/>.</summary>
        public bool SyncWithReality
        {
            get => syncWithReality;
            set
            {
                syncWithReality = value;
                if (value) SetUtc(DateTime.UtcNow);
            }
        }

        void Awake()
        {
            Rate = NormalRate;
            SaveData save = SaveSystem.Current;
            syncWithReality = save.syncWithReality;
            if (save.gameUtcTicks == 0)
            {
                SetUtc(DateTime.UtcNow);
                StoreInSave();
                SaveSystem.Save();
            }
            else
            {
                SetUtc(new DateTime(Math.Clamp(save.gameUtcTicks, MinUtc.Ticks, MaxUtc.Ticks), DateTimeKind.Utc));
            }
        }

        void Update()
        {
            double gameSeconds = Time.deltaTime * Rate;
            SetUtc(syncWithReality ? DateTime.UtcNow : Utc.AddTicks((long)(gameSeconds * TimeSpan.TicksPerSecond)));
            StoreInSave(); // so any save made this frame carries the current time
        }

        void OnApplicationQuit() => SaveSystem.Save();

        /// <summary>Jumps to a village time. Turns syncing off.</summary>
        public void SetVillageTime(DateTime time)
        {
            syncWithReality = false;
            SetUtc(DateTime.SpecifyKind(time - VillageOffset, DateTimeKind.Utc));
            StoreInSave();
        }

        /// <summary>Jumps to the real current time, then runs at normal speed, as on first entering the game.</summary>
        public void ResetToNow()
        {
            syncWithReality = false;
            Rate = NormalRate;
            SetUtc(DateTime.UtcNow);
            StoreInSave();
        }

        void SetUtc(DateTime utc) => Utc = utc < MinUtc ? MinUtc : utc > MaxUtc ? MaxUtc : utc;

        void StoreInSave()
        {
            SaveSystem.Current.gameUtcTicks = Utc.Ticks;
            SaveSystem.Current.syncWithReality = syncWithReality;
        }
    }
}
