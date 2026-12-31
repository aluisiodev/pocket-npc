using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace PocketNpc.Editor
{
    /// <summary>Window > Pocket NPC: write topics and lines, train, talk to the character and teach what it did not understand.</summary>
    public sealed class CharacterWindow : EditorWindow
    {
        /// <summary>Something the character did not understand. missingTopic is set when it knows the topic but has no lines about it.</summary>
        [Serializable] struct Missed { public string message, missingTopic; }

        const int EnoughPhrases = 30;
        const int MostNotUnderstood = 200;

        [SerializeField] Character character;
        [SerializeField] int chosen;
        [SerializeField] List<Missed> notUnderstood = new List<Missed>();
        SerializedObject edited;
        List<PhraseBook.BuiltIn> builtIns;
        Conversation conversation;
        readonly List<string> talk = new List<string>();
        string typed = "", newTopic = "", report = "", reportedOn = "";
        Vector2 listScroll, topicScroll, talkScroll, missedScroll;

        Task<(byte[] model, string[] intents, List<string> misread)> training;
        CancellationTokenSource stop;
        Character trained;
        string trainedOn;
        volatile float progress;

        [MenuItem("Window/Pocket NPC")]
        public static void Open() => GetWindow<CharacterWindow>("Pocket NPC").minSize = new Vector2(720, 480);

        public static void Open(Character character)
        {
            Open();
            GetWindow<CharacterWindow>().Show(character);
        }

        void OnEnable()
        {
            CharacterChat.NotUnderstood += Remember;
            Undo.undoRedoPerformed += Repaint;
        }

        void OnDisable()
        {
            CharacterChat.NotUnderstood -= Remember;
            Undo.undoRedoPerformed -= Repaint;
            stop?.Cancel();
        }

        void Show(Character next)
        {
            if (next == character) return;
            character = next;
            edited = null;
            chosen = 0;
            Restart();
            notUnderstood.Clear();
            report = "";
        }

        void Restart()
        {
            conversation = null;
            talk.Clear();
        }

        void Remember(Character who, string message, string missingTopic)
        {
            if (who != character || notUnderstood.Any(m => m.message == message) || notUnderstood.Count >= MostNotUnderstood) return;
            notUnderstood.Add(new Missed { message = message, missingTopic = missingTopic ?? "" });
            Repaint();
        }

        void OnGUI()
        {
            if (builtIns == null) builtIns = PhraseBook.BuiltIns();
            Toolbar();
            if (character == null)
            {
                EditorGUILayout.HelpBox("Choose a character above, or create one with Assets > Create > Pocket NPC > Character.", MessageType.Info);
                return;
            }
            if (edited == null || edited.targetObject != character) edited = new SerializedObject(character);
            edited.Update();
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(200))) TopicList();
                using (new EditorGUILayout.VerticalScope()) ChosenTopic();
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(280))) { Talk(); NotUnderstood(); }
            }
            if (edited.ApplyModifiedProperties()) conversation = null;
        }

        // ---- top

        void Toolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                var next = (Character)EditorGUILayout.ObjectField(character, typeof(Character), false, GUILayout.Width(260));
                if (next != character) Show(next);
                GUILayout.FlexibleSpace();
                if (character == null) return;
                if (training != null)
                {
                    GUILayout.Label($"Training {trained.name}... {progress:P0}");
                    if (GUILayout.Button("Cancel", EditorStyles.toolbarButton)) stop.Cancel();
                    return;
                }
                string phrases = PhraseBook.Fingerprint(character);
                if (phrases != reportedOn) report = "";
                bool upToDate = character.model != null && phrases == character.trainedOn;
                GUILayout.Label(upToDate ? "Up to date" : "You changed phrases");
                using (new EditorGUI.DisabledScope(upToDate))
                    if (GUILayout.Button("Train", EditorStyles.toolbarButton, GUILayout.Width(70))) Train();
            }
            if (report.Length > 0) EditorGUILayout.HelpBox(report, MessageType.Info);
        }

        // ---- left

        void TopicList()
        {
            if (GUILayout.Toggle(chosen < 0, "Character", "Button")) chosen = -1;
            var topics = edited.FindProperty("topics");
            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            for (int i = 0; i < topics.arraySize; i++)
            {
                string intent = topics.GetArrayElementAtIndex(i).FindPropertyRelative("intent").stringValue;
                int lines = i < character.topics.Count ? character.topics[i].lines.Count(l => !string.IsNullOrWhiteSpace(l.text)) : 0;
                string label = Called(intent) + (lines == 0 ? "  (no lines)" : $"  ({lines})");
                if (GUILayout.Toggle(chosen == i, label, "Button") && chosen != i) { chosen = i; GUI.FocusControl(null); }
            }
            EditorGUILayout.EndScrollView();

            if (GUILayout.Button("Add topic")) AddMenu().ShowAsContext();
            using (new EditorGUILayout.HorizontalScope())
            {
                newTopic = EditorGUILayout.TextField(newTopic);
                using (new EditorGUI.DisabledScope(newTopic.Trim().Length == 0 || character.Find(newTopic.Trim()) != null))
                    if (GUILayout.Button("New", GUILayout.Width(44))) { AddTopic(newTopic.Trim()); newTopic = ""; }
            }
        }

        // The topics nobody has to teach: their lines wait for words, not for phrases.
        static readonly (string intent, string called, string help)[] OwnTopics =
        {
            (Character.Unknown, "Does not understand", "Said when the character does not understand. {word} becomes a word the player used: \"{word}? Never heard of it.\" Lines with {word} are skipped when there is no good word."),
            (Character.LastLine, "About the last line", "Said when the player asks about whatever the character said last, and that line has no follow-up for it. Write answers that fit after any line: \"Why? Ask my mother, she started it.\" In When, \"why?\" stands for every way of asking why, and \"don't worry...\" for remarks of that kind. Lines with an empty When answer other remarks, such as \"that's a lot\"."),
            (Character.Knows, "People and things they know", "Said whenever the player brings it up, whatever the talk is about. In When, write who or what it is and what players ask about it: \"baker/bread + who?\", \"baker + where?/live\". The one that fits the message best wins. \"baker\" alone answers everything else about the baker."),
            (Character.Asks, "Questions they ask", "Asked after an answer that asks nothing, one at a time, so that the talk goes on: \"And what brings you here?\" In When, write the words that bring it up, or leave it empty for any moment. Give each question a follow-up for \"*\" that suits any answer, and others for the answers you expect: \"yes\", \"no/not\", \"dragon/gold\", \"back?\" (\"and you?\") and \"why?\"."),
        };
        static string Called(string intent) => OwnTopics.FirstOrDefault(t => t.intent == intent).called ?? intent;
        static bool Learns(string intent) => intent == Character.Unknown || OwnTopics.All(t => t.intent != intent);

        GenericMenu AddMenu()
        {
            var menu = new GenericMenu();
            foreach (var own in OwnTopics.Where(t => character.Find(t.intent) == null)) menu.AddItem(new GUIContent(own.called), false, () => AddTopic(own.intent));
            foreach (var b in builtIns)
            {
                var label = new GUIContent($"{b.group}/{b.intent}: {b.description.Replace("/", " ")}");
                if (character.Find(b.intent) != null) menu.AddDisabledItem(label);
                else menu.AddItem(label, false, () => AddTopic(b.intent));
            }
            return menu;
        }

        void AddTopic(string intent)
        {
            Undo.RecordObject(character, "Add topic");
            character.topics.Add(new Topic { intent = intent, lines = intent == Character.LastLine ? Character.LastLineQuestions() : new List<Line> { new Line() } });
            EditorUtility.SetDirty(character);
            chosen = character.topics.Count - 1;
            conversation = null;
        }

        // ---- middle

        void ChosenTopic()
        {
            var topics = edited.FindProperty("topics");
            topicScroll = EditorGUILayout.BeginScrollView(topicScroll);
            if (chosen < 0 || topics.arraySize == 0)
            {
                foreach (string field in new[] { "characterName", "language", "askWhich", "condolences", "help", "sureEnough", "staysOnTopic" }) EditorGUILayout.PropertyField(edited.FindProperty(field));
                if (character.Help != character.help && !string.IsNullOrWhiteSpace(character.help)) EditorGUILayout.HelpBox("Players will read: " + character.Help, MessageType.Info);
                if (string.IsNullOrWhiteSpace(character.help)) EditorGUILayout.HelpBox("Say where a player in danger can find real help.", MessageType.Error);
                EditorGUILayout.EndScrollView();
                return;
            }
            chosen = Mathf.Min(chosen, topics.arraySize - 1);
            var topic = topics.GetArrayElementAtIndex(chosen);
            string intent = topic.FindPropertyRelative("intent").stringValue;
            var builtIn = builtIns.FirstOrDefault(b => b.intent == intent);

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(Called(intent), EditorStyles.boldLabel);
                if (GUILayout.Button("Remove topic", GUILayout.Width(100)) && EditorUtility.DisplayDialog("Pocket NPC", $"Remove {intent} and its lines?", "Remove", "Keep"))
                {
                    topics.DeleteArrayElementAtIndex(chosen);
                    chosen = Mathf.Max(0, chosen - 1);
                    EditorGUILayout.EndScrollView();
                    return;
                }
            }
            var own = OwnTopics.FirstOrDefault(t => t.intent == intent);
            if (own.intent != null) EditorGUILayout.HelpBox(own.help, MessageType.Info);
            else if (builtIn.intent != null)
                EditorGUILayout.HelpBox($"Built in: {builtIn.description}. It already knows many phrases. Add more only if you miss some.", MessageType.Info);

            EditorGUILayout.PropertyField(topic.FindPropertyRelative("lines"), new GUIContent("What the character says"), true);
            if (!Learns(intent)) { EditorGUILayout.EndScrollView(); return; }
            if (intent != Character.Unknown) EditorGUILayout.PropertyField(topic.FindPropertyRelative("about"));
            EditorGUILayout.PropertyField(topic.FindPropertyRelative("phrases"), new GUIContent("What players say"));
            int count = topic.FindPropertyRelative("phrases").stringValue.Split('\n').Count(p => p.Trim().Length > 0);
            if (builtIn.intent == null && intent != Character.Unknown && count < EnoughPhrases)
                EditorGUILayout.HelpBox($"{count} of about {EnoughPhrases} phrases. Write them the way people type, each one different from the others.", MessageType.Warning);
            EditorGUILayout.EndScrollView();
        }

        // ---- right

        void Talk()
        {
            GUILayout.Label("Talk to the character", EditorStyles.boldLabel);
            talkScroll = EditorGUILayout.BeginScrollView(talkScroll, EditorStyles.helpBox, GUILayout.MinHeight(180));
            foreach (string line in talk) GUILayout.Label(line, EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndScrollView();
            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter) && GUI.GetNameOfFocusedControl() == "typed";
            if (enter) Event.current.Use();
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.SetNextControlName("typed");
                typed = EditorGUILayout.TextField(typed);
                if ((GUILayout.Button("Send", GUILayout.Width(50)) || enter) && typed.Trim().Length > 0) Send();
            }
            if (GUILayout.Button("Start over")) Restart();
        }

        void Send()
        {
            edited.ApplyModifiedProperties();
            if (character.model == null) character.UseBuiltInModel();
            if (conversation == null) conversation = new Conversation(character);
            var reply = conversation.Answer(typed);
            talk.Add("> " + typed);
            talk.Add($"{reply.text}\n[{reply.topic} {reply.chance:P0}{(reply.mood.Length > 0 ? ", " + reply.mood : "")}]");
            if (!reply.understood) Remember(character, typed, reply.missingTopic);
            typed = "";
            talkScroll.y = float.MaxValue;
            GUI.FocusControl(null);
            EditorGUI.FocusTextInControl("typed");
            Repaint();
        }

        /// <summary>Messages from this window and from Play mode. Each one can become a phrase of a topic.</summary>
        void NotUnderstood()
        {
            GUILayout.Label($"Not understood ({notUnderstood.Count})", EditorStyles.boldLabel);
            missedScroll = EditorGUILayout.BeginScrollView(missedScroll, EditorStyles.helpBox, GUILayout.MinHeight(120));
            foreach (var missed in notUnderstood.ToArray())
                using (new EditorGUILayout.HorizontalScope())
                {
                    bool noLines = missed.missingTopic.Length > 0 && character.Find(missed.missingTopic) == null;
                    GUILayout.Label(noLines ? $"{missed.message}\n(about {missed.missingTopic}, no lines yet)" : missed.message, EditorStyles.wordWrappedLabel);
                    if (GUILayout.Button("Teach", GUILayout.Width(50))) TeachMenu(missed, noLines).ShowAsContext();
                    if (GUILayout.Button("x", GUILayout.Width(20))) notUnderstood.Remove(missed);
                }
            EditorGUILayout.EndScrollView();
        }

        GenericMenu TeachMenu(Missed missed, bool noLines)
        {
            var menu = new GenericMenu();
            if (noLines)
            {
                menu.AddItem(new GUIContent($"Write lines about {missed.missingTopic}"), false, () => { AddTopic(missed.missingTopic); notUnderstood.Remove(missed); });
                menu.AddSeparator("");
            }
            foreach (var topic in character.topics.Where(t => Learns(t.intent)))
            {
                var chosenTopic = topic;
                string label = topic.intent == Character.Unknown ? "It is right not to understand this" : topic.intent;
                menu.AddItem(new GUIContent(label), false, () =>
                {
                    Undo.RecordObject(character, "Teach phrase");
                    chosenTopic.phrases = (chosenTopic.phrases.TrimEnd() + "\n" + missed.message.Replace('\n', ' ')).TrimStart();
                    EditorUtility.SetDirty(character);
                    notUnderstood.Remove(missed);
                });
            }
            return menu;
        }

        // ---- training

        void Train()
        {
            edited?.ApplyModifiedProperties();
            var yours = PhraseBook.Of(character);
            report = "";
            if (yours.Count == 0)
            {
                Undo.RecordObject(character, "Use the built-in model");
                character.UseBuiltInModel();
                EditorUtility.SetDirty(character);
                Restart();
                return;
            }
            trained = character;
            trainedOn = PhraseBook.Fingerprint(character);
            progress = 0;
            stop = new CancellationTokenSource();
            var cancel = stop.Token;
            var read = yours.Select(p => new Phrase { intent = p.intent, language = p.language, text = character.NameAsLume(p.text) }).ToList();
            var all = PhraseBook.Together(read, PhraseBook.FromPackage());
            training = Task.Run(() =>
            {
                var (model, intents) = Trainer.Train(all, progress: p => progress = p, cancel: cancel);
                return (model, intents, Trainer.Misread(new WordReader(model, intents), intents, read));
            }, cancel);
            EditorApplication.update += Wait;
        }

        void Wait()
        {
            if (this != null) Repaint();
            if (!training.IsCompleted) return;
            EditorApplication.update -= Wait;
            var done = training;
            training = null;
            if (done.IsCanceled) { Report("Training canceled. Nothing changed."); return; }
            if (done.IsFaulted) { Debug.LogException(done.Exception); Report("Training failed. The Console says why."); return; }
            if (trained != null) Keep(done.Result.model, done.Result.intents, done.Result.misread);
        }

        void Keep(byte[] model, string[] intents, List<string> misread)
        {
            string path = trained.trainedOn.Length > 0 && trained.model != null ? AssetDatabase.GetAssetPath(trained.model) : "";
            if (!path.StartsWith("Assets/", StringComparison.Ordinal))
                path = AssetDatabase.GenerateUniqueAssetPath(Path.ChangeExtension(AssetDatabase.GetAssetPath(trained), null) + " model.bytes");
            File.WriteAllBytes(path, model);
            AssetDatabase.ImportAsset(path);
            // No undo: the model file was already replaced, and the intents must match it.
            trained.model = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            trained.intents = intents;
            trained.trainedOn = trainedOn;
            EditorUtility.SetDirty(trained);
            AssetDatabase.SaveAssetIfDirty(trained);
            Restart();
            Report(misread.Count == 0
                ? "Trained. It reads every phrase you wrote correctly."
                : $"Trained. It still misreads {misread.Count} of your phrases. They may be too close to another topic:\n" + string.Join("\n", misread.Take(8)));
        }

        /// <summary>Shown until the phrases change.</summary>
        void Report(string text)
        {
            if (character == null) return;
            report = text;
            reportedOn = PhraseBook.Fingerprint(character);
        }
    }

    /// <summary>A button on the character's Inspector that opens the window.</summary>
    [CustomEditor(typeof(Character))]
    sealed class CharacterInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            if (GUILayout.Button("Open in Pocket NPC", GUILayout.Height(28))) CharacterWindow.Open((Character)target);
            EditorGUILayout.Space();
            DrawDefaultInspector();
        }
    }
}
