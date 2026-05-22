/*
 * HudController — reads HudDefinition envelope, builds widgets, ticks them.
 * Uses legacy UnityEngine.UI (no TextMeshPro dependency).
 *
 * Widget kinds wired: Health, Resource, Hotbar, QuestLog. Minimap stubbed.
 * Anchor convention: top-side y is "into screen, downward"; bottom-side y
 * is "into screen, upward" (matches our JS prototype's interpretation).
 */
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace ArcadeForge.Runtime
{
    public sealed class HudController : MonoBehaviour
    {
        Canvas _canvas;
        GameState _state;
        Dictionary<string, object> _hud;

        // Widget refs we update each frame.
        Image _hpFill; Text _hpLabel;
        Image _manaFill; Text _manaLabel;
        Text _questText; GameObject _questPanel;
        Text[] _slotLabels; Image[] _slotCdMasks;
        Text _challengeText;

        Font _font;

        public Canvas Canvas => _canvas;

        public void Init(GameState state, Dictionary<string, object> hudEnv)
        {
            _state = state;
            _hud = hudEnv?.Get("data").AsObj();
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();
            BuildWidgets();
        }

        void BuildCanvas()
        {
            var go = new GameObject("HudCanvas");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;
            go.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            go.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
            go.AddComponent<GraphicRaycaster>();

            // EventSystem so dialogue clicks work. With the new Input System
            // we MUST use InputSystemUIInputModule — StandaloneInputModule
            // doesn't receive events when Active Input Handling is set to
            // "Input System Package" alone, and emits noisy warnings under
            // "Both". Match the platform's input handler exactly.
            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<InputSystemUIInputModule>();
#else
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
            }
        }

        void BuildWidgets()
        {
            if (_hud == null) return;
            var widgets = _hud.Get("widgets").AsArr();
            if (widgets == null) return;
            foreach (var raw in widgets)
            {
                var w = raw as Dictionary<string, object>;
                if (w == null) continue;
                string kind = w.Get("widgetKind").AsStr();
                var rect = AnchorRect(w);
                switch (kind)
                {
                    case "Health":   BuildBar(rect, "HpBar",   new Color(0.88f, 0.24f, 0.24f), out _hpFill,   out _hpLabel); break;
                    case "Resource": BuildBar(rect, "ResBar",  new Color(0.24f, 0.55f, 0.88f), out _manaFill, out _manaLabel); break;
                    case "Hotbar":   BuildHotbar(rect, w); break;
                    case "QuestLog": BuildQuestLog(rect); break;
                    case "Minimap":  BuildPlaceholder(rect, "Minimap"); break;
                }
            }

            // Cross-game challenge counter (manual placement, bottom-left).
            var cgGo = NewUiRect("ChallengeText", _canvas.transform,
                new Vector2(20, 20), new Vector2(400, 24), new Vector2(0, 0));
            _challengeText = cgGo.AddComponent<Text>();
            _challengeText.font = _font;
            _challengeText.fontSize = 14;
            _challengeText.color = new Color(1f, 0.78f, 0.28f);
            _challengeText.text = "";
        }

        void BuildBar(Rect r, string name, Color tint, out Image fill, out Text label)
        {
            var bg = NewUiRect(name + "Bg", _canvas.transform, r.position, r.size, new Vector2(0, 1));
            bg.AddComponent<Image>().color = new Color(0, 0, 0, 0.55f);

            var fillGo = NewUiRect(name + "Fill", bg.transform, Vector2.zero, r.size, new Vector2(0, 1));
            fill = fillGo.AddComponent<Image>();
            fill.color = tint;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;

            var labelGo = NewUiRect(name + "Label", bg.transform, new Vector2(8, 0), r.size, new Vector2(0, 1));
            label = labelGo.AddComponent<Text>();
            label.font = _font;
            label.fontSize = 14;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = Color.white;
        }

        void BuildHotbar(Rect r, Dictionary<string, object> w)
        {
            int slots = (int)(w.Get("configJson").AsObj()?.Get("slots")?.AsNum() ?? 4);
            _slotLabels = new Text[slots];
            _slotCdMasks = new Image[slots];

            var bg = NewUiRect("HotbarBg", _canvas.transform, r.position, r.size, new Vector2(0, 1));
            float slotW = r.size.x / slots;

            for (int i = 0; i < slots; i++)
            {
                var slot = NewUiRect($"Slot{i + 1}", bg.transform,
                    new Vector2(slotW * i + 2, 0), new Vector2(slotW - 4, r.size.y), new Vector2(0, 1));
                slot.AddComponent<Image>().color = new Color(0, 0, 0, 0.55f);

                var lbl = NewUiRect($"Slot{i + 1}Label", slot.transform,
                    Vector2.zero, new Vector2(slotW - 4, r.size.y), new Vector2(0, 1));
                _slotLabels[i] = lbl.AddComponent<Text>();
                _slotLabels[i].font = _font;
                _slotLabels[i].fontSize = 12;
                _slotLabels[i].alignment = TextAnchor.MiddleCenter;
                _slotLabels[i].color = new Color(1f, 0.78f, 0.28f);

                var mask = NewUiRect($"Slot{i + 1}Cd", slot.transform,
                    Vector2.zero, new Vector2(slotW - 4, r.size.y), new Vector2(0, 1));
                _slotCdMasks[i] = mask.AddComponent<Image>();
                _slotCdMasks[i].color = new Color(0, 0, 0, 0.55f);
                _slotCdMasks[i].type = Image.Type.Filled;
                _slotCdMasks[i].fillMethod = Image.FillMethod.Vertical;
                _slotCdMasks[i].fillOrigin = (int)Image.OriginVertical.Top;
                _slotCdMasks[i].fillAmount = 0f;
            }
        }

        void BuildQuestLog(Rect r)
        {
            _questPanel = NewUiRect("QuestLog", _canvas.transform, r.position, r.size, new Vector2(0, 1));
            _questPanel.AddComponent<Image>().color = new Color(0, 0, 0, 0.55f);
            var labelGo = NewUiRect("QuestText", _questPanel.transform,
                new Vector2(10, 10), new Vector2(r.size.x - 20, r.size.y - 20), new Vector2(0, 1));
            _questText = labelGo.AddComponent<Text>();
            _questText.font = _font;
            _questText.fontSize = 13;
            _questText.alignment = TextAnchor.UpperLeft;
            _questText.color = Color.white;
            _questText.supportRichText = true;
        }

        void BuildPlaceholder(Rect r, string name)
        {
            var bg = NewUiRect(name + "Placeholder", _canvas.transform, r.position, r.size, new Vector2(0, 1));
            bg.AddComponent<Image>().color = new Color(0, 0, 0, 0.4f);
            var lg = NewUiRect(name + "Label", bg.transform, Vector2.zero, r.size, new Vector2(0, 1));
            var t = lg.AddComponent<Text>();
            t.font = _font;
            t.fontSize = 12;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(0.6f, 0.6f, 0.6f);
            t.text = $"[{name}]";
        }

        Rect AnchorRect(Dictionary<string, object> w)
        {
            var canvasRes = _hud.Get("canvasResolution").AsObj();
            float W = canvasRes != null ? (float)canvasRes.Get("width").AsNum() : 1920;
            float H = canvasRes != null ? (float)canvasRes.Get("height").AsNum() : 1080;
            var sz = w.Get("size").AsObj();
            var off = w.Get("offset").AsObj();
            float wd = (float)sz.Get("width").AsNum();
            float ht = (float)sz.Get("height").AsNum();
            float ox = (float)off.Get("x").AsNum();
            float oy = (float)off.Get("y").AsNum();
            string anchor = w.Get("anchor").AsStr() ?? "topLeft";

            // Convention: positive offset goes INWARD from the named edge.
            float by = 0, bx = 0;
            if (anchor.StartsWith("top"))    by = oy;
            else if (anchor.StartsWith("middle")) by = H / 2 - ht / 2 + oy;
            else if (anchor.StartsWith("bottom")) by = H - ht - oy;

            if (anchor.EndsWith("Left"))   bx = ox;
            else if (anchor.EndsWith("Center")) bx = W / 2 - wd / 2 + ox;
            else if (anchor.EndsWith("Right"))  bx = W - wd + ox;
            return new Rect(bx, by, wd, ht);
        }

        GameObject NewUiRect(string name, Transform parent, Vector2 pos, Vector2 size, Vector2 anchorMinMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMinMax;
            rt.anchorMax = anchorMinMax;
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(pos.x, -pos.y);
            rt.sizeDelta = size;
            return go;
        }

        void Update()
        {
            if (_state == null) return;

            if (_hpFill != null) _hpFill.fillAmount = _state.HpMax > 0 ? _state.Hp / _state.HpMax : 0f;
            if (_hpLabel != null) _hpLabel.text = $"HP {Mathf.RoundToInt(_state.Hp)}/{Mathf.RoundToInt(_state.HpMax)}";
            if (_manaFill != null) _manaFill.fillAmount = _state.ManaMax > 0 ? _state.Mana / _state.ManaMax : 0f;
            if (_manaLabel != null) _manaLabel.text = $"RES {Mathf.RoundToInt(_state.Mana)}/{Mathf.RoundToInt(_state.ManaMax)}";

            if (_slotLabels != null)
            {
                for (int i = 0; i < _slotLabels.Length; i++)
                {
                    string skillId = i < _state.Hotbar.Length ? _state.Hotbar[i] : null;
                    var skillEnv = string.IsNullOrEmpty(skillId) ? null : EnvelopeRegistry.Get(skillId);
                    if (skillEnv != null)
                    {
                        var sd = skillEnv.Get("data").AsObj();
                        _slotLabels[i].text = $"{sd.Get("displayName").AsStr()}\n[{i + 1}]";
                        float cd = _state.Cooldowns.GetValueOrDefault(skillId);
                        float maxCd = (float)(sd.Get("cooldown")?.AsNum() ?? 1);
                        _slotCdMasks[i].fillAmount = maxCd > 0 ? Mathf.Clamp01(cd / maxCd) : 0f;
                    }
                    else
                    {
                        _slotLabels[i].text = $"[{i + 1}]";
                        _slotCdMasks[i].fillAmount = 0f;
                    }
                }
            }

            if (_questPanel != null && _questText != null)
            {
                bool any = _state.ActiveQuests.Count > 0;
                _questPanel.SetActive(any);
                if (any)
                {
                    var sb = new System.Text.StringBuilder();
                    sb.AppendLine("<b>Quests</b>");
                    foreach (var kv in _state.ActiveQuests)
                    {
                        var def = EnvelopeRegistry.Data(kv.Key);
                        if (def == null) continue;
                        sb.AppendLine(def.Get("name").AsStr());
                        var steps = def.Get("steps").AsArr();
                        foreach (var sid in kv.Value.CurrentStepIds)
                        {
                            Dictionary<string, object> stepDef = null;
                            foreach (var raw in steps) { var s = raw as Dictionary<string, object>; if (s?.Get("id").AsStr() == sid) { stepDef = s; break; } }
                            if (stepDef == null) continue;
                            int have = kv.Value.StepCounts.GetValueOrDefault(sid);
                            int need = (int)(stepDef.Get("count")?.AsNum() ?? 1);
                            sb.AppendLine($"  • {stepDef.Get("description").AsStr()} ({have}/{need})");
                        }
                    }
                    _questText.text = sb.ToString();
                }
            }

            if (_challengeText != null)
            {
                int cur = _state.ChallengeCounters.GetValueOrDefault("riff-raisers:challenge-cure-100-zombies");
                _challengeText.text = cur > 0 ? $"Challenge: {cur} / 100 cured" : "";
            }
        }
    }
}
