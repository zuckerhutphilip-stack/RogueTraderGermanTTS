using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using Kingmaker;
using Kingmaker.AreaLogic.Cutscenes;
using Kingmaker.AreaLogic.Cutscenes.Commands;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.DialogSystem;
using Kingmaker.DialogSystem.Blueprints;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Mechanics.Entities;
using Kingmaker.UnitLogic.Interaction;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.View.MapObjects;
using Kingmaker.View.MapObjects.SriptZones;
using Kingmaker.View.Spawners;

#pragma warning disable CS0612 // Read legacy game assets as well as current ones.
namespace RogueTraderGermanTTS
{
    // Read references only. Never run game actions, evaluate conditions or resolve
    // contextual unit evaluators outside their original game context.
    internal static class AreaSpeechWarmup119
    {
        private sealed class Node
        {
            internal object Value = null!;
            internal int Priority;
            internal Entity? Owner;
        }
        private sealed class Job
        {
            internal Segment Segment = null!;
            internal int Priority;
            internal bool Running, Finished;
            internal Func<bool>? CacheResident;
        }
        private static readonly Dictionary<(string,string,string,SpeechCategory),HashSet<Job>> Texts =
            new Dictionary<(string,string,string,SpeechCategory),HashSet<Job>>();
        private static DateTime nextCacheCount;
        private static int cachedTextCount;
        private static readonly Queue<Node>[] Nodes = MakeQueues<Node>();
        private static readonly Queue<Job>[] Jobs = MakeQueues<Job>();
        private static readonly HashSet<(object, int, Entity?)> Seen = new HashSet<(object, int, Entity?)>();
        private static readonly Dictionary<(string, string, string, SpeechCategory, string), Job> Requested =
            new Dictionary<(string, string, string, SpeechCategory, string), Job>();
        private static readonly List<(Entity Entity, int Priority)> Proximity =
            new List<(Entity, int)>();
        private static readonly object CancellationGate = new object();
        private static CancellationTokenSource? activeCancellation;
        private static Task<TtsResult>? activeTask;
        private static Job? activeJob;
        private static IEnumerator<Entity>? entities;
        private static bool armed, started, scanDone, capacityLogged;
        private static DateTime earliest, resumeAfter;
        private static DateTime nextProximity;
        private static DateTime nextReport;
        private static int proximityIndex;
        private static bool finishedLogged, limitLogged;
        private static int completed, failed, renderFailed;
        private static DateTime finishedAt;
        internal static (bool Visible, bool Discovering, bool WaitingForEntry, bool CachePaused,
            int Processed, int Total, int Errors, int Cached) DisplayState()
        {
            if (!armed) return (false, false, false, false, 0, 0, 0, 0);
            var loading = LoadingProcess.Instance;
            bool waiting = loading != null && loading.IsLoadingScreenShown && (bool)loading.IsAwaitingUserInput;
            bool discovering = !scanDone || Nodes.Any(q => q.Count > 0);
            bool visible = waiting || !finishedLogged || (DateTime.UtcNow - finishedAt).TotalSeconds < 8;
            if(DateTime.UtcNow >= nextCacheCount)
            {
                cachedTextCount=Texts.Values.Count(jobs=>jobs.Count>0 && jobs.All(j=>j.CacheResident?.Invoke()==true));
                nextCacheCount=DateTime.UtcNow.AddSeconds(2);
            }
            return (visible, discovering, waiting, capacityLogged, completed + renderFailed,
                Texts.Count, renderFailed, cachedTextCount);
        }
        private static readonly FieldInfo? BarkName = AccessTools.Field(typeof(CommandBarkEntity), "m_SpeakerName");
        private static readonly FieldInfo? UnitBarkName = AccessTools.Field(typeof(CommandBarkUnit), "m_SpeakerName");
        private static readonly FieldInfo? MapBark = AccessTools.Field(typeof(InteractionBarkSettings), "Bark");
        private static readonly FieldInfo? MapRandom = AccessTools.Field(typeof(InteractionBarkSettings), "RandomBarks");
        private static readonly FieldInfo? MapUseRandom = AccessTools.Field(typeof(InteractionBarkSettings), "UseRandomBark");
        private static readonly FieldInfo? UnitBarkText = AccessTools.Field(typeof(SpawnerInteractionBark), "Bark");
        private static readonly FieldInfo? UnitRandom = AccessTools.Field(typeof(SpawnerInteractionBark), "RandomBarks");
        private static readonly FieldInfo? UnitUseRandom = AccessTools.Field(typeof(SpawnerInteractionBark), "UseRandomBark");
        private static Queue<T>[] MakeQueues<T>() => Enumerable.Range(0, 5).Select(_ => new Queue<T>()).ToArray();

        internal static void BeginAfterLoad()
        {
            if (armed) return;
            Stop();
            armed = true;
            earliest = DateTime.UtcNow.AddSeconds(1);
        }

        internal static void YieldToSpeech()
        {
            lock (CancellationGate)
                try { activeCancellation?.Cancel(); } catch (ObjectDisposedException) { }
        }

        internal static void Stop()
        {
            armed = started = scanDone = false;
            YieldToSpeech();
            ReleaseActive(false);
            entities?.Dispose();
            entities = null;
            foreach (var q in Nodes) q.Clear();
            foreach (var q in Jobs) q.Clear();
            Seen.Clear(); Requested.Clear(); Proximity.Clear();
            Texts.Clear(); cachedTextCount=0; nextCacheCount=DateTime.MinValue;
            completed = failed = renderFailed = 0; capacityLogged = false;
            proximityIndex = 0; nextProximity = DateTime.MinValue;
            nextReport = DateTime.MinValue; finishedLogged = limitLogged = false;
            resumeAfter = DateTime.MinValue;
        }

        private static void ReleaseActive(bool retry)
        {
            var task = activeTask;
            var job = activeJob;
            CancellationTokenSource? cancellation;
            lock (CancellationGate)
            {
                cancellation = activeCancellation;
                activeCancellation = null;
            }
            activeTask = null; activeJob = null;
            if (retry && job != null) Jobs[job.Priority - 1].Enqueue(job);
            if (task == null) { cancellation?.Dispose(); return; }
            _ = task.ContinueWith(t => { var observed = t.Exception; cancellation?.Dispose(); },
                CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }

        private static IEnumerable<Entity> AreaEntities()
        {
            var area = Game.Instance?.LoadedAreaState;
            if (area == null) yield break;
            foreach (var scene in area.GetAllSceneStates())
            {
                if (!scene.IsSceneLoaded) continue;
                for (int i = 0; i < scene.AllEntityData.Count; i++)
                {
                    var entity = scene.AllEntityData[i];
                    if (entity != null && !entity.IsDisposed && entity.IsInGame) yield return entity;
                }
            }
        }

        private static void Add(object? value, int priority, Entity? owner = null)
        {
            if (value == null) return;
            if (Seen.Count >= 200000)
            {
                if (!limitLogged)
                {
                    Main.ModEntry.Logger.Log("[AREA-WARM] Referenzgrenze erreicht; weitere Referenzen übersprungen.");
                    limitLogged = true;
                }
                return;
            }
            if (Seen.Add((value, priority, owner)))
            {
                Nodes[priority - 1].Enqueue(new Node { Value = value, Priority = priority, Owner = owner });
                finishedLogged = false;
            }
        }

        private static int DistancePriority(Entity entity, int nearby, int distant)
        {
            try
            {
                var player = Game.Instance?.Player?.MainCharacterEntity;
                return player != null && (player.Position - entity.Position).sqrMagnitude <= 400f ? nearby : distant;
            }
            catch { return distant; }
        }

        private static void InspectEntity(Entity entity, bool track = true)
        {
            if (track && (entity is MapObjectEntity || entity is AbstractUnitEntity))
                Proximity.Add((entity, DistancePriority(entity, entity is MapObjectEntity ? 2 : 3, 4)));
            if (entity is MapObjectEntity map)
            {
                int p = DistancePriority(entity, 2, 4);
                if (map.View is ScriptZone zone && zone.Blueprint != null)
                {
                    Add(zone.Blueprint.EnterActions, p, entity);
                    Add(zone.Blueprint.ExitActions, 4, entity);
                }
                foreach (var part in map.Interactions)
                {
                    if (part is InteractionDialogPart dialog) Add(dialog.Settings?.Dialog, p, entity);
                    else if (part is InteractionActionPart action) Add(action.Settings?.Actions?.Get(), p);
                    else if (part is InteractionBarkPart bark) Add(bark.Settings, p, entity);
                    else if (part is InteractionSkillCheckPart check)
                    {
                        Add(check.Settings?.CheckPassedActions?.Get(), p, entity);
                        Add(check.Settings?.CheckFailedActions?.Get(), p, entity);
                    }
                }
            }
            if (entity is AbstractUnitEntity unit)
            {
                int p = DistancePriority(entity, 3, 4);
                foreach (var part in unit.Parts.GetAll<UnitPartInteractions>())
                    foreach (var interaction in part.Interactions)
                    {
                        if (interaction is DialogOnClick dialog)
                        { Add(dialog.Dialog, p, entity); Add(dialog.NoDialogActions, p, entity); }
                        else if (interaction is SpawnerInteractionPart.Wrapper wrapper)
                            Add(wrapper.Source, p, entity);
                    }
                foreach (var part in unit.Parts.GetAll<SpawnerCustomCutscene.Part>())
                    Add(part.Source?.Cutscene?.Get(), 1);
                foreach (var part in unit.Parts.GetAll<SpawnerAdditionalActions.Part>())
                {
                    var source = part.Source;
                    Add(source?.SpawnActions?.Get(), 4, entity);
                    if (source?.ActionHolders != null)
                        foreach (var r in source.ActionHolders) Add(r?.Get(), 4, entity);
                }
            }
        }

        private static void Selection(CueSelection? selection, int p, Entity? owner)
        {
            if (selection?.Cues == null) return;
            foreach (var reference in selection.Cues) Add(reference?.Get(), p, owner);
        }

        private static void Speech(string? text, string? speaker, string? id, string gender,
            SpeechCategory category, int priority, bool narrator = false, bool annotate = true)
        {
            if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(speaker)) return;
            if (TtsSettings.EffectiveVolume(category) <= 0 ||
                (category == SpeechCategory.Cutscene && !TtsSettings.Cutscenes) ||
                (category == SpeechCategory.Ambient && TtsSettings.AmbientSpeechFrequency == 0)) return;
            var segments = TextProcessor.Process(text!, speaker!, narrator, false);
            foreach (var s in segments)
            {
                s.Category = category;
                if (s.Speaker != "Erzaehler") { s.CharacterId = id ?? "NAME:" + speaker; s.Gender = gender; }
            }
            if (annotate && (category == SpeechCategory.Dialogue || category == SpeechCategory.Cutscene))
                NativeDialogueEmotion119.Annotate(segments, "", false);
            var textKey=(text!,speaker!,id??"NAME:"+speaker,category);
            if(!Texts.TryGetValue(textKey,out var textJobs)) Texts.Add(textKey,textJobs=new HashSet<Job>());
            foreach (var s in DeferredDialogCue119.SplitLongSegments(segments))
            {
                var key = (s.Text, s.Speaker, s.CharacterId, category,
                    (s.EmotionHint ?? "") + "|" + string.Join("|", s.EmotionCandidates));
                if (Requested.TryGetValue(key, out var previous))
                {
                    textJobs.Add(previous);
                    if (priority < previous.Priority)
                    {
                        previous.Priority = priority;
                        if (!previous.Running && !previous.Finished) Jobs[priority - 1].Enqueue(previous);
                    }
                    continue;
                }
                if (Requested.Count >= 200000) break;
                var job = new Job { Segment = s, Priority = priority };
                Requested.Add(key, job);
                textJobs.Add(job);
                Jobs[priority - 1].Enqueue(job);
                finishedLogged = false;
            }
        }

        private static void ReadBarks(object settings, FieldInfo? single, FieldInfo? random,
            FieldInfo? useRandom, Entity? owner, int priority)
        {
            if (useRandom?.GetValue(settings) is bool many && many)
            {
                if (random?.GetValue(settings) is Kingmaker.Localization.SharedStringAsset[] entries)
                    foreach (var entry in entries) UnitBark(entry?.String.Text, owner, priority);
            }
            else if (single?.GetValue(settings) is Kingmaker.Localization.SharedStringAsset entry)
                UnitBark(entry.String.Text, owner, priority);
        }

        private static void UnitBark(string? text, Entity? owner, int p)
        {
            if (owner == null) return;
            if (owner is MapObjectEntity)
            {
                Speech(text, "Erzaehler", null, "unknown", SpeechCategory.Dialogue, p, narrator: true);
                return;
            }
            var name = owner is AbstractUnitEntity unit ? unit.Name :
                owner is MapObjectEntity map ? map.Name : null;
            if (string.IsNullOrEmpty(name)) return;
            var bp = (owner as AbstractUnitEntity)?.Blueprint;
            string gender = bp?.Gender.ToString() == "Male" ? "male" : bp?.Gender.ToString() == "Female" ? "female" : "unknown";
            string id = string.IsNullOrEmpty(bp?.AssetGuid) ? "NAME:" + name : "BP:" + bp!.AssetGuid;
            Speech(text, name, id, gender, SpeechCategory.Ambient, p);
        }

        private static void Inspect(Node node)
        {
            int p = node.Priority;
            Entity? owner = node.Owner;
            switch (node.Value)
            {
                case Gate gate:
                    foreach (var track in gate.Tracks)
                    {
                        if (track == null) continue;
                        try { foreach (var command in track.Commands) Add(command, 1); }
                        catch (Exception) { failed++; }
                        try { Add(track.EndGate, 1); } catch (Exception) { failed++; }
                    }
                    break;
                case CommandStartDialog start:
                    Add(start.Dialog, 1); break;
                case CommandAction action:
                    Add(action.Action, 1); break;
                case CommandBarkEntity bark when bark.IsSubText:
                    var name = (BarkName?.GetValue(bark) as Kingmaker.Localization.LocalizedString)?.Text;
                    if (!string.IsNullOrWhiteSpace(name))
                        Speech(bark.SharedText != null ? bark.SharedText.String.Text : bark.Text, name, null,
                            "unknown", SpeechCategory.Cutscene, 1, annotate: false);
                    break;
                case CommandBarkUnit bark when bark.IsSubText:
                    var unitName = (UnitBarkName?.GetValue(bark) as Kingmaker.Localization.LocalizedString)?.Text;
                    if (!string.IsNullOrWhiteSpace(unitName))
                        Speech(bark.SharedText != null ? bark.SharedText.String.Text : bark.Text, unitName, null,
                            "unknown", SpeechCategory.Cutscene, 1, annotate: false);
                    break;
                case BlueprintDialog dialog:
                    Selection(dialog.FirstCue, p, owner); break;
                case BlueprintCueSequence sequence:
                    if (sequence.Cues != null) foreach (var r in sequence.Cues) Add(r?.Get(), p, owner);
                    break;
                case BlueprintCheck check:
                    Add(check.Success, p, owner); Add(check.Fail, p, owner);
                    Add(check.OnCheckSuccessActions, p, owner); Add(check.OnCheckFailActions, p, owner);
                    break;
                case BlueprintCue cue:
                    var unitOwner = owner as AbstractUnitEntity;
                    var bp = cue.Speaker?.SpeakerPortrait ?? cue.Speaker?.Blueprint ?? unitOwner?.Blueprint;
                    bool narrator = cue.IsNarratorText || WorldNarration119.IsWorldCue(owner is MapObjectEntity, cue);
                    string? speaker = narrator ? "Erzaehler" : cue.Speaker?.NoSpeaker == true ? null :
                        cue.Speaker?.SpeakerPortrait?.CharacterName ?? unitOwner?.CharacterName ?? bp?.CharacterName;
                    if (speaker != null)
                    {
                        string gender = bp?.Gender.ToString() == "Male" ? "male" : bp?.Gender.ToString() == "Female" ? "female" : "unknown";
                        string? id = string.IsNullOrEmpty(bp?.AssetGuid) ? null : "BP:" + bp!.AssetGuid;
                        Speech(cue.DisplayText, speaker, id, gender,
                            p == 1 ? SpeechCategory.Cutscene : SpeechCategory.Dialogue, p, narrator);
                    }
                    Selection(cue.Continue, p, owner);
                    if (cue.Answers != null) foreach (var r in cue.Answers) Add(r?.Get(), p, owner);
                    Add(cue.OnShow, p, owner); Add(cue.OnStop, p, owner);
                    break;
                case BlueprintAnswer answer:
                    Selection(answer.NextCue, p, owner); Add(answer.OnSelect, p, owner); break;
                case BlueprintAnswersList answers:
                    if (answers.Answers != null) foreach (var r in answers.Answers) Add(r?.Get(), p, owner);
                    break;
                case ActionList list:
                    if (list.Actions != null) foreach (var a in list.Actions) Add(a, p, owner);
                    break;
                case ActionsHolder holder:
                    Add(holder.Actions, p, owner); break;
                case PlayCutscene play:
                    Add(play.Cutscene, 1); break;
                case StartDialog start:
                    Add(start.Dialogue, p, owner); break;
                case Conditional conditional:
                    Add(conditional.IfTrue, p, owner); Add(conditional.IfFalse, p, owner); break;
                case SpawnerInteractionDialog dialog:
                    Add(dialog.Dialog, p, owner); break;
                case SpawnerInteractionActions actions:
                    Add(actions.Actions?.Get(), p, owner);
                    if (actions.ActionHolders != null) foreach (var r in actions.ActionHolders) Add(r?.Get(), p, owner);
                    break;
                case SpawnerInteractionBark bark when !bark.ShowOnUser:
                    ReadBarks(bark, UnitBarkText, UnitRandom, UnitUseRandom, owner,
                        bark.TriggerOnApproach ? 5 : p);
                    break;
                case InteractionBarkSettings settings:
                    // Contextual speakers are resolved only by the game when used.
                    if (!settings.ShowOnUser && settings.TargetUnit == null && settings.TargetMapObject == null)
                        ReadBarks(settings, MapBark, MapRandom, MapUseRandom, owner, p);
                    Add(settings.BarkActions?.Get(), p, owner);
                    break;
            }
        }

        internal static void EnqueueCutscene(Cutscene? cutscene)
        {
            if (!started || cutscene == null) return;
            if (activeJob != null && activeJob.Priority > 1) YieldToSpeech();
            Add(cutscene, 1);
        }

        internal static void Update()
        {
            if (!armed) return;
            try
            {
                var loading = LoadingProcess.Instance;
                bool waitingForEntry = loading != null && loading.IsLoadingScreenShown && (bool)loading.IsAwaitingUserInput;
                if (loading == null || (loading.IsLoadingInProcess && !waitingForEntry) ||
                    Game.Instance == null || Game.Instance.IsUnloading || Game.Instance.LoadedAreaState == null) return;
                if (!started)
                {
                    if (DateTime.UtcNow < earliest) return;
                    started = true; entities = AreaEntities().GetEnumerator();
                    Main.ModEntry.Logger.Log("[AREA-WARM] Vorbereitung nach Gebietswechsel gestartet.");
                }
                var clock = Stopwatch.StartNew();
                while (clock.ElapsedMilliseconds < 2)
                {
                    if (!scanDone && entities != null)
                    {
                        if (entities.MoveNext())
                        {
                            try { InspectEntity(entities.Current); } catch (Exception) { failed++; }
                            continue;
                        }
                        entities.Dispose(); entities = null; scanDone = true;
                        Main.ModEntry.Logger.Log("[AREA-WARM] Gebietsreferenzen erfasst.");
                    }
                    if (scanDone && Proximity.Count > 0 && DateTime.UtcNow >= nextProximity &&
                        proximityIndex < Proximity.Count)
                    {
                        var item = Proximity[proximityIndex];
                        var entity = item.Entity;
                        if (!entity.IsDisposed && entity.IsInGame)
                        {
                            int p = DistancePriority(entity, entity is MapObjectEntity ? 2 : 3, 4);
                            if (p != item.Priority)
                            {
                                Proximity[proximityIndex] = (entity, p);
                                if (p < item.Priority) InspectEntity(entity, false);
                            }
                        }
                        proximityIndex++;
                        if (proximityIndex == Proximity.Count)
                        {
                            proximityIndex = 0;
                            nextProximity = DateTime.UtcNow.AddSeconds(3);
                        }
                        continue;
                    }
                    var q = Nodes.FirstOrDefault(x => x.Count > 0);
                    if (q == null) break;
                    var node = q.Dequeue();
                    try { Inspect(node); } catch (Exception) { failed++; }
                }
                if (activeTask != null)
                {
                    if (!activeTask.IsCompleted) return;
                    bool retry = activeCancellation?.IsCancellationRequested == true || activeTask.IsCanceled;
                    if (!retry)
                    {
                        if (activeTask.Status == TaskStatus.RanToCompletion && activeTask.Result.Audio?.Length > 0)
                        {
                            completed++;
                            if(activeJob!=null) activeJob.CacheResident=activeTask.Result.CacheResident;
                        }
                        else { failed++; renderFailed++; }
                    }
                    if (activeJob != null) { activeJob.Running = false; activeJob.Finished = !retry; }
                    ReleaseActive(retry);
                    if (retry) resumeAfter = DateTime.UtcNow.AddSeconds(2);
                }
                if (DateTime.UtcNow >= nextReport)
                {
                    Main.ModEntry.Logger.Log("[AREA-WARM] Fertig=" + completed + " Fehler/Übersprungen=" + failed +
                        " Wartend=" + Jobs.Sum(q => q.Count) + " Suche=" + (scanDone ? "erfasst" : "läuft"));
                    nextReport = DateTime.UtcNow.AddSeconds(30);
                }
                if (DateTime.UtcNow < resumeAfter || DialogSpeechGuard119.IsOpen ||
                    TtsPlayback.HasPrioritySpeech || BarkAudio.HasPrioritySpeech) return;
                if (scanDone && !Nodes.Any(q => q.Count > 0) && !Jobs.Any(q => q.Count > 0))
                {
                    capacityLogged = false;
                    if (!finishedLogged)
                    {
                        Main.ModEntry.Logger.Log("[AREA-WARM] Vorbereitungswarteschlange abgearbeitet. Fertig=" +
                            completed + " Fehler/Übersprungen=" + failed);
                        finishedLogged = true;
                        finishedAt = DateTime.UtcNow;
                    }
                    return;
                }
                if (Main.Service.AudioCacheLimit <= 0 ||
                    Main.Service.AudioCacheUsed >= Main.Service.AudioCacheLimit * 0.9)
                {
                    if (!capacityLogged) Main.ModEntry.Logger.Log("[AREA-WARM] Cachegrenze erreicht; Vorbereitung pausiert.");
                    capacityLogged = true; return;
                }
                capacityLogged = false;
                // Discover referenced cutscenes even when they are nested in world actions.
                if (!scanDone || Nodes.Any(x => x.Count > 0)) return;
                for (int i = 0; i < Jobs.Length; i++)
                {
                    if (Jobs[i].Count == 0) continue;
                    var job = Jobs[i].Dequeue();
                    if (job.Priority != i + 1 || job.Finished || job.Running) continue;
                    lock (CancellationGate) activeCancellation = new CancellationTokenSource();
                    job.Running = true;
                    activeJob = job;
                    activeTask = Main.Service.WarmDialogueAsync(job.Segment,
                        TtsSettings.EffectiveSpeed(job.Segment.Category), activeCancellation.Token);
                    return;
                }
            }
            catch (Exception ex)
            {
                Main.ModEntry.Logger.Log("[AREA-WARM-ERROR] " + ex.GetType().Name + ": " + ex.Message);
                Stop();
            }
        }
    }

    [HarmonyPatch(typeof(Game), "OnAreaLoadGameModeSet")]
    internal static class AreaWarmStartPatch119
    {
        private static void Postfix() => AreaSpeechWarmup119.BeginAfterLoad();
    }

    [HarmonyPatch(typeof(Game), "AreaLoadingComplete")]
    internal static class AreaWarmLoadingCompletePatch119
    {
        private static void Postfix(ref IEnumerator<object> __result) => __result = AfterLoading(__result);
        private static IEnumerator<object> AfterLoading(IEnumerator<object> original)
        {
            try { while (original.MoveNext()) yield return original.Current; }
            finally { original.Dispose(); }
            AreaSpeechWarmup119.BeginAfterLoad();
        }
    }

    [HarmonyPatch]
    internal static class AreaWarmCutscenePatch119
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
            typeof(CutscenePlayerView).GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.Name == nameof(CutscenePlayerView.Play) &&
                    m.GetParameters().Length > 0 && m.GetParameters()[0].ParameterType == typeof(Cutscene));
        private static void Prefix(Cutscene cutscene) => AreaSpeechWarmup119.EnqueueCutscene(cutscene);
    }
}
#pragma warning restore CS0612
