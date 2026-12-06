using System;
using LastFleet.Dialogue;
using LastFleet.Localization;
using LastFleet.Shared.Text;
using LastFleet.ShipControl;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// The open conversation at the bottom centre (README: dialogue window), replacing the IMGUI DialogueWindow:
    /// speaker, "+n" for conversations waiting behind it, the line, a deadline bar with what happens when it
    /// runs out, and one button per answer or a button to continue. The game keeps running; only clicks on the
    /// window are kept from the ships. Answers have no keys, since the number keys select control groups.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudDialogueWindow : MonoBehaviour
    {
        const string ClosedClass = "dialogue-window--closed";

        [SerializeField] UIDocument _document;
        [SerializeField] DialogueService _dialogue;
        [SerializeField] ShipCommandInput _shipInput;

        VisualElement _window;
        Label _speaker;
        Label _waiting;
        Label _line;
        VisualElement _deadline;
        VisualElement _deadlineFill;
        Label _deadlineText;
        VisualElement _choices;
        DialogueNode _shownNode;
        string _shownLanguage;

        void Awake()
        {
            if (_document == null || _dialogue == null || _shipInput == null)
            {
                Debug.LogError("HudDialogueWindow needs its UI document, the dialogue service and the ship command input to block clicks behind it.", this);
                enabled = false;
            }
        }

        void OnDisable()
        {
            _window = null;
            _shownNode = null;
            if (_shipInput != null)
            {
                _shipInput.ClearBlockedScreenArea(this);
            }
        }

        // Every frame: the deadline bar moves smoothly, and the rest only changes when the node does.
        void Update()
        {
            if (_window == null && !TryBind())
            {
                return;
            }
            DialogueConversation conversation = _dialogue.Current;
            bool isOpen = conversation != null && !conversation.IsFinished;
            _window.EnableInClassList(ClosedClass, !isOpen);
            if (!isOpen)
            {
                _shownNode = null;
                return;
            }
            DialogueNode node = conversation.Current;
            // A resolved fixed text stands for the language, so a language switch rebuilds the window.
            string language = GameTextResolver.Resolve(DialogueTexts.ContinueButton);
            if (node != _shownNode || language != _shownLanguage)
            {
                _shownNode = node;
                _shownLanguage = language;
                ShowNode(node);
            }
            SetText(_waiting, _dialogue.WaitingCount > 0 ? "+" + _dialogue.WaitingCount : string.Empty);
            SetDisplay(_waiting, _dialogue.WaitingCount > 0);
            ShowDeadline(conversation, node);
        }

        void LateUpdate()
        {
            if (_window != null && !_window.ClassListContains(ClosedClass) && PanelScreenArea.TryGet(_window, out Rect screenArea))
            {
                _shipInput.SetBlockedScreenArea(this, screenArea);
            }
            else if (_shipInput != null)
            {
                _shipInput.ClearBlockedScreenArea(this);
            }
        }

        bool TryBind()
        {
            VisualElement window = _document.rootVisualElement?.Q("dialogue-window");
            if (window == null)
            {
                return false;
            }
            _document.rootVisualElement.pickingMode = PickingMode.Ignore;
            _window = window;
            _speaker = window.Q<Label>("dialogue-speaker");
            _waiting = window.Q<Label>("dialogue-waiting");
            _line = window.Q<Label>("dialogue-line");
            _deadline = window.Q("dialogue-deadline");
            _deadlineFill = window.Q("dialogue-deadline-fill");
            _deadlineText = window.Q<Label>("dialogue-deadline-text");
            _choices = window.Q("dialogue-choices");
            _shownNode = null;
            return true;
        }

        void ShowNode(DialogueNode node)
        {
            SetText(_speaker, GameTextResolver.Resolve(node.Speaker));
            SetText(_line, GameTextResolver.Resolve(node.Line));
            _choices.Clear();
            if (node.HasChoices)
            {
                for (int i = 0; i < node.Choices.Count; i++)
                {
                    int choiceIndex = i;
                    Button button = AddButton(GameTextResolver.Resolve(node.Choices[i].Label), () => Choose(node, choiceIndex));
                    // The answer the deadline takes stands out, so its consequence is visible at a glance.
                    button.EnableInClassList("dialogue-window__choice--default", node.HasTimeLimit && i == node.DefaultChoiceIndex);
                }
            }
            else
            {
                AddButton(GameTextResolver.Resolve(node.NextNodeId != null ? DialogueTexts.ContinueButton : DialogueTexts.EndButton),
                    () => Continue(node));
            }
        }

        void ShowDeadline(DialogueConversation conversation, DialogueNode node)
        {
            SetDisplay(_deadline, node.HasTimeLimit);
            if (!node.HasTimeLimit)
            {
                return;
            }
            float share = Mathf.Clamp01(conversation.SecondsLeft / node.TimeLimitSeconds);
            _deadlineFill.style.width = Length.Percent(share * 100f);
            GameText fallback = node.Choices[node.DefaultChoiceIndex].Label;
            SetText(_deadlineText, GameTextResolver.Resolve(DialogueTexts.TimeLeftLine.Format(
                ("seconds", Mathf.CeilToInt(conversation.SecondsLeft)), ("choice", fallback))));
        }

        Button AddButton(string text, Action onClicked)
        {
            Button button = new Button(onClicked) { text = text };
            button.AddToClassList("hud-button");
            button.AddToClassList("dialogue-window__choice");
            _choices.Add(button);
            return button;
        }

        // A click lands at most once per node: the node may have moved on between the frame and the click.
        void Choose(DialogueNode node, int choiceIndex)
        {
            if (IsCurrent(node))
            {
                _dialogue.Choose(choiceIndex);
            }
        }

        void Continue(DialogueNode node)
        {
            if (IsCurrent(node))
            {
                _dialogue.Continue();
            }
        }

        bool IsCurrent(DialogueNode node)
        {
            DialogueConversation conversation = _dialogue.Current;
            return conversation != null && conversation.Current == node;
        }

        static void SetText(TextElement element, string text)
        {
            if (element.text != text)
            {
                element.text = text;
            }
        }

        static void SetDisplay(VisualElement element, bool visible)
        {
            DisplayStyle display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (element.style.display != display)
            {
                element.style.display = display;
            }
        }
    }
}
