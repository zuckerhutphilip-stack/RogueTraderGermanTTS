using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Globalization;
namespace RogueTraderGermanTTS {
 internal sealed class NativePreparationDeferred119 : Exception { }
 // One owner per service, no UI-dependent completion, no second synthesis worker.
 internal sealed class NativeStartup119 : IDisposable {
  internal const string NarratorModel="de_DE-thorsten-high.onnx";
  internal sealed class Snapshot {
   internal readonly int Mode,Generation;
   internal Snapshot(int mode,int generation){Mode=mode;Generation=generation;}
  }
  enum Outcome { Ready, Deferred, Failed }
  readonly object gate=new object();
  readonly NativeSynthesisQueue queue;
  readonly Func<Func<bool>,CancellationToken,string> prepare;
  readonly Action<string> log;
  readonly CancellationTokenSource lifetime=new CancellationTokenSource();
  int mode=4,generation;
  bool ready,preparing,failed,stopped;
  string message="Sprachverarbeitung aus.";
  internal NativeStartup119(NativeSynthesisQueue queue,Func<Func<bool>,CancellationToken,string> prepare,Action<string> log){
   this.queue=queue;this.prepare=prepare;this.log=log;
  }
  internal string Status {get{lock(gate)return mode==4?"Sprachverarbeitung aus.":message;}}
  internal bool Failed {get{lock(gate)return failed&&!stopped;}}
  internal bool Ready {get{lock(gate)return ready&&!stopped;}}
  internal Snapshot Capture(){lock(gate)return new Snapshot(mode,generation);}
  internal bool MayUse(Snapshot s){lock(gate)return !stopped&&ready&&mode!=4&&s.Mode==mode&&s.Generation==generation;}
  internal bool MayProsody(Snapshot s,string model)=>MayUse(s)&&ApprovedProsodyModel(model);
  internal static bool ApprovedProsodyModel(string model)=>model==NarratorModel||model=="de_DE-mls-medium.onnx"||model=="de_DE-karlsson-low.onnx"||model=="de_DE-ramona-low.onnx"||model=="de_DE-eva_k-x_low.onnx";
  internal void Configure(int requested){
   lock(gate){
    if(stopped)return;
    int next=Math.Max(0,Math.Min(4,requested));
    if(next!=mode){mode=next;generation++;}
    if(mode!=4&&!ready&&!preparing&&!failed)message="Sprachverarbeitung wird vorbereitet.";
   }
   Schedule();
  }
  internal void MarkRuntimeFailure(){
   lock(gate){
    if(stopped||!ready)return;
    ready=false;failed=true;generation++;
    message="Linguistik nicht verfügbar – bisherige Sprachausgabe aktiv.";
   }
   Log("ANALYSIS_FALLBACK runtime failure");
  }
  internal void Retry(){
   lock(gate){if(stopped||mode==4||ready||preparing)return;failed=false;message="Sprachverarbeitung wird vorbereitet.";}
   Schedule();
  }
  bool YieldRequested(){lock(gate)return stopped||mode==4||queue.Pending>0;}
  void Log(string value){try{log(value);}catch{}}
  internal void Schedule(){
   CancellationToken token;
   lock(gate){
    if(stopped||mode==4||ready||preparing||failed)return;
    preparing=true;message="Sprachverarbeitung wird vorbereitet.";token=lifetime.Token;
   }
   Task<Outcome> task;
   try{
    task=queue.Enqueue(()=>{
     try{
      if(YieldRequested())return Outcome.Deferred;
      Log("PREP_START production-119.4.3");
      var result=prepare(YieldRequested,token);
      Log("PREP_READY "+result);
      return Outcome.Ready;
     }catch(NativePreparationDeferred119){Log("PREP_DEFERRED active speech or disabled");return Outcome.Deferred;}
      catch(OperationCanceledException)when(token.IsCancellationRequested){return Outcome.Deferred;}
      catch(Exception ex){Log("PREP_ERROR "+ex.GetType().Name);return Outcome.Failed;}
    },SynthesisPriority.Low,token);
   }catch(ObjectDisposedException){Complete(Outcome.Deferred,false);return;}
   // Async completion is observed independently of Unity's settings window.
   _=task.ContinueWith(t=>{
    if(t.IsCompletedSuccessfully)Complete(t.Result,t.Result==Outcome.Deferred);
    else { if(t.IsFaulted)Log("PREP_TASK_ERROR "+t.Exception!.GetBaseException().GetType().Name);Complete(t.IsCanceled?Outcome.Deferred:Outcome.Failed,false); }
   },CancellationToken.None,TaskContinuationOptions.ExecuteSynchronously,TaskScheduler.Default);
  }
  void Complete(Outcome outcome,bool reschedule){
   lock(gate){
    preparing=false;
    if(stopped)return;
    ready=outcome==Outcome.Ready;
    failed=outcome==Outcome.Failed;
    message=ready?"Sprachverarbeitung bereit.":failed?"Linguistik nicht verfügbar – bisherige Sprachausgabe aktiv.":"Vorbereitung wartet auf freie Sprach-Warteschlange.";
   }
   if(reschedule)Schedule();
  }
  internal void Stop(){
   lock(gate){if(stopped)return;stopped=true;generation++;ready=false;}
   lifetime.Cancel();
  }
  public void Dispose(){Stop();lifetime.Dispose();}
 }
 internal static class NativeProductionLog119 {
  static readonly object gate=new object();
  internal static void Write(string root,string line){
   try{
    lock(gate){
     string path=Path.Combine(root,"119_Laufzeit.log");
     if(File.Exists(path)&&new FileInfo(path).Length>2*1024*1024)return;
     string clean=line.Replace('\r',' ').Replace('\n',' ');
     if(clean.Length>2048)clean=clean.Substring(0,2048);
     File.AppendAllText(path,DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture)+" "+clean+Environment.NewLine);
    }
   }catch{} // Logging is never a prerequisite for speech.
  }
 }
}
