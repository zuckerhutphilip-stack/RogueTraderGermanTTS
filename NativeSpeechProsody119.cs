using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
namespace RogueTraderGermanTTS {
 // Only opt-in test audio. The text passed to Piper remains normalized and
 // protected IPA markers remain intact. No pitch claim or model changes.
 internal static class NativeSpeechProsody119 {
  internal sealed class Result {
   internal readonly NativePiper.Audio Audio; internal readonly int AddedSamples,Splits,Intentions,NativeIntentions;internal readonly string Status;
   internal Result(NativePiper.Audio audio,int added,int splits,int intentions,int nativeIntentions,string status){Audio=audio;AddedSamples=added;Splits=splits;Intentions=intentions;NativeIntentions=nativeIntentions;Status=status;}
  }
  static int Quiet(float[] samples,int max,bool tail){
   float peak=0;for(int i=0;i<samples.Length;i++)peak=Math.Max(peak,Math.Abs(samples[i]));
   float threshold=Math.Max(0.00015f,peak*0.004f);
   int n=0;while(n<Math.Min(max,samples.Length)&&Math.Abs(samples[tail?samples.Length-1-n:n])<=threshold)n++;return n;
  }
  static void Fade(float[] samples,int rate,bool tail){
   int n=Math.Min(samples.Length,Math.Max(1,rate/333));for(int i=0;i<n;i++){int j=tail?samples.Length-1-i:i;samples[j]*=(float)i/n;}
  }
  // Ordinary punctuation stays in a single model request. Only an explicit
  // interruption or a paragraph can justify restarting the sentence melody.
  static bool ExplicitBoundary(string text,(int Start,int Length,int Milliseconds) p){
   string mark=text.Substring(p.Start,p.Length);
   if(mark.IndexOf('…')>=0||mark.Contains("..."))return true;
   int lines=0;
   for(int i=0;i<mark.Length;i++){
    if(mark[i]=='\n'||mark[i]=='\r'&&(i+1==mark.Length||mark[i+1]!='\n'))lines++;
   }
   return lines>=2;
  }
  static int TerminalTarget(string text,(int Start,int Length,int Milliseconds) p){
   if(ExplicitBoundary(text,p))return p.Milliseconds;
   // A short floor, not another full sentence pause after the model's own silence.
   // Preserve question/exclamation punctuation for native intonation.
   string mark=text.Substring(p.Start,p.Length);
   return Math.Min(p.Milliseconds,mark.IndexOf('!')>=0||mark.IndexOf('?')>=0?180:140);
  }
  internal static List<(string Text,int Ms)> Segments(string text,bool mls,IReadOnlyList<(int Start,int Length,int Milliseconds)> plan){
   var parts=new List<(string Text,int Ms)>();int cursor=0;
   bool Enough(string x)=>NativeProsody119.Words(x)>=(mls?5:1)&&x.Trim().Length>=(mls?16:3);
   foreach(var p in plan){
    int end=p.Start+p.Length;if(end<=cursor||NativeProsody119.Terminal(text,end))continue;
    if(parts.Count>=5)break;
    if(!ExplicitBoundary(text,p))continue;
    // Keep an explicit pause audible when both adjacent synthesized fragments
    // are viable. In particular never introduce the known short MLS artifacts.
    string left=text.Substring(cursor,end-cursor),right=text.Substring(end);
    if(!Enough(left)||!Enough(right))continue;
    parts.Add((left,p.Milliseconds));cursor=end;
   }
   int terminal=plan.Where(p=>NativeProsody119.Terminal(text,p.Start+p.Length)).Select(p=>TerminalTarget(text,p)).DefaultIfEmpty(0).Max();
   parts.Add((text.Substring(cursor),terminal));
   return parts;
  }
  internal static Result Render(string text,bool mls,float speed,Func<string,NativePiper.Audio> synth,Func<bool> allowed,CancellationToken token){
   token.ThrowIfCancellationRequested();
   Result Original(string status,int intentions=0)=>new Result(synth(text),0,0,0,intentions,status);
   if(!allowed()||text.Length>2048)return Original("disabled_or_guard");
   var plan=NativeProsody119.Plan(text);
   if(plan.Count==0)return Original("no_pause");
   var parts=Segments(text,mls,plan);
   int rendered=parts.Count-1+(parts[parts.Count-1].Ms>0?1:0);
   int native=Math.Max(0,plan.Count-rendered);
   if(parts.Count==1&&parts[0].Ms==0)return Original("natural_flow",plan.Count);
   try{
    var clips=new List<NativePiper.Audio>();int rate=0;
    foreach(var part in parts){
     token.ThrowIfCancellationRequested();if(!allowed())return Original("guard_fallback",plan.Count);
     var a=synth(part.Text);if(a.SampleRate<8000||a.SampleRate>96000||a.Samples.Length==0||rate!=0&&rate!=a.SampleRate)return Original("audio_fallback",plan.Count);
     rate=a.SampleRate;clips.Add(a);
    }
    var output=new List<float>();int added=0;
    for(int i=0;i<clips.Count;i++){
     token.ThrowIfCancellationRequested();if(!allowed())return Original("guard_fallback",plan.Count);
     var wave=clips[i].Samples;int target=(int)(rate*parts[i].Ms/1000f/Math.Max(.8f,Math.Min(1.25f,speed)));
     int quiet=Quiet(wave,target,true);int next=i+1<clips.Count?Quiet(clips[i+1].Samples,target,false):0;
     int pad=Math.Max(0,target-quiet-next);
     if(pad>0){if(quiet<rate/333){wave=(float[])wave.Clone();Fade(wave,rate,true);}if(i+1<clips.Count&&next<rate/333){var b=clips[i+1];var arr=(float[])b.Samples.Clone();Fade(arr,rate,false);clips[i+1]=new NativePiper.Audio(arr,rate);}}
     output.AddRange(wave);
     if(pad>0){output.AddRange(new float[pad]);added+=pad;}
     if(output.Count>(long)rate*180)return Original("audio_limit",plan.Count);
    }
    return new Result(new NativePiper.Audio(output.ToArray(),rate),added,parts.Count-1,rendered,native,added>0?"pause_extended":"existing_pause");
   }catch(OperationCanceledException){throw;}catch(Exception){return Original("synthesis_fallback",plan.Count);}
  }
 }
}
