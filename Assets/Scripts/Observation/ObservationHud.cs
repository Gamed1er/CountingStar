using CountingStar.Sky.SolarSystem;
using CountingStar.Sky.Stars;
using CountingStar.UI;
using UnityEngine;

namespace CountingStar.Observation
{
    /// <summary>
    /// Shows what <see cref="StarObserver"/> is doing: a name label beside an aimed star or
    /// planet that is already lit, a message for each newly lit one, and a message when they are reset.
    /// </summary>
    public class ObservationHud : MonoBehaviour
    {
        [SerializeField] StarObserver observer;
        [SerializeField] StarField starField;
        [SerializeField] PlanetField planetField;
        [SerializeField] Camera viewCamera;
        [Tooltip("star_names.txt, built by CountingStar > Import Star Names.")]
        [SerializeField] TextAsset namesAsset;

        [Header("UI")]
        [SerializeField] StarLabel starLabel;
        [SerializeField] ToastStack discoveryToasts;
        [SerializeField] ToastStack systemToasts;

        StarNames names;

        void Awake() => names = StarNames.Load(namesAsset);

        void OnEnable()
        {
            observer.StarObserved += OnStarObserved;
            observer.PlanetObserved += OnPlanetObserved;
            observer.StarsReset += OnStarsReset;
        }

        void OnDisable()
        {
            observer.StarObserved -= OnStarObserved;
            observer.PlanetObserved -= OnPlanetObserved;
            observer.StarsReset -= OnStarsReset;
        }

        // LateUpdate: after StarObserver has picked this frame's target.
        void LateUpdate()
        {
            int star = observer.Target.StarIndex;
            int planet = observer.Target.PlanetIndex;
            if (star >= 0 && starField.IsLit(star))
            {
                int hip = starField.Catalog.Hip[star];
                starLabel.Show(names.TitleOf(hip), names.SubtitleOf(hip), viewCamera, starField.WorldDirection(star));
            }
            else if (planet >= 0 && planetField.IsLit((PlanetId)planet))
            {
                var id = (PlanetId)planet;
                starLabel.Show(PlanetNames.TitleOf(id), "行星", viewCamera, planetField.WorldDirection(id));
            }
            else
            {
                starLabel.Hide();
            }
        }

        void OnStarObserved(int index) =>
            discoveryToasts.Show($"發現新星星：{names.TitleOf(starField.Catalog.Hip[index])}");

        void OnPlanetObserved(PlanetId id) => discoveryToasts.Show($"發現行星：{PlanetNames.TitleOf(id)}");

        void OnStarsReset() => systemToasts.Show("已重製所有星星，時間設為現在");
    }
}
