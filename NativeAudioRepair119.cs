using System;
using System.Collections.Generic;
using System.Threading;

namespace RogueTraderGermanTTS
{
    // Conservative PCM processing for synthesized speech.
    internal static class NativeAudioRepair119
    {
        internal static float[] TrimSeparatedLeadingBreath(float[] x,int rate,CancellationToken token)
        {
            if(rate<16000 || x.Length<rate/2)return x;
            int hop=Math.Max(1,rate/100),frames=Math.Min(x.Length/hop,80);
            var rms=new double[frames];double peak=0;
            for(int f=0;f<frames;f++)
            {
                double sum=0;
                for(int j=0;j<hop;j++){double v=x[f*hop+j];sum+=v*v;}
                rms[f]=Math.Sqrt(sum/hop);peak=Math.Max(peak,rms[f]);
            }
            if(peak<.03)return x;
            int strong=0;
            while(strong<Math.Min(frames,55) && rms[strong]<peak*.22)strong++;
            if(strong<12 || strong>=Math.Min(frames,55))return x;
            double quiet=Math.Min(.002,peak*.012);
            // Only remove a separate, quiet onset followed by a real gap.
            // Preserve a margin before the following consonant.
            for(int end=strong-1;end>=10;end--)
            {
                if(rms[end]>quiet || rms[end-1]>quiet)continue;
                int begin=end-1;
                while(begin>0 && rms[begin-1]<=quiet)begin--;
                if(end-begin+1<2 || strong-end>12 || begin<8)continue;
                int breath=0;double beforeMax=0;
                for(int f=0;f<begin;f++)
                {
                    beforeMax=Math.Max(beforeMax,rms[f]);
                    if(rms[f]>quiet*1.5)breath++;
                }
                if(breath<5 || beforeMax>peak*.20)continue;
                token.ThrowIfCancellationRequested();
                int cut=Math.Max(0,(begin+(end-begin)/2)*hop);
                var result=new float[x.Length-cut];Array.Copy(x,cut,result,0,result.Length);
                int fade=Math.Min(rate/200,result.Length);
                for(int j=0;j<fade;j++)result[j]*=(float)j/Math.Max(1,fade-1);
                return result;
            }
            return x;
        }

        internal static float[] TrimKaleEdges(float[] x,int rate,CancellationToken token)
        {
            if(rate<16000 || x.Length<rate/4)return x;
            int hop=Math.Max(1,rate/100),frames=x.Length/hop;
            float peak=0;
            for(int i=0;i<x.Length;i++)peak=Math.Max(peak,Math.Abs(x[i]));
            float threshold=Math.Max(.002f,peak*.018f);
            bool Active(int frame)
            {
                for(int j=0;j<hop;j++)if(Math.Abs(x[frame*hop+j])>=threshold)return true;
                return false;
            }
            int first=0,last=frames-1;
            while(first<frames && !Active(first))first++;
            while(last>=first && !Active(last))last--;
            token.ThrowIfCancellationRequested();
            if(first>=last)return x;
            int left=Math.Max(0,first*hop-hop),right=Math.Min(x.Length,(last+2)*hop);
            if(left==0 && right==x.Length)return x;
            var result=new float[right-left];Array.Copy(x,left,result,0,result.Length);
            int fade=Math.Min(rate/500,result.Length/2);
            for(int i=0;i<fade;i++)
            {
                float t=(i+1f)/fade;
                if(left>0)result[i]*=t;
                if(right<x.Length)result[result.Length-1-i]*=t;
            }
            return result;
        }

        internal static float[] TrimArtificialJoin(float[] x,int rate,bool leading,bool trailing,CancellationToken token)
        {
            if((!leading && !trailing) || rate<16000 || x.Length<rate/2)return x;
            int hop=Math.Max(1,rate/100),frames=x.Length/hop;
            bool Quiet(int frame)
            {
                double sum=0;float peak=0;
                for(int j=0;j<hop;j++)
                {
                    float v=x[frame*hop+j];sum+=(double)v*v;peak=Math.Max(peak,Math.Abs(v));
                }
                return peak<.02f && Math.Sqrt(sum/hop)<.003;
            }
            int first=0,last=frames-1;
            if(leading)while(first<Math.Min(40,frames/4) && Quiet(first))first++;
            if(trailing)while(last>Math.Max(frames-41,frames*3/4) && Quiet(last))last--;
            token.ThrowIfCancellationRequested();
            int left=leading && first>=14 ? (first-7)*hop : 0;
            int right=trailing && frames-1-last>=14 ? (last+8)*hop : x.Length;
            if(right<=left || left==0 && right==x.Length)return x;
            var result=new float[right-left];Array.Copy(x,left,result,0,result.Length);
            int fade=Math.Min(rate/200,result.Length/2);
            for(int i=0;i<fade;i++)
            {
                float t=(float)(.5-.5*Math.Cos(Math.PI*i/Math.Max(1,fade-1)));
                if(left>0)result[i]*=t;
                if(right<x.Length)result[result.Length-1-i]*=t;
            }
            return result;
        }

        internal static SpeechAudio119 Apply(SpeechAudio119 audio,string model,string profile,
            string text,int emotion,CancellationToken token)
        {
            bool pocket=model=="pocketkokoro.engine",reverb=model=="reverb.engine";
            bool longForm=pocket || reverb;
            int rate=audio.SampleRate;
            if(rate<8000 || rate>96000 || audio.Samples.Length<rate/4)return audio;
            token.ThrowIfCancellationRequested();
            float[] x=(float[])audio.Samples.Clone();
            if(longForm)
            {
                // Estimate the balance from the whole utterance. Only cut bands
                // that dominate the signal; avoid boosting noise or clipping.
                double total=0,low=0,high=0,lp=0,slow=0;
                double loA=1-Math.Exp(-2*Math.PI*280/rate);
                double hiA=1-Math.Exp(-2*Math.PI*3200/rate);
                for(int i=0;i<x.Length;i++)
                {
                    if((i&8191)==0)token.ThrowIfCancellationRequested();
                    double v=x[i];lp+=loA*(v-lp);slow+=hiA*(v-slow);
                    total+=v*v;low+=lp*lp;high+=(v-slow)*(v-slow);
                }
                if(reverb && total>1e-8 && high/total>0.075)
                    HighShelf(x,rate,3200,-Math.Min(3, (high/total-0.075)*35),token);
                if(total>1e-8 && low/total>(pocket?0.34:0.40))
                {
                    // A positive high shelf plus a fixed attenuation gives
                    // a low shelf without adding gain to the rest of the signal.
                    double cut=pocket?Math.Min(3.5,(low/total-0.34)*16):Math.Min(2,(low/total-0.40)*8);
                    HighShelf(x,rate,280,cut,token);
                    float gain=(float)Math.Pow(10,-cut/20);
                    for(int i=0;i<x.Length;i++)x[i]*=gain;
                }
                var filtered=SpeechDenoiser119.Apply(
                    new SpeechAudio119(x,rate,audio.IsNormalized,audio.PauseAfterMs),token,pocket?50:65);
                x=filtered.Samples;
                if(pocket && rate>=16000)
                {
                    HighShelf(x,rate,1900,1.5,token);
                    float peak=0;
                    foreach(float sample in x)peak=Math.Max(peak,Math.Abs(sample));
                    if(peak>0.98f)for(int i=0;i<x.Length;i++)x[i]*=0.98f/peak;
                }
                // Preserve Reverb's original timing and sentence gaps.
                if(reverb)return new SpeechAudio119(x,rate,audio.IsNormalized,audio.PauseAfterMs);
            }
            if(model=="scyllasband.engine" &&
                (profile=="scyllasband_ariadne" || profile=="scyllasband_felix"))
                ReduceHarshTreble(x,rate,token);
            if(!model.EndsWith(".onnx",StringComparison.OrdinalIgnoreCase))
                RemoveStrongOffset(x,rate,token);
            // Some worker WAVs start or end away from zero. A short ramp
            // prevents a discontinuity at the playback boundary.
            if(!model.EndsWith(".onnx",StringComparison.OrdinalIgnoreCase))
                FadeDiscontinuousEdges(x,rate);
            // Tone balance is model/voice dependent. Avoid automatic EQ based
            // on a single sentence; the rebuilt TinyTTS vocoder retains -6 dB.
            QuietAttenuation(x,rate,token);
            // Never trim a marked dramatic pause or paragraph break.
            if(text.IndexOf('…')<0 && !text.Contains("...") && text.IndexOf('\n')<0 && text.IndexOf('\r')<0)
                x=ShortenDigitalSilence(x,rate,token,
                    longForm ? .85 : 1.4,longForm ? .38 : .7);
            return new SpeechAudio119(x,rate,audio.IsNormalized,audio.PauseAfterMs);
        }

        private static void ReduceHarshTreble(float[] x,int rate,CancellationToken token)
            => HighShelf(x,rate,3200,-4.5,token);

        private static void HighShelf(float[] x,int rate,double frequency,double decibels,CancellationToken token)
        {
            if(rate<16000 || x.Length==0)return;
            double a=Math.Pow(10,decibels/40),w=2*Math.PI*frequency/rate;
            double c=Math.Cos(w),alpha=Math.Sin(w)*.5*
                Math.Sqrt((a+1/a)*(1/.75-1)+2);
            double beta=2*Math.Sqrt(a)*alpha;
            double a0=(a+1)-(a-1)*c+beta;
            double b0=a*((a+1)+(a-1)*c+beta)/a0;
            double b1=-2*a*((a-1)+(a+1)*c)/a0;
            double b2=a*((a+1)+(a-1)*c-beta)/a0;
            double a1=2*((a-1)-(a+1)*c)/a0;
            double a2=((a+1)-(a-1)*c-beta)/a0;
            double z1=x[0]*(1-b0),z2=x[0]*(b2-a2);
            for(int i=0;i<x.Length;i++)
            {
                if((i&8191)==0)token.ThrowIfCancellationRequested();
                double input=x[i],output=b0*input+z1;
                z1=b1*input-a1*output+z2;z2=b2*input-a2*output;
                x[i]=(float)output;
            }
        }

        private static void RemoveStrongOffset(float[] x,int rate,CancellationToken token)
        {
            double sum=0,energy=0;
            foreach(float sample in x){sum+=sample;energy+=(double)sample*sample;}
            double mean=sum/x.Length, rms=Math.Sqrt(energy/x.Length);
            // Avoid filtering normal speech for tiny finite-window averages.
            if(Math.Abs(mean)<0.01 || Math.Abs(mean)<0.12*rms)return;
            double pole=Math.Exp(-2*Math.PI*35/rate);
            double gain=(1+pole)/2, previousInput=x[0], previousOutput=0;
            x[0]=0;
            for(int i=1;i<x.Length;i++)
            {
                if((i&8191)==0)token.ThrowIfCancellationRequested();
                double input=x[i];
                double output=gain*(input-previousInput)+pole*previousOutput;
                x[i]=(float)output;
                previousInput=input;previousOutput=output;
            }
        }

        private static void FadeDiscontinuousEdges(float[] x,int rate)
        {
            int count=Math.Min(rate/200,x.Length/2); // at most 5 ms
            if(count<2)return;
            bool start=Math.Abs(x[0])>0.015f;
            bool end=Math.Abs(x[x.Length-1])>0.015f;
            for(int i=0;i<count && (start || end);i++)
            {
                float t=(float)(0.5-0.5*Math.Cos(Math.PI*i/(count-1)));
                if(start)x[i]*=t;
                if(end)x[x.Length-1-i]*=t;
            }
        }

        private static void QuietAttenuation(float[] x,int rate,CancellationToken token)
        {
            int hop=Math.Max(1,rate/100),frames=x.Length/hop;
            if(frames<30)return;
            var rms=new double[frames];
            for(int f=0;f<frames;f++)
            {
                double sum=0;int start=f*hop;
                for(int j=0;j<hop;j++)sum+=(double)x[start+j]*x[start+j];
                rms[f]=Math.Sqrt(sum/hop);
            }
            var ordered=(double[])rms.Clone();Array.Sort(ordered);
            double floor=ordered[frames/10];
            if(floor<.00032 || floor>.032)return;
            double threshold=Math.Min(.04,floor*1.6);
            int at=0;
            while(at<frames)
            {
                token.ThrowIfCancellationRequested();
                if(rms[at]>threshold){at++;continue;}
                int begin=at;while(at<frames && rms[at]<=threshold)at++;
                // Keep 80 ms around speech and fade into the quiet region.
                int from=(begin+8)*hop,to=Math.Min(x.Length,(at-8)*hop),fade=rate/40;
                if(to-from<rate/20)continue;
                for(int i=from;i<to;i++)
                {
                    double blend=Math.Min(1,Math.Min(i-from,to-1-i)/(double)Math.Max(1,fade));
                    x[i]*=(float)(1-.5*blend);
                }
            }
        }

        private static float[] ShortenDigitalSilence(float[] x,int rate,CancellationToken token,
            double minimumSeconds,double retainedSeconds)
        {
            int hop=Math.Max(1,rate/50),frames=x.Length/hop;
            var cuts=new List<(int Start,int End)>();
            bool Quiet(int frame)
            {
                int start=frame*hop;
                for(int j=0;j<hop;j++)if(Math.Abs(x[start+j])>.001f)return false;
                return true;
            }
            for(int f=0;f<frames;)
            {
                token.ThrowIfCancellationRequested();
                if(!Quiet(f)){f++;continue;}
                int begin=f;while(f<frames && Quiet(f))f++;
                // Only shorten internal, almost silent runs.
                if(begin>5 && f<frames-5 && (f-begin)*hop>rate*minimumSeconds)
                {
                    int mid=(begin+f)/2*hop,half=(f-begin)*hop/2;
                    int remove=half*2-(int)(rate*retainedSeconds);
                    if(remove>0)cuts.Add((mid-remove/2,mid+remove-remove/2));
                }
            }
            if(cuts.Count==0)return x;
            var result=new List<float>(x.Length);int pos=0;
            foreach(var cut in cuts){for(;pos<cut.Start;pos++)result.Add(x[pos]);pos=cut.End;}
            for(;pos<x.Length;pos++)result.Add(x[pos]);
            return result.ToArray();
        }
    }
}
