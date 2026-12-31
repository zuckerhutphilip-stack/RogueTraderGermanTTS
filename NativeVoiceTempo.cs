using System;

namespace RogueTraderGermanTTS
{
    // Waveform-similarity overlap-add for engines without a duration parameter.
    internal static class NativeVoiceTempo
    {
        internal static float[] Stretch(float[] input, int rate, float speed)
        {
            int hop = rate / 50;
            int search = rate / 100;
            int length = (int)Math.Round(input.Length / speed);
            if (Math.Min(input.Length,length) < 3*hop || speed==1f) return input;
            var output = new float[length];
            Array.Copy(input,output,2*hop);
            for (int pos=hop; pos+hop<length; pos+=hop)
            {
                int count=Math.Min(2*hop,length-pos);
                int target=Math.Min(input.Length-count,(int)Math.Round(pos*speed));
                int start=Math.Max(0,target-search);
                int end=Math.Min(input.Length-count,target+search);
                int best=target;
                double maxScore=double.NegativeInfinity;
                for (int k=start;k<=end;k+=2)
                {
                    double dot=0, energy=1e-12;
                    for (int n=0;n<hop;n+=4)
                    {
                        float a=output[pos+n], b=input[k+n];
                        dot+=a*b;
                        energy+=a*a+b*b;
                    }
                    double score=2*dot/energy-0.01*Math.Abs(k-target)/search;
                    if(score>maxScore){best=k;maxScore=score;}
                }
                for(int n=0;n<hop;n++)
                    output[pos+n]+=(input[best+n]-output[pos+n])*n/hop;
                Array.Copy(input,best+hop,output,pos+hop,count-hop);
            }
            return output;
        }
    }
}
