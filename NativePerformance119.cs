using System;
namespace RogueTraderGermanTTS {
 internal sealed class NativePerformance119 {
 internal int Level {get;private set;}=3;
 readonly int maximum; int slow; double? stable;
 internal NativePerformance119(int maximum=3){if(maximum<0||maximum>3)throw new ArgumentOutOfRangeException(nameof(maximum));this.maximum=maximum;Level=maximum;}
 internal void Reset(){Level=maximum;slow=0;stable=null;}
 internal void Observe(double ms,int pending,bool low,double now){
 if(double.IsNaN(ms)||double.IsInfinity(ms)||ms<0||pending<0||low||ms>250||pending>=8){Level=0;slow=0;stable=null;return;}
 if(ms>100){stable=null;if(++slow>=3){Level=Math.Max(0,Level-1);slow=0;}return;}
 slow=0; if(pending>0||double.IsNaN(now)||double.IsInfinity(now)){stable=null;return;} Idle(now);
 }
 internal void ThrottleExtended(double now){Level=Math.Min(Level,1);slow=0;stable=now;}
 internal void Idle(double now){if(double.IsNaN(now)||double.IsInfinity(now)){stable=null;return;} if(Level>=maximum){stable=null;return;} if(!stable.HasValue||now<stable.Value){stable=now;return;} if(now-stable.Value>=60){Level++;stable=now;}}
 }
 internal static class NativeMemory119 {
 internal static bool IsLow(ulong available,ulong total)=>total==0||available>total||available<512UL*1024*1024||(double)available/total<0.05;
 }
}
