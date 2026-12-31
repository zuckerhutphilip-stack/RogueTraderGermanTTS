using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;

namespace RogueTraderGermanTTS
{
    // Combined pronunciation and punctuation treatment approved in the listening samples.
    internal static class NativeCombinedSpeech119
    {
        private static readonly Regex Terms = new Regex(
            @"\[\[.*?\]\]|(?<![\p{L}\p{N}_])(düsteren|Navigator|Warp|Chaos)(?![\p{L}\p{N}_])",
            RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));

        private static string Pronounce(string text,string model)
        {
            return Terms.Replace(text,m =>
            {
                if (!m.Groups[1].Success) return m.Value;
                string word=m.Value;
                if (model=="tinytts.engine")
                {
                    string ipa=word switch
                    {
                        "düsteren"=>"dyːstəʁən", "Navigator"=>"naviˈɡaːtoːɐ",
                        "Warp"=>"vaʁp", _=>"ˈkaːɔs"
                    };
                    return "[[ipa:"+word+"|"+ipa+"]]";
                }
                return word switch
                {
                    "düsteren"=>"dühsteren", "Navigator"=>"Navigatór",
                    "Warp"=>"Worp", _=>"Kaos"
                };
            });
        }

        internal static NativeSpeechProsody119.Result Render(string text,string model,float speed,
            Func<string,SpeechAudio119> synth,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var plan=NativeProsody119.Plan(text);
            var pieces=new List<(string Text,int Pause)>();
            int cursor=0;
            foreach(var p in plan)
            {
                int end=p.Start+p.Length;
                if(end<=cursor || NativeProsody119.Terminal(text,end))continue;
                // Limit additional model calls and leave very short fragments together.
                if(pieces.Count>=5 || NativeProsody119.Words(text.Substring(cursor,end-cursor))<3 ||
                   NativeProsody119.Words(text.Substring(end))<3)continue;
                pieces.Add((text.Substring(cursor,end-cursor).Trim(),p.Milliseconds));
                cursor=end;
            }
            pieces.Add((text.Substring(cursor).Trim(),0));
            var output=new List<float>();
            int rate=0,added=0;
            foreach(var piece in pieces)
            {
                token.ThrowIfCancellationRequested();
                var audio=synth(Pronounce(piece.Text,model));
                if(audio.SampleRate<16000 || audio.SampleRate>96000 || audio.Samples.Length==0 ||
                   rate!=0 && rate!=audio.SampleRate)
                    throw new InvalidOperationException("Ungültige Audioausgabe");
                rate=audio.SampleRate;
                var samples=NativeAudioRepair119.TrimKaleEdges(audio.Samples,rate,token);
                output.AddRange(samples);
                if(piece.Pause>0)
                {
                    int ms=piece.Pause switch {150=>130,230=>210,210=>190,_=>220};
                    int pad=rate*ms/1000;
                    output.AddRange(new float[pad]);added+=pad;
                }
                if(output.Count>(long)rate*180)throw new InvalidOperationException("Audio limit");
            }
            return new NativeSpeechProsody119.Result(new SpeechAudio119(output.ToArray(),rate),
                added,pieces.Count-1,Math.Max(0,pieces.Count-1),0,"combined");
        }
    }
}
