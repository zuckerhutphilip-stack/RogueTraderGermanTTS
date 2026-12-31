using System;
using System.Collections.Concurrent;
using NAudio.Wave;

namespace RogueTraderGermanTTS
{
    internal sealed class SpeechPart119
    {
        internal readonly int Rate, PauseAfterMs;
        internal readonly byte[] Pcm;
        internal SpeechPart119(int rate,byte[] pcm,int pauseAfterMs)
        { Rate=rate; Pcm=pcm; PauseAfterMs=pauseAfterMs; }
    }

    // Called by the audio device. Never block its render thread waiting for synthesis.
    internal sealed class NativeTimedWaveProvider119 : IWaveProvider
    {
        private readonly ConcurrentQueue<SpeechPart119> parts;
        private readonly Func<bool> finished;
        private SpeechPart119? current;
        private int offset, silenceBytes;
        private volatile bool drained;
        private long missingBytes;
        internal bool Drained => drained;
        internal double MissingSeconds => System.Threading.Interlocked.Read(ref missingBytes)/(WaveFormat.SampleRate*2.0);
        public WaveFormat WaveFormat { get; }

        internal NativeTimedWaveProvider119(SpeechPart119 first,ConcurrentQueue<SpeechPart119> parts,Func<bool> finished)
        {
            current=first; this.parts=parts; this.finished=finished;
            WaveFormat=new WaveFormat(first.Rate,16,1);
        }

        private int QuietBytes(byte[] pcm,bool tail,int maximum)
        {
            int n=0,limit=Math.Min(pcm.Length,maximum)&~1;
            while(n<limit)
            {
                int i=tail?pcm.Length-n-2:n;
                short sample=(short)(pcm[i]|pcm[i+1]<<8);
                if(Math.Abs((int)sample)>160)break;
                n+=2;
            }
            return n;
        }

        public int Read(byte[] buffer,int start,int count)
        {
            int written=0;
            while(written<count)
            {
                if(silenceBytes>0)
                {
                    int n=Math.Min(silenceBytes,count-written);
                    Array.Clear(buffer,start+written,n); written+=n; silenceBytes-=n;
                    continue;
                }
                if(current==null)
                {
                    if(!parts.TryDequeue(out current))
                    {
                        if(finished())drained=true;
                        else System.Threading.Interlocked.Add(ref missingBytes,count-written);
                        Array.Clear(buffer,start+written,count-written);
                        break;
                    }
                    if(current.Rate!=WaveFormat.SampleRate || current.Pcm.Length%2!=0)
                    {
                        drained=true;
                        Array.Clear(buffer,start+written,count-written);
                        break;
                    }
                    offset=0;
                }
                int available=current.Pcm.Length-offset;
                if(available>0)
                {
                    int n=Math.Min(available,count-written);
                    Buffer.BlockCopy(current.Pcm,offset,buffer,start+written,n);
                    offset+=n; written+=n;
                }
                if(offset==current.Pcm.Length)
                {
                    int target=(int)(WaveFormat.SampleRate*2L*current.PauseAfterMs/1000)&~1;
                    if(target>0 && (!finished() || !parts.IsEmpty))
                    {
                        int quiet=QuietBytes(current.Pcm,true,target);
                        if(parts.TryPeek(out var next) && next.Rate==WaveFormat.SampleRate)
                            quiet+=QuietBytes(next.Pcm,false,target);
                        silenceBytes=Math.Max(0,target-quiet);
                    }
                    current=null; offset=0;
                }
            }
            return count;
        }
    }
}
