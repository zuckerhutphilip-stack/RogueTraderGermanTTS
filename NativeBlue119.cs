using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Newtonsoft.Json.Linq;

namespace RogueTraderGermanTTS
{
    internal sealed class BlueLibrary119 : VoiceLibrary119
    {
        delegate IntPtr Create(IntPtr runtime,[MarshalAs(UnmanagedType.LPWStr)]string models);
        delegate int Render(IntPtr ctx,long[] ids,int count,float[] style,int ns,float[] pace,int np,float scale,uint seed,out IntPtr samples);
        delegate IntPtr Open([MarshalAs(UnmanagedType.LPUTF8Str)]string directory);
        delegate IntPtr ConvertText(IntPtr engine,[MarshalAs(UnmanagedType.LPUTF8Str)]string text);
        readonly ConvertText phonemes;
        readonly Release free, destroy;
        readonly Render render;
        readonly IntPtr german;
        readonly string bundle;
        readonly Dictionary<string,long> vocab;
        readonly Dictionary<string,(float[] Style,float[] Pace,float Scale)> styles=new();
        internal static bool Available(string dir) => File.Exists(Path.Combine(dir,"RTBlue.dll")) &&
            File.Exists(Path.Combine(dir,"blue_german.dll")) && File.Exists(Path.Combine(dir,"onnxruntime.dll"));
        internal BlueLibrary119(string directory)
        {
            directory=Path.GetFullPath(directory);
            bundle=Path.Combine(directory,"bundle");
            var graphs=Path.Combine(bundle,"onnx");
            var cfg=JObject.Parse(File.ReadAllText(Path.Combine(graphs,"tts.json")));
            if((string?)cfg["blue_release"]?["model"]!="bluev3-702000") throw new InvalidDataException("BlueV3 revision");
            vocab=JObject.Parse(File.ReadAllText(Path.Combine(graphs,"vocab.json")))["char_to_id"]!.ToObject<Dictionary<string,long>>()!;
            try {
                Attach(Path.Combine(directory,"blue_german.dll"));
                phonemes=Bind<ConvertText>("blue_g2p_de");
                free=Bind<Release>("blue_g2p_free");
                destroy=Bind<Release>("blue_g2p_close");
                german=Bind<Open>("blue_g2p_open")(Path.Combine(bundle,"frontend","polyg2p_data"));
                if(german==IntPtr.Zero) throw new IOException("PolyG2P dictionary");
                Attach(Path.Combine(directory,"onnxruntime.dll"));
                IntPtr api=Export("OrtGetApiBase");
                Attach(Path.Combine(directory,"RTBlue.dll"));
                close=Bind<Release>("blue_close");
                render=Bind<Render>("blue_run");
                context=Bind<Create>("blue_open")(api,graphs);
                if(context==IntPtr.Zero) throw new IOException("BlueV3 model load");
            } catch {
                if(german!=IntPtr.Zero) destroy!(german);
                base.Dispose(); throw;
            }
        }
        internal long[] Encode(string text)
        {
            if(context==IntPtr.Zero)throw new ObjectDisposedException("BlueV3");
            // Match BlueV3's treatment of asides and ellipses before pronunciation.
            text=Regex.Replace(text,@"\s*[(\[{]\s*",", ");
            text=Regex.Replace(text,@"\s*[)\]}]\s*",", ");
            text=Regex.Replace(text.Replace("…",","),@"(?<!\d)\.{2,}(?!\d)",",");
            text=Regex.Replace(text,@"([!?])\1+","$1");
            text=Regex.Replace(text,@",(?:\s*,)+",",");
            text=Regex.Replace(text,@"\s*[,;:]+\s*(?=[.!?])","");
            text=Regex.Replace(text,@"(?<=[.!?])\s*[,;:]+\s*"," ").Trim();
            var ptr=phonemes(german,text);
            if(ptr==IntPtr.Zero)throw new InvalidDataException("German pronunciation");
            string ipa;
            try { ipa=Marshal.PtrToStringUTF8(ptr)!.Trim().Normalize(NormalizationForm.FormD); }
            finally { free(ptr); }
            ipa=Regex.Replace(ipa,"[“”]","\"");
            ipa=Regex.Replace(ipa,"[‘’´`]","'");
            ipa=Regex.Replace(ipa,"[–‑—]","-");
            ipa=Regex.Replace(ipa,@"[_\[\]|\^$]"," ");
            ipa=Regex.Replace(ipa,@" +([,.!?;:'])","$1");
            ipa=Regex.Replace(ipa,@"t͡s|ts(?=\W|$)","ʦ").Replace("t͡ʃ","ʧ").Replace("tʃ","ʧ")
                .Replace("d͡ʒ","ʤ").Replace("dʒ","ʤ").Replace("d͡z","ʣ").Replace("dz","ʣ");
            ipa=Regex.Replace(ipa,@"\s+"," ").Trim();
            if(ipa.Length==0)return Array.Empty<long>();
            if(".!?;:,'\")]}…。」』】〉》›»".IndexOf(ipa[ipa.Length-1])<0)ipa+=".";
            return ("<de>"+ipa+"</de>").Select(c=>vocab.TryGetValue(c.ToString(),out var id)?id:0L).ToArray();
        }
        internal float[] Speak(string text,string voice,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if(!styles.TryGetValue(voice,out var style)){
                if(!Regex.IsMatch(voice,@"^bluetts-[a-z]+$"))throw new InvalidDataException("Blue voice");
                var json=JObject.Parse(File.ReadAllText(Path.Combine(bundle,"voices",voice.Substring(8)+".json")));
                if((string?)json["model"]!="bluev3-702000")throw new InvalidDataException("Blue voice revision");
                float[] Data(string name)=>json[name]!["data"]!.ToObject<float[][][]>()!.Single().SelectMany(row=>row).ToArray();
                style=(Data("style_ttl"),Data("style_dp"),(float?)json["speed_scale"]?["de"]??1f);
                styles.Add(voice,style);
            }
            var ids=Encode(text);
            if(ids.Length>300){
                int half=text.Length/2;
                if(half<1)throw new InvalidDataException("Blue token overflow");
                int cut=text.LastIndexOf(' ',half);
                if(cut<=0)cut=half;
                if(char.IsHighSurrogate(text[cut-1]))cut++;
                if(cut>=text.Length)throw new InvalidDataException("Blue token split");
                var left=Speak(text.Substring(0,cut),voice,token);
                var right=Speak(text.Substring(cut),voice,token);
                return left.Concat(new float[4410]).Concat(right).ToArray();
            }
            if(ids.Length==0)return Array.Empty<float>();
            int count=render(context,ids,ids.Length,style.Style,style.Style.Length,style.Pace,style.Pace.Length,style.Scale,5,out var data);
            token.ThrowIfCancellationRequested();
            if(count<=0 || count>90*44100 || data==IntPtr.Zero)throw new IOException("BlueV3 inference "+count);
            var samples=new float[count];
            Marshal.Copy(data,samples,0,count);
            return samples;
        }
        public override void Dispose()
        {
            if(context!=IntPtr.Zero)destroy(german);
            base.Dispose();
        }
    }
}
