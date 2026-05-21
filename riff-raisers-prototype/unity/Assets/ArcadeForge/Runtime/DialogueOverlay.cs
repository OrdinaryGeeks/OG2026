/*
 * DialogueOverlay — walks DialogueTree nodes, exposes choices as Buttons,
 * emits sideEffectEvent on click and dialogueClosed when the dialogue ends.
 */
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArcadeForge.Runtime
{
    public sealed class DialogueOverlay : MonoBehaviour
    {
        Canvas _canvas;
        GameObject _panel;
        Text _speakerText;
        Text _bodyText;
        Transform _choicesRoot;
        Font _font;

        string _currentEntityId;
        Dictionary<string, object> _tree;
        string _currentNodeId;

        public bool IsOpen => _panel != null && _panel.activeSelf;

        public void Init(Canvas canvas)
        {
            _canvas = canvas;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUI();
            _panel.SetActive(false);
        }

        void BuildUI()
        {
            var go = new GameObject("DialoguePanel", typeof(RectTransform));
            go.transform.SetParent(_canvas.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var bg = go.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.78f);
            bg.raycastTarget = true;
            _panel = go;

            var spk = NewChild("Speaker", _panel.transform, new Vector2(0, 80), new Vector2(800, 24), new Vector2(0.5f, 0.5f));
            _speakerText = spk.AddComponent<Text>();
            _speakerText.font = _font;
            _speakerText.fontSize = 14;
            _speakerText.color = new Color(0.65f, 0.65f, 0.65f);
            _speakerText.alignment = TextAnchor.MiddleCenter;
            _speakerText.text = "";

            var body = NewChild("Body", _panel.transform, new Vector2(0, 40), new Vector2(800, 80), new Vector2(0.5f, 0.5f));
            _bodyText = body.AddComponent<Text>();
            _bodyText.font = _font;
            _bodyText.fontSize = 18;
            _bodyText.color = Color.white;
            _bodyText.alignment = TextAnchor.MiddleCenter;
            _bodyText.text = "";

            var choices = NewChild("Choices", _panel.transform, new Vector2(0, -60), new Vector2(400, 200), new Vector2(0.5f, 0.5f));
            var lg = choices.AddComponent<VerticalLayoutGroup>();
            lg.spacing = 8;
            lg.childAlignment = TextAnchor.MiddleCenter;
            lg.childControlHeight = false;
            lg.childControlWidth = true;
            _choicesRoot = choices.transform;
        }

        GameObject NewChild(string name, Transform parent, Vector2 anchoredPos, Vector2 size, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return go;
        }

        public void Open(string treeId, string entityId)
        {
            var env = EnvelopeRegistry.Get(treeId);
            if (env == null) return;
            _tree = env.Get("data").AsObj();
            _currentEntityId = entityId;
            _currentNodeId = _tree.Get("rootNodeId").AsStr();
            _panel.SetActive(true);
            Show();
        }

        void Show()
        {
            // Clear prior choices.
            for (int i = _choicesRoot.childCount - 1; i >= 0; i--) Destroy(_choicesRoot.GetChild(i).gameObject);

            var nodes = _tree.Get("nodes").AsArr();
            Dictionary<string, object> node = null;
            foreach (var raw in nodes)
            {
                var n = raw as Dictionary<string, object>;
                if (n != null && n.Get("id").AsStr() == _currentNodeId) { node = n; break; }
            }
            if (node == null) { Close(); return; }

            string speakerId = node.Get("speakerId").AsStr();
            var speakerEnv = EnvelopeRegistry.Get(speakerId);
            _speakerText.text = speakerEnv?.Get("data").AsObj().Get("displayName").AsStr() ?? speakerId;
            _bodyText.text = node.Get("text").AsStr();

            var choices = node.Get("choices").AsArr();
            if (choices != null)
            {
                foreach (var raw in choices)
                {
                    var c = raw as Dictionary<string, object>;
                    if (c == null) continue;
                    var btn = MakeChoiceButton(c.Get("text").AsStr());
                    btn.onClick.AddListener(() => OnChoice(c));
                }
            }
        }

        Button MakeChoiceButton(string label)
        {
            var go = new GameObject($"Choice_{label}", typeof(RectTransform));
            go.transform.SetParent(_choicesRoot, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(400, 40);

            var img = go.AddComponent<Image>();
            img.color = new Color(0.1f, 0.1f, 0.1f);

            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = new Color(0.1f, 0.1f, 0.1f);
            colors.highlightedColor = new Color(0.15f, 0.15f, 0.15f);
            colors.pressedColor = new Color(0.2f, 0.2f, 0.2f);
            btn.colors = colors;

            var lblGo = new GameObject("Text", typeof(RectTransform));
            lblGo.transform.SetParent(go.transform, false);
            var lrt = lblGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            var txt = lblGo.AddComponent<Text>();
            txt.font = _font;
            txt.fontSize = 14;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.text = label;
            return btn;
        }

        void OnChoice(Dictionary<string, object> choice)
        {
            string sfxEvent = choice.Get("sideEffectEvent").AsStr();
            var sfxPayload = choice.Get("sideEffectPayload").AsObj();
            if (!string.IsNullOrEmpty(sfxEvent)) EventBus.Emit(sfxEvent, sfxPayload ?? new Dictionary<string, object>());

            string next = choice.Get("nextNodeId").AsStr();
            if (string.IsNullOrEmpty(next)) { Close(); return; }
            _currentNodeId = next;
            Show();
        }

        void Close()
        {
            var entId = _currentEntityId;
            _currentEntityId = null;
            _tree = null;
            _panel.SetActive(false);
            if (!string.IsNullOrEmpty(entId))
                EventBus.Emit("dialogueClosed", new Dictionary<string, object> { ["entityId"] = entId });
        }
    }
}
