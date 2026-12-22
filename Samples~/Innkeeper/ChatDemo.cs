using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketNpc.Samples
{
    /// <summary>
    /// A chat on the screen: what the player types goes to CharacterChat.Send, and what comes back is shown.
    /// The screen is made here so the sample is only one script. In your game, use your own and connect it in the Inspector.
    /// </summary>
    [RequireComponent(typeof(CharacterChat))]
    public sealed class ChatDemo : MonoBehaviour
    {
        const int MostLetters = 1500;

        CharacterChat chat;
        Font font;
        Text history;
        InputField input;

        void Start()
        {
            chat = GetComponent<CharacterChat>();
            chat.onReply.AddListener(text => Write(chat.Character.characterName + ": " + text));
            chat.onNeedsHelp.AddListener(Write);

            font = Font.CreateDynamicFontFromOSFont("Arial", 28);
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            if (EventSystem.current == null) MakeEventSystem();

            history = MakeText(canvas.transform, new Color(0.96f, 0.91f, 0.8f), TextAnchor.LowerLeft);
            Place(history.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(40, 110), new Vector2(-40, -40));

            var box = new GameObject("Input", typeof(Image), typeof(InputField));
            box.transform.SetParent(canvas.transform, false);
            Place((RectTransform)box.transform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(40, 30), new Vector2(-40, 90));
            input = box.GetComponent<InputField>();
            input.textComponent = MakeText(box.transform, Color.black, TextAnchor.MiddleLeft);
            Place(input.textComponent.rectTransform, Vector2.zero, Vector2.one, new Vector2(16, 0), new Vector2(-16, 0));
            input.textComponent.supportRichText = false;
            input.characterLimit = 200;
            input.onEndEdit.AddListener(Send);
            input.ActivateInputField();

            Write("(Type something to the innkeeper and press Enter. Ask about a room, the dragon, the food...)");
        }

        void Send(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            Write("You: " + message);
            chat.Send(message);
            input.text = "";
            input.ActivateInputField();
        }

        void Write(string line)
        {
            string all = history.text + "\n\n" + line;
            history.text = all.Length > MostLetters ? all.Substring(all.Length - MostLetters) : all;
        }

        Text MakeText(Transform parent, Color color, TextAnchor anchor)
        {
            var text = new GameObject("Text", typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = font;
            text.fontSize = 26;
            text.color = color;
            text.alignment = anchor;
            text.supportRichText = false;
            return text;
        }

        static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 bottomLeft, Vector2 topRight)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = bottomLeft;
            rect.offsetMax = topRight;
        }

        static void MakeEventSystem()
        {
            var events = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            events.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            events.AddComponent<StandaloneInputModule>();
#endif
        }
    }
}
