using System;
using System.Text;
using CountingStar.Planet;
using CountingStar.Player;
using CountingStar.Sky;
using CountingStar.Sky.SolarSystem;
using CountingStar.Sky.Stars;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CountingStar.DevTools
{
    /// <summary>
    /// Developer overlay (Editor and development builds only). Top left, always on: where the player is
    /// and which way they look. F1: time panel to set the date and speed, plus a table of the planets.
    /// </summary>
    public class DevOverlay : MonoBehaviour
    {
        static readonly string[] CompassNames = { "北", "東北", "東", "東南", "南", "西南", "西", "西北" };

        [SerializeField] InputActionAsset actions;
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Camera viewCamera;
        [SerializeField] GameClock clock;
        [SerializeField] CelestialBody sun;
        [SerializeField] DayNightCycle dayNight;
        [SerializeField] StarField starField;
        [SerializeField] PlanetField planetField;

        InputAction toggle;
        TMP_Text location, speed, limit, planets;
        GameObject timePanel;
        (TMP_InputField field, Func<DateTime, int> get)[] dateParts;
        readonly StringBuilder builder = new();

        void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                gameObject.SetActive(false);
                return;
            }
            toggle = actions.FindActionMap("Player", true).FindAction("ToggleTimePanel", true);

            var ui = new DevUi(transform, font);
            RectTransform box = ui.Panel("Location", new Vector2(0f, 1f), new Vector2(16f, -16f), 400f, blocksClicks: false);
            location = ui.Text(box, "");
            BuildTimePanel(ui);
        }

        void BuildTimePanel(DevUi ui)
        {
            RectTransform panel = ui.Panel("Time Panel", new Vector2(1f, 1f), new Vector2(-16f, -16f), 740f, blocksClicks: true);
            timePanel = panel.gameObject;

            ui.Text(panel, "村莊時間（UTC+8）");
            Transform date = ui.Row(panel);
            Transform time = ui.Row(panel);
            dateParts = new[]
            {
                AddDatePart(ui, date, "年", 80f, t => t.Year, (t, v) => WithDate(t, v, t.Month, t.Day), (t, n) => t.AddYears(n)),
                AddDatePart(ui, date, "月", 56f, t => t.Month, (t, v) => WithDate(t, t.Year, v, t.Day), (t, n) => t.AddMonths(n)),
                AddDatePart(ui, date, "日", 56f, t => t.Day, (t, v) => WithDate(t, t.Year, t.Month, v), (t, n) => t.AddDays(n)),
                AddDatePart(ui, time, "時", 56f, t => t.Hour, (t, v) => t.AddHours(Mathf.Clamp(v, 0, 23) - t.Hour), (t, n) => t.AddHours(n)),
                AddDatePart(ui, time, "分", 56f, t => t.Minute, (t, v) => t.AddMinutes(Mathf.Clamp(v, 0, 59) - t.Minute), (t, n) => t.AddMinutes(n)),
            };
            ui.Button(time, "設為現在", () => clock.ResetToNow());
            ui.Button(time, "同步現實", () => clock.SyncWithReality = !clock.SyncWithReality);

            speed = ui.Text(panel, "");
            Transform speeds = ui.Row(panel);
            ui.Button(speeds, "暫停", () => SetRate(0));
            ui.Button(speeds, "20 分／天", () => SetRate(clock.NormalRate));
            ui.Button(speeds, "2 分／天", () => SetRate(720));
            ui.Button(speeds, "10 秒／天", () => SetRate(8640));
            ui.Button(speeds, "1 秒／天", () => SetRate(86400));

            Transform limits = ui.Row(panel);
            limit = ui.Text(limits, "", 260f);
            foreach (float magnitude in new[] { 2.5f, 4f, 6f, 8f })
            {
                ui.Button(limits, magnitude.ToString("0.0"), () => starField.LimitingMagnitude = magnitude);
            }

            planets = ui.Text(panel, "");
            timePanel.SetActive(false);
        }

        (TMP_InputField, Func<DateTime, int>) AddDatePart(DevUi ui, Transform row, string unit, float width,
            Func<DateTime, int> get, Func<DateTime, int, DateTime> set, Func<DateTime, int, DateTime> step)
        {
            ui.Button(row, "-", () => clock.SetVillageTime(step(clock.VillageTime, -1)), 34f);
            TMP_InputField field = ui.NumberField(row, width, v =>
            {
                // Losing focus without a change must not touch the clock (it would switch syncing off).
                if (v != get(clock.VillageTime)) clock.SetVillageTime(set(clock.VillageTime, v));
            });
            ui.Button(row, "+", () => clock.SetVillageTime(step(clock.VillageTime, 1)), 34f);
            ui.Text(row, unit, 30f);
            return (field, get);
        }

        static DateTime WithDate(DateTime t, int year, int month, int day)
        {
            year = Mathf.Clamp(year, 1900, 2100);
            month = Mathf.Clamp(month, 1, 12);
            day = Mathf.Clamp(day, 1, DateTime.DaysInMonth(year, month));
            return new DateTime(year, month, day) + t.TimeOfDay;
        }

        void SetRate(double rate)
        {
            clock.SyncWithReality = false;
            clock.Rate = rate;
        }

        void Update()
        {
            if (!toggle.WasPressedThisFrame()) return;
            bool open = !timePanel.activeSelf;
            timePanel.SetActive(open);
            PlayerInputHandler.LockCursor(!open);
        }

        // LateUpdate: after the sky and the player's view have moved.
        void LateUpdate()
        {
            RefreshLocation();
            if (timePanel.activeSelf) RefreshTimePanel();
        }

        void RefreshLocation()
        {
            Vector3 position = viewCamera.transform.position;
            Vector3 forward = viewCamera.transform.forward;
            Vector2 latLon = PlanetGravity.LatLonAt(position);
            float azimuth = LocalFrame.AzimuthOf(forward, position);

            // Solar time: 12h when the Sun crosses the player's meridian.
            Vector3 sunDir = sun.Direction;
            float hourAngle = latLon.y - Mathf.Atan2(sunDir.z, sunDir.x) * Mathf.Rad2Deg;
            TimeSpan solar = TimeSpan.FromHours(Mathf.Repeat(12f + hourAngle / 15f, 24f));

            builder.Clear();
            builder.Append(latLon.x >= 0f ? "北緯 " : "南緯 ").Append(Mathf.Abs(latLon.x).ToString("0.0")).Append("°　")
                .Append(latLon.y >= 0f ? "東經 " : "西經 ").Append(Mathf.Abs(latLon.y).ToString("0.0")).Append("°\n");
            builder.Append("面向 ").Append(CompassOf(azimuth)).Append("（").Append(azimuth.ToString("0"))
                .Append("°）　仰角 ").Append(LocalFrame.AltitudeOf(forward, position).ToString("0")).Append("°\n");
            builder.Append("村莊時間 ").Append(clock.VillageTime.ToString("yyyy'年'M'月'd'日' HH':'mm")).Append('\n');
            builder.Append("當地太陽時 ").Append(solar.ToString(@"hh\:mm")).Append("　F1 時間面板");
            location.SetText(builder);
        }

        static string CompassOf(float azimuth) => CompassNames[Mathf.RoundToInt(azimuth / 45f) % 8];

        void RefreshTimePanel()
        {
            foreach ((TMP_InputField field, Func<DateTime, int> get) in dateParts)
            {
                if (!field.isFocused) field.SetTextWithoutNotify(get(clock.VillageTime).ToString());
            }
            speed.text = clock.SyncWithReality ? "速度：與現實同步"
                : clock.Rate == 0 ? "速度：暫停"
                : $"速度：1 天 = {1440 / clock.Rate:0.##} 分鐘";
            limit.text = $"器材極限星等：{starField.LimitingMagnitude:0.0}";

            Vector3 position = viewCamera.transform.position;
            builder.Clear();
            builder.Append("行星<pos=13%>星等<pos=23%>離太陽<pos=36%>方位<pos=52%>仰角<pos=63%>狀態");
            for (int i = 0; i < PlanetNames.Count; i++)
            {
                var id = (PlanetId)i;
                Vector3 dir = planetField.WorldDirection(id);
                float azimuth = LocalFrame.AzimuthOf(dir, position);
                float altitude = LocalFrame.AltitudeOf(dir, position);
                string status = altitude < -dayNight.HorizonDip ? "地平線下"
                    : planetField.MagnitudeOf(id) > starField.LimitingMagnitude ? "太暗，需更好器材"
                    : planetField.MagnitudeOf(id) >= starField.EffectiveLimit ? "天空太亮"
                    : !planetField.IsVisible(id) ? "太低，被大氣遮暗"
                    : "<color=#99FF99>看得見</color>";
                builder.Append('\n').Append(PlanetNames.ChineseOf(id))
                    .Append("<pos=13%>").Append(planetField.MagnitudeOf(id).ToString("0.0"))
                    .Append("<pos=23%>").Append(Vector3.Angle(dir, sun.Direction).ToString("0")).Append('°')
                    .Append("<pos=36%>").Append(CompassOf(azimuth)).Append(' ').Append(azimuth.ToString("0")).Append('°')
                    .Append("<pos=52%>").Append(altitude.ToString("0")).Append('°')
                    .Append("<pos=63%>").Append(status).Append(planetField.IsLit(id) ? "（已發現）" : "");
            }
            planets.SetText(builder);
        }
    }
}
