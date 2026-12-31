using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace RogueTraderGermanTTS {
 // Game-independent, offline analysis component. One serial worker owns an instance.
 internal sealed class NativeLinguisticEngine119 : IDisposable {
  internal sealed class Decision {
   internal readonly IReadOnlyList<NativeDynamicPronunciation.Candidate> Candidates;
   internal readonly IReadOnlyList<(int Start,int Length,int Milliseconds)> Prosody;
   internal readonly string Status;
   internal readonly IReadOnlyList<NativeEvidenceIndex119.Match> Evidence;
   internal readonly string EvidenceStatus;
   internal readonly bool CanApply;
   internal Decision(IReadOnlyList<NativeDynamicPronunciation.Candidate> candidates,
      IReadOnlyList<(int Start,int Length,int Milliseconds)> prosody,string status,bool canApply,IReadOnlyList<NativeEvidenceIndex119.Match>? evidence=null,string evidenceStatus="not_requested"){
    Candidates=candidates;Prosody=prosody;Status=status;CanApply=canApply;Evidence=evidence??Array.Empty<NativeEvidenceIndex119.Match>();EvidenceStatus=evidenceStatus;
   }
   internal static Decision Original(string reason)=>new Decision(Array.Empty<NativeDynamicPronunciation.Candidate>(),Array.Empty<(int,int,int)>(),reason,false);
  }

  readonly string root;
  readonly NativeHistory119 history=new NativeHistory119();
  readonly NativePerformance119 performance=new NativePerformance119();
  readonly Stopwatch clock=Stopwatch.StartNew();
  Dictionary<string,string>? hashes;
  NativeFormIndex119? index;
  NativeUDPipe119? primary,secondary;
  NativeDwds68? morphology;
  NativeGrammarIndex119? grammar;
  NativeFlexion705? rest;
  NativeSemantic119? semantic;
  NativeEvidenceIndex119? supplemental;
  bool supplementalFailed;
  IReadOnlyDictionary<long,string>? genders;
  bool failed,extendedFailed,grammarFailed,morphFailed,restFailed,semanticFailed,disposed;
  internal NativeLinguisticEngine119(string root){this.root=Path.GetFullPath(root);}
  void Verify(params string[] names){
   if(hashes==null||!NativeSafety119.VerifyRequired(root,hashes,names))throw new InvalidDataException("119 integrity: "+string.Join(",",names));
  }
  int Pending(Func<int> pending)=>pending();
  bool Low(Func<bool> low)=>low();
  internal bool CanApply(int requestedMode,Func<int> pending,Func<bool> low,bool enabled){
   if(disposed||failed||requestedMode<0||requestedMode>4)return false;
   int ceiling=requestedMode==0?3:4-requestedMode;
   return NativeSafety119.CanApply(Math.Min(ceiling,performance.Level),Pending(pending),Low(low),enabled);
  }
  const int SoftBudgetMs=180;
  bool Budget(Stopwatch timer,Func<int> pending,Func<bool> low)
   =>timer.ElapsedMilliseconds<SoftBudgetMs&&Pending(pending)>=0&&Pending(pending)<8&&!Low(low);
  static bool Eligible(string text)=>text.Length>0&&text.Length<=2048&&text.IndexOf('\0')<0&&
   text.IndexOf('<')<0&&text.IndexOf('>')<0&&text.IndexOf('{')<0&&text.IndexOf('}')<0&&
   !text.Contains("[[")&&!text.Contains("]]");

  void InitializeForms(){
   if(index!=null)return;
   var manifest=new Dictionary<string,string>(StringComparer.Ordinal);
   foreach(var line in File.ReadAllLines(Path.Combine(root,"SHA256.txt"))){
    var parts=line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
    if(parts.Length!=2||parts[1]!=Path.GetFileName(parts[1])||parts[0].Length!=64)throw new InvalidDataException("119 manifest");
    manifest.Add(parts[1],parts[0]);
   }
   hashes=manifest;Verify("forms.idx","forms.data");
   index=new NativeFormIndex119(Path.Combine(root,"forms"));
  }
  // Automatic startup preparation outside timed dialogue, on the existing worker.
  internal string Prepare(Func<int> pending,Func<bool> low,Action<string> log,CancellationToken token,Func<bool> yieldRequested){
   if(disposed)throw new ObjectDisposedException(nameof(NativeLinguisticEngine119));
   var elapsed=Stopwatch.StartNew();
   void Check(){token.ThrowIfCancellationRequested();if(yieldRequested())throw new NativePreparationDeferred119();if(Pending(pending)>=8||Pending(pending)<0||Low(low))throw new InvalidOperationException("RAM/Queue guard during preparation");}
   void Step(string name,Action action){Check();var t=Stopwatch.StartNew();try{action();}catch(Exception ex){log("PREP_FAIL "+name+" "+ex.GetType().Name+" "+ex.Message);throw;}log("PREP_OK "+name+" ms="+t.ElapsedMilliseconds);}
   Step("native_dll_sha256",()=>{
    string dir=Path.Combine(Path.GetDirectoryName(root)!,"Native");
    var expected=new Dictionary<string,string>{
     {"dwds119.dll","0bdaf71a8dc72b0cb3791d53883f3c4a38103430bfe2d5602372d3b9f06effdc"},
     {"udpipe119.dll","ddbd44ca231e4175e36755197f3088302bc8c288c8badd0dd09c5cd5cb7ee669"}
    };
    if(!NativeSafety119.Verify(dir,expected))throw new InvalidDataException("Windows native DLL SHA256");
   });
   Step("forms",InitializeForms);
   Step("HDT",()=>{if(primary==null){Verify("model.udpipe");primary=new NativeUDPipe119(Path.Combine(root,"model.udpipe"));}});
   Step("GSD",()=>{if(secondary==null){Verify("model-gsd.udpipe");secondary=new NativeUDPipe119(Path.Combine(root,"model-gsd.udpipe"));}});
   Step("DWDS",()=>{if(morphology==null){Verify("lemma.ca");morphology=new NativeDwds68(Path.Combine(root,"lemma.ca"));}});
   Step("gender",()=>{if(genders==null){Verify("gender.jsonl");genders=NativeGrammar119.LoadGender(Path.Combine(root,"gender.jsonl"));}});
   Step("grammar",()=>{grammar??=new NativeGrammarIndex119(root,hashes!);});
   Step("rest",()=>{if(rest==null){Verify("restbelege.jsonl");rest=new NativeFlexion705(Path.Combine(root,"restbelege.jsonl"));}});
   Step("supplemental",()=>{supplemental??=new NativeEvidenceIndex119(root,hashes!);});
   Step("context",()=>{if(semantic==null){Verify("context.jsonl","relations.jsonl");semantic=new NativeSemantic119(Path.Combine(root,"context.jsonl"),Path.Combine(root,"relations.jsonl"),index!,token);}});
   // Eagerly initialize bounded rule-table chunks during explicit preparation, not in a live dialogue.
   Step("managed_rule_tables",()=>{
    foreach(var type in new[]{typeof(NativePosTransitions52),typeof(NativePosTransitions53),typeof(NativePosTransitions54),typeof(NativePosTransitions55),typeof(NativePosTransitions56),typeof(NativePosTransitions119),typeof(NativeSpecial64),typeof(NativeNonstandalone63),typeof(NativePosDiscrepancy119),typeof(NativeValency703),typeof(NativeRest65),typeof(NativeRest66)}){
     Check();System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(type.TypeHandle);
    }
   });
   Step("native_probe",()=>{
    const string t="Die Bücher liegen auf dem Tisch.";
    if(NativeDependency119.Read(t,primary!.Analyze(t)).Count!=7||NativeDependency119.Read(t,secondary!.Analyze(t)).Count!=7||
       morphology!.Analyze("Bücher").Length==0)throw new InvalidDataException("Native bridge or alignment probe");
   });
   Check();
   failed=extendedFailed=grammarFailed=morphFailed=restFailed=semanticFailed=supplementalFailed=false;
   history.BeginScope("");performance.Reset();
   // Warm the actual managed decision/JIT and on-demand lookup paths on the same worker.
   // The usual 250 ms budget still applies to every invocation; this is intentionally
   // preflight, not a bypass for speech or permission to apply a candidate.
   const string warmText="Die Bücher liegen auf dem Tisch.";
   var warmTimer=Stopwatch.StartNew();
   var preflight=NativeExtended119.Analyze(warmText,NativeStartup119.NarratorModel,primary!.Analyze(warmText),index!,genders,token,grammar,secondary!.Analyze(warmText),morphology,rest);
   log("PREP_MANAGED_WARM ms="+warmTimer.ElapsedMilliseconds+" candidates="+preflight.Count);
   warmTimer.Restart();
   var warm=Analyze(warmText,NativeStartup119.NarratorModel,"119-preflight",0,pending,low,true,token);
   log("PREP_WARMUP ms="+warmTimer.ElapsedMilliseconds+" status="+warm.Status+" candidates="+warm.Candidates.Count+" evidence="+warm.EvidenceStatus);
   if(warm.Status=="analysis_failure_original"||extendedFailed||supplementalFailed)
    throw new InvalidDataException("Managed preflight did not exercise the integrated path: "+warm.Status);
   history.BeginScope("");performance.Reset();
   Check();
   return "Bereit; Initialisierung "+elapsed.ElapsedMilliseconds+" ms";
  }
  internal int Level=>performance.Level;

  internal Decision Analyze(string text,string model,string scope,int requestedMode,Func<int> pending,Func<bool> low,
      bool enabled,CancellationToken token,bool speculative=false){
   // Background guesses must never change the dialogue's contextual history.
   var history=speculative?new NativeHistory119():this.history;
   token.ThrowIfCancellationRequested();
   if(disposed)throw new ObjectDisposedException(nameof(NativeLinguisticEngine119));
   if(!enabled||failed||requestedMode<0||requestedMode>4||requestedMode==4){history.BeginScope("");return Decision.Original("disabled_or_unavailable");}
   if(!speculative){
    if(Pending(pending)==0&&!Low(low))performance.Idle(clock.Elapsed.TotalSeconds);
    else performance.Observe(0,Pending(pending),Low(low),clock.Elapsed.TotalSeconds);
   }
   if(!CanApply(requestedMode,pending,low,enabled)){history.BeginScope("");return Decision.Original("performance_guard");}
   if(!Eligible(text)){history.BeginScope("");return Decision.Original("unsupported_alignment");}
   int level=Math.Min(requestedMode==0?3:4-requestedMode,performance.Level);
   var timer=Stopwatch.StartNew();
   try {
    InitializeForms();
    IReadOnlyList<NativeDynamicPronunciation.Candidate> candidates;
    bool complete=false;
    string status="minimal";
    if(history.TryReuse(scope,text,model,level,out var reused)){
     candidates=reused; complete=true;status="cache";
    } else if(level>=2&&!extendedFailed){
     if(text.Length>512){candidates=NativeRuntime119.Minimal(text,model,index!,token);status="minimal_length_guard";}
     else {
     using var deadline=CancellationTokenSource.CreateLinkedTokenSource(token);
     deadline.CancelAfter(Math.Max(1,SoftBudgetMs-(int)timer.ElapsedMilliseconds));
     var analysisToken=deadline.Token;
     void CheckDeadline(){token.ThrowIfCancellationRequested();if(!Budget(timer,pending,low))deadline.Cancel();analysisToken.ThrowIfCancellationRequested();}
     try {
      if(primary==null){Verify("model.udpipe");primary=new NativeUDPipe119(Path.Combine(root,"model.udpipe"));}
      if(level==3&&genders==null){Verify("gender.jsonl");genders=NativeGrammar119.LoadGender(Path.Combine(root,"gender.jsonl"));}
      if(level==3&&grammar==null&&!grammarFailed&&Budget(timer,pending,low)){
       try{grammar=new NativeGrammarIndex119(root,hashes!);}catch(OperationCanceledException){throw;}catch(Exception){grammarFailed=true;}
      }
      CheckDeadline();
      string first=primary.Analyze(text);
      CheckDeadline();
      string? second=null;
      if(level==3&&!morphFailed&&Budget(timer,pending,low)){
       try{
        token.ThrowIfCancellationRequested();
        if(secondary==null||morphology==null){
         Verify("model-gsd.udpipe","lemma.ca");
         secondary=new NativeUDPipe119(Path.Combine(root,"model-gsd.udpipe"));
         morphology=new NativeDwds68(Path.Combine(root,"lemma.ca"));
        }
        CheckDeadline();second=secondary.Analyze(text);CheckDeadline();
        if(!Budget(timer,pending,low)||second!=null&&NativeDependency119.Read(text,second).Count==0)second=null;
       }catch(OperationCanceledException){throw;}catch(Exception){morphFailed=true;secondary?.Dispose();secondary=null;morphology?.Dispose();morphology=null;}
      }
      if(second!=null&&rest==null&&!restFailed&&Budget(timer,pending,low)){
       try{Verify("restbelege.jsonl");rest=new NativeFlexion705(Path.Combine(root,"restbelege.jsonl"));}
       catch(OperationCanceledException){throw;}catch(Exception){restFailed=true;}
      }
      if(!Budget(timer,pending,low))second=null;
      CheckDeadline();
      candidates=NativeExtended119.Analyze(text,model,first,index!,level==3?genders:null,analysisToken,level==3?grammar:null,second,morphology,rest);
      CheckDeadline();
      complete=level==2||second!=null&&grammar!=null&&rest!=null;
      status=complete?"extended":"extended_partial";
     }catch(OperationCanceledException) when(!token.IsCancellationRequested){
      // Soft deadline: keep the previously proven minimal path if time/RAM allow.
      if(!speculative)performance.ThrottleExtended(clock.Elapsed.TotalSeconds);
      candidates=NativeRuntime119.Minimal(text,model,index!,token);status="minimal_deadline";
     }catch(OperationCanceledException){throw;}catch(Exception){
      extendedFailed=true;primary?.Dispose();primary=null;genders=null;
      history.BeginScope("");candidates=NativeRuntime119.Minimal(text,model,index!,token);status="extended_failure_minimal";
     }
     }
    } else {
     candidates=NativeRuntime119.Minimal(text,model,index!,token);
     complete=level==1&&!extendedFailed;
    }
    // Only the context-independent, fully completed analysis is cached.
    if(complete&&Budget(timer,pending,low))history.Remember(scope,text,model,level,candidates);
    if(level>=2&&complete&&!extendedFailed&&!semanticFailed&&Budget(timer,pending,low)){
     var evidence=history.RelevantEvidence(scope,text,model,level);
     if(evidence.Length>0){
      try{
       if(semantic==null){Verify("context.jsonl","relations.jsonl");semantic=new NativeSemantic119(Path.Combine(root,"context.jsonl"),Path.Combine(root,"relations.jsonl"),index!,token);}
       using var contextDeadline=CancellationTokenSource.CreateLinkedTokenSource(token);
       contextDeadline.CancelAfter(Math.Max(1,SoftBudgetMs-(int)timer.ElapsedMilliseconds));
       var contextToken=contextDeadline.Token;
       var combined=new List<NativeDynamicPronunciation.Candidate>(candidates);
       var previous=history.Relevant(text);
       foreach(var word in NativeSentence119.AnalyzeBounded(text,index!,contextToken)){
        token.ThrowIfCancellationRequested();if(!Budget(timer,pending,low))break;
        // Don't skip the contextual path just because a different hypothesis exists.
        var hypothesis=NativeContextDecision119.ContextHypothesis(word,NativeGrammar119.Read(word,level==3?genders:null),evidence,model,text,previous,semantic,contextToken);
        if(hypothesis!=null)combined.Add(hypothesis);
       }
       candidates=combined;
      }catch(OperationCanceledException) when(!token.IsCancellationRequested){/* Advisory context timed out. */}catch(OperationCanceledException){throw;}catch(Exception){semanticFailed=true;semantic=null;}
     }
    }
    token.ThrowIfCancellationRequested();
    var proposals=NativeArbitration709.Resolve(candidates,token);
    var prosody=NativeProsody119.Plan(text);
    IReadOnlyList<NativeEvidenceIndex119.Match> sourceEvidence=Array.Empty<NativeEvidenceIndex119.Match>();
    string evidenceStatus="not_requested";
    if(level==3&&complete&&!extendedFailed&&!supplementalFailed&&Budget(timer,pending,low)){
     try{
      supplemental??=new NativeEvidenceIndex119(root,hashes!);
      if(Budget(timer,pending,low)){
       using var evidenceDeadline=CancellationTokenSource.CreateLinkedTokenSource(token);
       evidenceDeadline.CancelAfter(Math.Max(1,SoftBudgetMs-(int)timer.ElapsedMilliseconds));
       sourceEvidence=supplemental.Collect(text,NativeSentence119.AnalyzeBounded(text,index!,evidenceDeadline.Token),()=>Budget(timer,pending,low),evidenceDeadline.Token);
       evidenceStatus=Budget(timer,pending,low)?"bounded_lookup":"budget_limited";
      }else evidenceStatus="budget_limited";
     }catch(OperationCanceledException) when(!token.IsCancellationRequested){evidenceStatus="budget_limited";}catch(OperationCanceledException){throw;}catch(Exception){supplementalFailed=true;supplemental?.Dispose();supplemental=null;evidenceStatus="unavailable";}
    }else if(level==3)evidenceStatus=supplementalFailed?"unavailable":"budget_or_fallback";
    // Supplemental records are deliberately separate from Candidate.Approved. No automatic promotion.
    token.ThrowIfCancellationRequested();
    if(!speculative)performance.Observe(timer.Elapsed.TotalMilliseconds,Pending(pending),Low(low),clock.Elapsed.TotalSeconds);
    bool apply=CanApply(requestedMode,pending,low,enabled);
    if(apply)history.Add(scope,text);else history.BeginScope("");
    return new Decision(proposals,prosody,apply?status:"performance_guard_after_analysis",apply,sourceEvidence,evidenceStatus);
   }catch(OperationCanceledException){history.BeginScope("");throw;}
    catch(Exception){failed=true;history.BeginScope("");return Decision.Original("analysis_failure_original");}
  }
  internal void ObserveSegment(Func<int> pending,Func<bool> low){
   NativeSafety119.CheckSegmentMemory(true,low,()=>performance.Observe(0,Pending(pending),true,clock.Elapsed.TotalSeconds));
  }
  public void Dispose(){if(disposed)return;disposed=true;history.BeginScope("");supplemental?.Dispose();secondary?.Dispose();morphology?.Dispose();primary?.Dispose();}
 }
}
