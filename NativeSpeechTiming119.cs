using System;
using System.Collections.Generic;

namespace RogueTraderGermanTTS
{
    internal static class NativeSpeechTiming119
    {
        // A target for measuring startup, never an instruction to insert two seconds of silence.
        internal const double StartupBudgetSeconds = 2;

        // PocketKokoro can omit words in long requests. Keep each request short,
        // preferring sentence ends and then clauses. Every character belongs to
        // exactly one request; only whitespace at the edges is trimmed by the caller.
        internal static int PocketEnd(string text,int start,int limit,
            IReadOnlyList<(int Start,int Length,int Milliseconds)> boundaries)
        {
            if(limit>=text.Length)return text.Length;
            int sentence=0,clause=0;
            foreach(var p in boundaries)
            {
                int end=p.Start+p.Length;
                if(end>limit)break;
                if(end<start+24)continue;
                string mark=text.Substring(p.Start,p.Length);
                if(mark.IndexOfAny(new[]{'.','!','?','…'})>=0)sentence=end;
                else if(end>=start+40 && mark.IndexOfAny(new[]{',',';',':','–','—','-'})>=0)clause=end;
            }
            if(sentence>start)return sentence;
            if(clause>start)return clause;
            return SafeEnd(text,start,limit,boundaries);
        }

        // Keep words and pronunciation markers intact at engine request boundaries.
        internal static int SafeEnd(string text,int start,int limit,
            IReadOnlyList<(int Start,int Length,int Milliseconds)> boundaries)
        {
            if(limit>=text.Length)return text.Length;
            bool marker=false;int space=0;
            for(int i=start;i<Math.Min(text.Length,start+4096);i++)
            {
                if(i+1<text.Length && ((text[i]=='{' && text[i+1]=='{') || (text[i]=='[' && text[i+1]=='[')))
                {marker=true;i++;continue;}
                if(marker && i+1<text.Length && ((text[i]=='}' && text[i+1]=='}') || (text[i]==']' && text[i+1]==']')))
                {marker=false;i++;continue;}
                if(!marker && char.IsWhiteSpace(text[i]) && i>start)
                {
                    int end=i+1;
                    if(end<=limit)space=end;
                    else return space>start?Preferred(space):end;
                }
                if(i>=limit && space>start)return Preferred(space);
            }
            throw new System.IO.InvalidDataException("Speech token exceeds the engine request limit");

            int Preferred(int fallback)
            {
                int best=0;
                foreach(var p in boundaries)
                {
                    int end=p.Start+p.Length;
                    if(end>fallback)break;
                    if(end>=start+Math.Max(12,(limit-start)/2))best=end;
                }
                return best>start?best:fallback;
            }
        }

        internal static int PreferBoundary(string text,int start,int limit,
            IReadOnlyList<(int Start,int Length,int Milliseconds)> boundaries)
        {
            int best=0;
            foreach(var p in boundaries)
            {
                int end=p.Start+p.Length;
                if(end>limit)break;
                if(end>=start+12)best=end;
            }
            if(best>start)return best;
            int space=text.LastIndexOf(' ',limit-1,limit-start);
            return space>start?space+1:limit;
        }

        internal static int PauseAfter(string text,int start,int end,
            IReadOnlyList<(int Start,int Length,int Milliseconds)> boundaries)
        {
            if(end>=text.Length)return 0;
            foreach(var p in boundaries)
            {
                int at=p.Start+p.Length;
                if(at<start || at>end)continue;
                bool onlySpace=true;
                for(int i=at;i<end;i++)if(!char.IsWhiteSpace(text[i])){onlySpace=false;break;}
                if(onlySpace)return Math.Min(500,Math.Max(100,p.Milliseconds));
            }
            return 0;
        }
    }
}
