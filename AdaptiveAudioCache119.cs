using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace RogueTraderGermanTTS
{
    internal static class AudioCacheBudget119
    {
        internal const ulong MiB=1024UL*1024;
        // The largest tier that can be filled while leaving twice its size free.
        internal static long Limit(ulong available,ulong owned)
        {
            ulong combined=ulong.MaxValue-available<owned?ulong.MaxValue:available+owned;
            foreach(ulong tier in new[]{1024UL,512UL,256UL,128UL,64UL,32UL})
                if(combined>=3*tier*MiB)return (long)(tier*MiB);
            return 0;
        }
    }

    internal sealed class AdaptiveAudioCache119<TKey> where TKey : notnull
    {
        private sealed class Entry
        {
            internal readonly byte[] Audio;
            internal readonly LinkedListNode<TKey> Node;
            internal Entry(byte[] audio,LinkedListNode<TKey> node){Audio=audio;Node=node;}
        }
        private readonly object gate=new object();
        private readonly Dictionary<TKey,Entry> entries=new Dictionary<TKey,Entry>();
        private readonly LinkedList<TKey> recent=new LinkedList<TKey>();
        private readonly Stopwatch clock=Stopwatch.StartNew();
        private long bytes,limit,generation,nextCheck;
        private bool memoryKnown;
        private ulong available;
        internal long Generation {get{lock(gate)return generation;}}
        internal long LimitBytes {get{lock(gate)return limit;}}
        internal long UsedBytes {get{lock(gate)return bytes;}}

        internal AdaptiveAudioCache119(){lock(gate)Refresh();}
        private void RemoveOldest()
        {
            var node=recent.Last;
            if(node==null)return;
            bytes-=entries[node.Value].Audio.Length;
            entries.Remove(node.Value); recent.RemoveLast();
        }
        private void Refresh()
        {
            memoryKnown=NativeSafety119.TryGetMemory(out available,out _);
            long next=memoryKnown?AudioCacheBudget119.Limit(available,(ulong)bytes):0;
            if(next!=limit)
            {
                limit=next;
                Main.ModEntry?.Logger.Log("[TTS-CACHE] Limit "+(limit/(long)AudioCacheBudget119.MiB)+" MiB");
            }
            while(bytes>limit && recent.Count>0)RemoveOldest();
            nextCheck=clock.ElapsedMilliseconds+5000;
        }
        internal void Maintain()
        {
            lock(gate)if(clock.ElapsedMilliseconds>=nextCheck)Refresh();
        }
        internal bool TryGet(TKey key,out byte[]? audio)
        {
            lock(gate)
            {
                if(entries.TryGetValue(key,out var entry))
                {
                    recent.Remove(entry.Node);recent.AddFirst(entry.Node);
                    audio=entry.Audio;return true;
                }
                audio=null;return false;
            }
        }
        internal bool Contains(TKey key) { lock(gate) return entries.ContainsKey(key); }
        internal void Store(TKey key,byte[] audio,long requestGeneration)
        {
            lock(gate)
            {
                if(requestGeneration!=generation || audio.Length==0)return;
                Refresh();
                if(!memoryKnown || limit==0 || audio.LongLength>limit ||
                    available<(ulong)limit*2)return;
                if(entries.TryGetValue(key,out var old))
                {
                    bytes-=old.Audio.Length;recent.Remove(old.Node);entries.Remove(key);
                }
                while(recent.Count>0 && (bytes+audio.LongLength>limit || recent.Count>=8192))RemoveOldest();
                var node=recent.AddFirst(key);
                entries.Add(key,new Entry(audio,node));bytes+=audio.LongLength;
            }
        }
        internal void Clear()
        {
            lock(gate){generation++;entries.Clear();recent.Clear();bytes=0;}
        }
    }
}
