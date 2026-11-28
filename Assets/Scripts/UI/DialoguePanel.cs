using System;
using System.Collections.Generic;
using CannonDeepSea.Core;
using CannonDeepSea.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI
{
    /// <summary>
    /// Bölge açılış diyaloğu: konuşanın adı ve sözü, harf harf yazılır. Boşluk / Enter / tık ile ilerler, Esc atlar.
    /// Oyun bu sırada durur (zaman ölçeği 0); bitince verilen iş çağrılır (maç başlar).
    /// </summary>
    public sealed class DialoguePanel : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] Text speaker;
        [SerializeField] Text line;
        [SerializeField] Text hint;
        [SerializeField] Image accent;
        [SerializeField] Text regionTitle;
        [SerializeField, Min(1f)] float charactersPerSecond = 55f;

        [Header("Konuşan renkleri")]
        [SerializeField] Color admiralColor = new Color(1f, 0.45f, 0.42f, 1f);
        [SerializeField] Color crabColor = new Color(1f, 0.68f, 0.64f, 1f);
        [SerializeField] Color otherColor = new Color(0.8f, 0.9f, 1f, 1f);

        readonly List<DialogueLine> _lines = new List<DialogueLine>();
        CaptainData _captain;
        Action _done;
        int _index;
        float _shown;
        bool _playing;

        public bool IsPlaying => _playing;

        void Awake()
        {
            if (root != null) root.SetActive(false);
        }

        public void Play(RegionData region, CaptainData captain, Action done)
        {
            _lines.Clear();
            if (region != null) _lines.AddRange(region.dialogue);
            _captain = captain;
            _done = done;
            _index = 0;
            if (_lines.Count == 0)
            {
                done?.Invoke();
                return;
            }
            _playing = true;
            Time.timeScale = 0f;
            UiFocus.Captured = true;
            if (root != null) root.SetActive(true);
            if (regionTitle != null) regionTitle.text = region.displayName + (string.IsNullOrEmpty(region.subtitle) ? "" : "\n<size=26>" + region.subtitle + "</size>");
            Show(0);
        }

        void Update()
        {
            if (!_playing) return;

            DialogueLine current = _lines[_index];
            string full = Format(current.text);
            if (_shown < full.Length)
            {
                _shown += Time.unscaledDeltaTime * charactersPerSecond;
                line.text = full.Substring(0, Mathf.Min(full.Length, Mathf.FloorToInt(_shown)));
            }

            if (KeyboardInput.CancelPressedThisFrame)
            {
                Finish();
                return;
            }
            if (!KeyboardInput.AdvancePressedThisFrame) return;

            if (_shown < full.Length)
            {
                _shown = full.Length;
                line.text = full;
            }
            else if (_index + 1 < _lines.Count) Show(_index + 1);
            else Finish();
        }

        void Show(int index)
        {
            _index = index;
            _shown = 0f;
            DialogueLine l = _lines[index];
            string who = Format(l.speaker);
            if (speaker != null) speaker.text = who;
            if (line != null) line.text = "";
            Color c = who.Contains("Amiral") ? admiralColor : who.Contains("Yengeç") ? crabColor : _captain != null && who == _captain.displayName ? _captain.color : otherColor;
            if (speaker != null) speaker.color = c;
            if (accent != null) accent.color = c;
            if (hint != null) hint.text = (index + 1) + " / " + _lines.Count + "    Boşluk: devam    Esc: geç";
        }

        string Format(string text) => string.IsNullOrEmpty(text) ? "" : text.Replace("{kaptan}", _captain != null ? _captain.displayName : "Kaptan");

        void Finish()
        {
            _playing = false;
            if (root != null) root.SetActive(false);
            UiFocus.Captured = false;
            Time.timeScale = 1f;
            Action done = _done;
            _done = null;
            done?.Invoke();
        }
    }
}
