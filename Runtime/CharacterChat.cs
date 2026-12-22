using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Events;

namespace PocketNpc
{
    [Serializable] public sealed class TextEvent : UnityEvent<string> { }

    /// <summary>
    /// Connects a character to your screen without code. Call Send from an input field, and show what onReply gives you.
    /// </summary>
    [AddComponentMenu("Pocket NPC/Character Chat")]
    public sealed class CharacterChat : MonoBehaviour
    {
        [SerializeField] Character character = null;
        [Tooltip("The text of every answer.")] public TextEvent onReply = new TextEvent();
        [Tooltip("The mood of the line, when it has one.")] public TextEvent onMood = new TextEvent();
        [Tooltip("The player may be in danger. The text says where to find help: show it plainly.")] public TextEvent onNeedsHelp = new TextEvent();
        [Tooltip("What the player typed when the character did not understand.")] public TextEvent onNotUnderstood = new TextEvent();

        Conversation conversation;

        /// <summary>The answer to the last message.</summary>
        public Reply LastReply { get; private set; }

        public Character Character
        {
            get => character;
            set { character = value; conversation = null; }
        }

        /// <summary>Sends what the player typed.</summary>
        public void Send(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            if (conversation == null) conversation = new Conversation(character);
            var reply = LastReply = conversation.Answer(message);
            if (reply.needsHelp) { onNeedsHelp.Invoke(reply.text); return; }
            if (!reply.understood)
            {
                onNotUnderstood.Invoke(message);
#if UNITY_EDITOR
                NotUnderstood?.Invoke(character, message, reply.missingTopic);
#endif
            }
            if (reply.mood.Length > 0) onMood.Invoke(reply.mood);
            onReply.Invoke(reply.text);
        }

#if UNITY_EDITOR
        /// <summary>Lets the Pocket NPC window collect what was not understood while you test.</summary>
        [NoAutoStaticsCleanup] public static event Action<Character, string, string> NotUnderstood;
#endif
    }
}
