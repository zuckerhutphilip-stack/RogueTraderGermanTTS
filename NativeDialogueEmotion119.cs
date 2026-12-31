using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace RogueTraderGermanTTS
{
    // Weighted text cues. Missing evidence keeps the default voice.
    internal static class NativeDialogueEmotion119
    {
        private sealed class Rule
        {
            internal readonly string Kind;
            internal readonly Regex Narration, Speech;
            internal readonly string[] Aliases;
            internal Rule(string kind, string narration, string speech, params string[] aliases)
            {
                Kind=kind;
                Narration=Rx(@"\b(?:"+narration+@")\b");
                Speech=Rx(@"\b(?:"+speech+@")\b");
                Aliases=aliases;
            }
        }
        private static Regex Rx(string pattern) => new Regex(pattern,
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        private static readonly Rule[] Rules = {
            new Rule("fear","ängstlich\\w*|furchtsam\\w*|zitternd\\w*\\s+Stimme",
                @"ich\s+(?:habe|hab|verspüre)\s+Angst|ich\s+fürchte(?:\s+mich)?|mir\s+ist\s+bang",
                "fearful","fear","afraid","anxiety"),
            new Rule("anger","wütend\\w*|erzürnt\\w*|zornesbebend\\w*",
                @"ich\s+(?:bin|werde)\s+(?:wütend|zornig)|ich\s+bin\s+außer\s+mir|ich\s+hasse",
                "angry","anger"),
            new Rule("sadness","traurig\\w*|betrübt\\w*|bekümmert\\w*",
                @"ich\s+bin\s+(?:traurig|betrübt|verzweifelt)|ich\s+vermisse|ich\s+trauere",
                "sad","sadness","sorrow"),
            new Rule("joy","fröhlich\\w*|erfreut\\w*|glücklich\\w*",
                @"ich\s+bin\s+(?:glücklich|froh|erfreut|begeistert)|ich\s+freue\s+mich",
                "happy","joy"),
            new Rule("surprise","überrascht\\w*|erstaunt\\w*|verblüfft\\w*|fassungslos\\w*",
                @"ich\s+bin\s+(?:überrascht|erstaunt|verblüfft|fassungslos)|das\s+überrascht\s+mich",
                "surprised","surprise","astonishment","amazement"),
            new Rule("disgust","angeekelt\\w*|angewidert\\w*|voller\\s+Ekel",
                @"ich\s+(?:ekle|schäme)\s+mich\s+(?:davor|dafür)|ich\s+bin\s+(?:angeekelt|angewidert)|das\s+widerstrebt\s+mir",
                "disgusted","disgust","revulsion"),
            new Rule("whisper","flüsternd\\w*|flüsterte|flüstert|mit\\s+gedämpfter\\s+Stimme",
                @"(?:ich\s+flüstere|ich\s+spreche\s+leise)",
                "whisper","whispering"),
            new Rule("drunk","betrunken\\w*|trunken\\w*|alkoholisiert\\w*",
                @"ich\s+bin\s+(?:betrunken|trunken)|ich\s+habe\s+zu\s+viel\s+getrunken",
                "drunk","being drunk","intoxication"),
            new Rule("sleepy","schläfrig\\w*|übermüdet\\w*|müde\\w*|gähnend\\w*",
                @"ich\s+bin\s+(?:müde|schläfrig|übermüdet)",
                "sleepy"),
            new Rule("suspicion","misstrauisch\\w*|argwöhnisch\\w*|skeptisch\\w*",
                @"ich\s+bin\s+(?:misstrauisch|argwöhnisch|skeptisch)",
                "suspicion"),
            new Rule("confusion","verwirrt\\w*|bestürzt\\w*|ratlos\\w*",
                @"ich\s+bin\s+(?:verwirrt|ratlos)",
                "confusion","bewilderment","perplexity"),
            new Rule("determination","entschlossen\\w*|unbeirrbar\\w*",
                @"ich\s+bin\s+(?:entschlossen|fest\s+entschlossen)",
                "determination"),
            new Rule("relief","erleichtert\\w*|aufgeatmet",
                @"ich\s+bin\s+erleichtert|ich\s+atme\s+auf",
                "relief"),
            new Rule("excitement","aufgeregt\\w*|erregt\\w*",
                @"ich\s+bin\s+aufgeregt",
                "excited","excitement"),
            new Rule("calm","gelassen\\w*|ruhig\\w*|gefasst\\w*",
                @"ich\s+bin\s+(?:gelassen|ruhig|gefasst)",
                "calmness","serenity","peacefulness","tranquility"),
            new Rule("sarcasm","sarkastisch\\w*|spöttisch\\w*|höhnisch\\w*",
                @"ich\s+bin\s+sarkastisch",
                "sarcasm","sarcastic"),
            new Rule("pain",@"schmerzerfüllt\w*|qualvoll\w*|unter\s+Schmerzen",
                @"ich\s+habe\s+(?:starke\s+)?Schmerzen|ich\s+leide\s+unter\s+Schmerzen",
                "physical pain","pain"),
            new Rule("contempt","verächtlich\\w*|voller\\s+Verachtung",
                @"ich\s+verachte",
                "contempt","scorn")
        };
        // Each additional TinyTTS rule keeps the original label. Labels sharing
        // the same German cue are treated as alternatives, never as separate evidence.
        private static readonly Rule[] AllRules=BuildRules();
        private static Rule[] BuildRules()
        {
            var claimed=new HashSet<string>(Rules.SelectMany(r=>r.Aliases),StringComparer.OrdinalIgnoreCase);
            var extras=NativeTinyExpressionLexicon119.Entries.Values
                .Where(e=>e.Cue.Length>0&&!claimed.Contains(e.Name))
                .GroupBy(e=>e.Cue,StringComparer.Ordinal)
                .Select(g=>new Rule("tiny:"+g.First().Name,g.Key,
                    @"ich\s+(?:bin|wirke|fühle\s+mich)\s+(?:"+g.Key+")",
                    g.Select(e=>e.Name).ToArray()));
            return Rules.Concat(extras).ToArray();
        }
        private static readonly Regex Negation=Rx(@"\b(?:nicht|nie|niemals|kein\w*|weder|ohne)\b");
        private static readonly Regex SpeechOrState=Rx(@"\b(?:sagt|sagte|sagen|spricht|sprach|sprechen|ruft|rief|rufen|flüstert|flüsterte|stammelt|stammelte|antwortet|antwortete|fragt|fragte|schreit|schrie|wirkt|wirkte|scheint|schien|ist|war|fühlt|fühlte|zittert|zitterte|gähnt|gähnte|ballt|ballte|presst|presste|weint|weinte|reißt|riss|starrt|starrte)\b");
        private static readonly Regex Pronoun=Rx(@"^(?:er|sie)\b|^(?:sagt|sagte|spricht|sprach|ruft|rief|flüstert|flüsterte|stammelt|stammelte|antwortet|antwortete|fragt|fragte)\s+(?:er|sie)\b");
        private sealed class Evidence
        {
            internal readonly string Kind, Source;
            internal readonly double Weight;
            internal Evidence(string kind,string source,double weight)
            { Kind=kind; Source=source; Weight=weight; }
        }
        // Physical cues are weak, ambiguous evidence. They only apply to an
        // attributed narrator clause and never to arbitrary names in dialogue.
        private sealed class Gesture
        {
            internal readonly Regex Pattern;
            internal readonly (string Kind,double Weight)[] Scores;
            internal Gesture(string pattern,params (string,double)[] scores)
            { Pattern=Rx(pattern); Scores=scores; }
        }
        private static readonly Gesture[] Gestures={
            new Gesture(@"\b(?:ballt|ballte|geballten)\s+(?:\w+\s+)?Fäuste\b",("anger",3),("determination",1)),
            new Gesture(@"\b(?:zittert|zitterte|zitternd\w*)\s+(?:(?:seine|ihre|die)\s+)?(?:Stimme|Hände|Knie)\b",("fear",2),("anger",1)),
            new Gesture(@"\b(?:weint|weinte|Tränen)\b",("sadness",2)),
            new Gesture(@"\b(?:reißt|riss)\s+(?:(?:seine|ihre|die)\s+)?Augen\s+auf\b",("surprise",2),("fear",1)),
            new Gesture(@"\b(?:gähnt|gähnte|gähnend\w*)\b",("sleepy",3)),
            new Gesture(@"\b(?:atmet|atmete)\s+(?:erleichtert\s+)?auf\b",("relief",3)),
            new Gesture(@"\b(?:flüstert|flüsterte)\b",("whisper",4))
        };
        private static IEnumerable<string> Clauses(string text)
        {
            if(string.IsNullOrWhiteSpace(text)) yield break;
            foreach(string part in Regex.Split(text,@"(?<=[.!?;])\s+"))
                if(part.Length<=500 && !Negation.IsMatch(part)) yield return part.Trim();
        }
        // Count each source only once per expression. Repeated wording should
        // not outweigh a clear, independent indication.
        private static string[] Rank(IEnumerable<Evidence> evidence) =>
            evidence.GroupBy(e=>e.Kind,StringComparer.Ordinal)
                .Select(g=>new {
                    Kind=g.Key,
                    Score=g.GroupBy(e=>e.Source,StringComparer.Ordinal).Sum(src=>src.Max(e=>e.Weight)),
                    Strongest=g.Max(e=>e.Weight)
                })
                .OrderByDescending(x=>x.Score).ThenByDescending(x=>x.Strongest)
                .ThenBy(x=>x.Kind,StringComparer.Ordinal).Select(x=>x.Kind).ToArray();
        // Prefer the established rule when several labels match the same words.
        private static IEnumerable<string> Matches(string text,bool speech)
        {
            var spans=new List<(int Start,int End)>();
            foreach(var rule in AllRules)
            {
                foreach(Match match in (speech?rule.Speech:rule.Narration).Matches(text))
                {
                    int end=match.Index+match.Length;
                    if(spans.Any(s=>match.Index<s.End && end>s.Start))continue;
                    spans.Add((match.Index,end));
                    yield return rule.Kind;
                }
            }
        }
        private sealed class WordingCue
        {
            internal readonly Regex Pattern;
            internal readonly string Alias;
            internal readonly double Weight;
            internal WordingCue(string pattern,string alias,double weight)
            { Pattern=Rx(pattern); Alias=alias; Weight=weight; }
        }
        private static readonly WordingCue[] Wording={
            new WordingCue(@"\b(?:verdammt|verflucht)\b","angry",1),
            new WordingCue(@"\b(?:hilf mir|rettet mich|verschont mich)\b","fear",1.5),
            new WordingCue(@"\b(?:vielen dank|danke)\b","gratitude",1.5),
            new WordingCue(@"\b(?:was für eine überraschung|das überrascht mich)\b","surprise",2)
        };
        private static IEnumerable<Evidence> SpeechEvidence(string text,double weight,string source)
        {
            foreach(string part in Clauses(text))
            {
                var explicitKinds=Matches(part,true).Distinct(StringComparer.Ordinal).ToArray();
                foreach(string kind in explicitKinds)
                {
                    yield return new Evidence(kind,source,weight);
                    if(part.EndsWith("!",StringComparison.Ordinal) &&
                        (kind=="anger"||kind=="surprise"||kind=="excitement"))
                        yield return new Evidence(kind,source+" Satzzeichen",weight/16);
                }
                foreach(var cue in Wording)
                {
                    if(!cue.Pattern.IsMatch(part))continue;
                    var rule=AllRules.FirstOrDefault(r=>r.Aliases.Any(a=>
                        string.Equals(a,cue.Alias,StringComparison.OrdinalIgnoreCase)));
                    if(rule!=null)yield return new Evidence(rule.Kind,source+" Wortwahl",cue.Weight*weight/4);
                }
            }
        }
        internal static string? FromSpeech(string text) => Rank(SpeechEvidence(text,4,"Rede")).FirstOrDefault();

        private static IEnumerable<Evidence> NarrationEvidence(string text,string speaker,string gender,bool adjacent,bool previous)
        {
            if(string.IsNullOrWhiteSpace(speaker)||speaker.Length<2||speaker.Length>100)yield break;
            var named=Rx(@"(?<!\p{L})"+Regex.Escape(speaker)+@"(?!\p{L})");
            string expected=gender=="male"?"er":gender=="female"?"sie":"";
            foreach(string part in Clauses(text))
            {
                var attributed=new List<string>();
                foreach(Match name in named.Matches(part))
                {
                    string after=part.Substring(name.Index+name.Length);
                    string clause=Regex.Split(after,@"[,;:!?]")[0];
                    if(clause.Length>100)clause=clause.Substring(0,100);
                    var verb=SpeechOrState.Match(clause);
                    if(verb.Success && verb.Index<=18)attributed.Add(clause);
                    string before=part.Substring(0,name.Index);
                    var verbs=SpeechOrState.Matches(before);
                    if(verbs.Count>0)
                    {
                        var last=verbs[verbs.Count-1];
                        if(before.Substring(last.Index+last.Length).Trim().Length==0)
                        {
                            string tail=Regex.Split(after,@"[,;:!?]")[0];
                            if(tail.Length>80)tail=tail.Substring(0,80);
                            attributed.Add(last.Value+tail);
                        }
                    }
                }
                var pronoun=Pronoun.Match(part);
                if(adjacent && expected.Length>0 && pronoun.Success &&
                    Rx(@"\b"+expected+@"\b").IsMatch(pronoun.Value))
                {
                    string clause=Regex.Split(part,@"[,;:!?]")[0];
                    if(SpeechOrState.IsMatch(clause))attributed.Add(clause);
                }
                foreach(string clause in attributed)
                {
                    string source=previous?"Früherer Erzähler":adjacent?"Naher Erzähler":"Erzähler";
                    double weight=previous?3:adjacent?6:5;
                    foreach(string kind in Matches(clause,false))
                        yield return new Evidence(kind,source,weight);
                    foreach(var gesture in Gestures)
                        if(gesture.Pattern.IsMatch(clause))
                            foreach(var score in gesture.Scores)
                                yield return new Evidence(score.Kind,source+" Handlung",previous?score.Weight/2:score.Weight);
                }
            }
        }

        private static readonly object Gate=new object();
        private static string lastScope="", lastNarration="", lastSpeaker="", lastSpeech="";
        internal static void Reset()
        {
            lock(Gate){lastScope="";lastNarration="";lastSpeaker="";lastSpeech="";}
        }
        internal static void Annotate(IList<Segment> segments,string scope,bool commit=true)
        {
            lock(Gate)
            {
                bool sameScope=scope.Length>0&&scope==lastScope;
                string prior=sameScope?lastNarration:"";
                string priorSpeaker=sameScope?lastSpeaker:"", priorSpeech=sameScope?lastSpeech:"";
                for(int i=0;i<segments.Count;i++)
                {
                    Segment s=segments[i];
                    if(s.Speaker=="Erzaehler")continue;
                    var evidence=SpeechEvidence(s.Text,4,"Direkte Rede").ToList();
                    for(int j=0;j<segments.Count;j++)
                    {
                        if(segments[j].Speaker!="Erzaehler")continue;
                        // Pronouns are only attributed when a single adjacent
                        // speaker can be identified.
                        bool adjacent=Math.Abs(i-j)==1;
                        int neighbours=0;
                        if(j>0 && segments[j-1].Speaker!="Erzaehler")neighbours++;
                        if(j+1<segments.Count && segments[j+1].Speaker!="Erzaehler")neighbours++;
                        evidence.AddRange(NarrationEvidence(segments[j].Text,s.Speaker,s.Gender,
                            adjacent && neighbours==1,false));
                    }
                    if(prior.Length>0)
                        evidence.AddRange(NarrationEvidence(prior,s.Speaker,s.Gender,false,true));
                    // A previous explicit statement by this same speaker is
                    // weak evidence for the immediately following turn.
                    if(i>0 && scope.Length>0)
                    {
                        for(int j=i-1;j>=0;j--)
                        {
                            if(segments[j].Speaker=="Erzaehler")continue;
                            if(segments[j].Speaker==s.Speaker)
                                evidence.AddRange(SpeechEvidence(segments[j].Text,1.5,"Vorherige Rede"));
                            break;
                        }
                    }
                    if(i==0 && priorSpeaker==s.Speaker && priorSpeech.Length>0)
                        evidence.AddRange(SpeechEvidence(priorSpeech,1.5,"Vorherige Rede"));
                    s.EmotionCandidates=Rank(evidence);
                    s.EmotionHint=s.EmotionCandidates.FirstOrDefault();
                    s.EmotionSource=s.EmotionHint==null?"":string.Join(", ",evidence
                        .Where(e=>e.Kind==s.EmotionHint).Select(e=>e.Source).Distinct());
                }
                if (!commit) return;
                lastScope=scope;
                var last=segments.Count>0?segments[segments.Count-1]:null;
                lastSpeaker=scope.Length>0 && last!=null && last.Speaker!="Erzaehler"?last.Speaker:"";
                lastSpeech=lastSpeaker.Length>0?last!.Text.Substring(0,Math.Min(500,last.Text.Length)):"";
                lastNarration=scope.Length>0&&segments.Count>0&&segments[segments.Count-1].Speaker=="Erzaehler"
                    ?segments[segments.Count-1].Text.Substring(0,Math.Min(1000,segments[segments.Count-1].Text.Length)):"";
            }
        }
        internal static string? Select(IEnumerable<string> ranked,IEnumerable<string> available)
        {
            var names=available.ToArray();
            foreach(string kind in ranked)
            {
                string? selected=Select(kind,names);
                if(selected!=null)return selected;
            }
            return null;
        }
        internal static string? Select(string? kind,IEnumerable<string> available)
        {
            var rule=AllRules.FirstOrDefault(r=>r.Kind==kind);
            if(rule==null)return null;
            var names=available.ToArray();
            foreach(string alias in rule.Aliases)
            {
                string? match=names.FirstOrDefault(n=>string.Equals(n,alias,StringComparison.OrdinalIgnoreCase));
                if(match!=null)return match;
            }
            return null;
        }
    }
}

