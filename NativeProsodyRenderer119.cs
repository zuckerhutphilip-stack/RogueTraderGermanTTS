using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
namespace RogueTraderGermanTTS {
 internal static class NativeProsodyRenderer119 {
  // Explicit per-model approvals only, after listening/timing validation. No such approval exists yet.
  static readonly HashSet<string> ApprovedModels=new HashSet<string>(StringComparer.Ordinal);
  internal static bool IsModelApproved(string model)=>ApprovedModels.Contains(model);
  // PCM renderer, not model pitch control. Never split the utterance or change the waveform
  // except to extend an already quiet terminal pause. Internal pauses stay with the native model.
  internal static NativePiper.Audio RenderTerminal(NativePiper.Audio audio,string original,string normalized,
      IReadOnlyList<(int Start,int Length,int Milliseconds)> intentions,bool modelApproved,CancellationToken token){
   token.ThrowIfCancellationRequested();
   if(!modelApproved||original!=normalized||audio.SampleRate<8000||audio.SampleRate>96000||
      audio.Samples.Length==0||original.Length>2048||intentions.Count==0)return audio;
   // Revalidate the exact offset against the text; no punctuation inside protected markers.
   var actual=NativeProsody119.Plan(original);
   var terminal=intentions.Where(p=>p.Start>=0&&p.Length>0&&p.Start<=original.Length-p.Length&&
      p.Milliseconds>=250&&p.Milliseconds<=500&&actual.Contains(p)&&
      original.Substring(p.Start+p.Length).All(c=>char.IsWhiteSpace(c)||c=='!'||c=='?')).ToArray();
   if(terminal.Length!=1)return audio;
   int target=(int)((long)audio.SampleRate*terminal[0].Milliseconds/1000);
   int quiet=0;int maximum=Math.Min(target,audio.Samples.Length);
   while(quiet<maximum&&Math.Abs(audio.Samples[audio.Samples.Length-quiet-1])<=0.0001f)quiet++;
   if(quiet>=target||quiet<audio.SampleRate/200)return audio; // require >=5 ms quiet boundary
   int added=target-quiet;
   if(audio.Samples.Length>int.MaxValue-added)return audio;
   token.ThrowIfCancellationRequested();
   var padded=new float[audio.Samples.Length+added];
   Array.Copy(audio.Samples,padded,audio.Samples.Length);
   return new NativePiper.Audio(padded,audio.SampleRate);
  }
 }
}
