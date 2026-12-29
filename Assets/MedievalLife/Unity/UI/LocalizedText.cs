using MedievalLife.Core.Localization;
using MedievalLife.Unity.Networking;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalLife.Unity.UI
{
    /// <summary>
    /// Lightweight UI Text localization binder defaulting to Bahasa Indonesia.
    /// Zero external dependencies; works cleanly on Android 4 GB RAM.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string _localizationKey;
        private Text _target;

        private void Awake()
        {
            _target = GetComponent<Text>();
            Refresh();
        }

        public void SetKey(string key)
        {
            _localizationKey = key;
            Refresh();
        }

        public void Refresh()
        {
            if (_target == null || string.IsNullOrEmpty(_localizationKey))
            {
                return;
            }

            if (MedievalLifeNetworkBootstrap.Instance != null &&
                MedievalLifeNetworkBootstrap.Instance.Runtime != null)
            {
                _target.text = MedievalLifeNetworkBootstrap.Instance.Runtime.Localization.Get(_localizationKey);
            }
            else
            {
                LocalizationService fallback = new LocalizationService { CurrentLanguage = LanguageCode.Id };
                _target.text = fallback.Get(_localizationKey);
            }
        }
    }
}
