using System;
using System.IO;

namespace Sakiko.Voices {
    // Small non-streaming clips. Trim only quiet outer margins, never pauses in a line.
    internal static class VoiceSamples {
        internal static float[] Prepare(float[] pcm,int rate,int channels,Part part){
            if(channels<1||channels>2||rate<8000||rate>96000||pcm.Length%channels!=0||
                pcm.Length>rate*channels*(part==Part.Story?15:8)||pcm.Length==0)throw new InvalidDataException("clip format");
            int frames=pcm.Length/channels;
            double peak=0;
            for(int i=0;i<pcm.Length;i++){
                if(float.IsNaN(pcm[i])||float.IsInfinity(pcm[i]))throw new InvalidDataException("invalid sample");
                peak=Math.Max(peak,Math.Abs(pcm[i]));
            }
            if(peak<.001)throw new InvalidDataException("silent audio");
            double threshold=Math.Max(.00065,peak*.012);
            int first=frames,last=0,window=Math.Max(1,rate/200);
            for(int f=0;f<frames;f+=window){
                int end=Math.Min(f+window,frames);
                double energy=0;
                for(int k=f*channels;k<end*channels;k++)energy+=pcm[k]*pcm[k];
                if(energy>threshold*threshold*(end-f)*channels){
                    first=Math.Min(first,f);last=end;
                }
            }
            if(last-first<rate/50)throw new InvalidDataException("too short or silent");
            first=Math.Max(0,first-rate*14/1000);last=Math.Min(frames,last+rate*37/1000);
            int count=last-first;
            if(count>rate*Slots.Limit[(int)part])throw new InvalidDataException("longer than "+Slots.Limit[(int)part]+" s");
            // Attenuate loud takes and short spikes. Do not raise quiet breaths
            // to the level of a full line or undo the local editor's gain.
            int span=Math.Max(1,rate*30/1000)*channels;
            span=Math.Min(span,count*channels);
            double sum=0,rolling=0,loudest=0;
            for(int i=first*channels;i<last*channels;i++){
                double square=pcm[i]*pcm[i];
                sum+=square;rolling+=square;
                if(i>=first*channels+span)rolling-=pcm[i-span]*pcm[i-span];
                loudest=Math.Max(rolling,loudest);
            }
            double limit=part==Part.Summon||part==Part.Encore?.254:.237;
            double trim=Math.Min(1,Math.Min(.75/peak,.106/Math.Max(.0001,Math.Sqrt(sum/(count*channels)))));
            trim=Math.Min(trim,limit/Math.Max(.0001,Math.Sqrt(loudest/span)));
            int ramp=Math.Max(1,rate/333);
            float[] result=new float[count*channels];
            for(int f=0;f<count;f++){
                double fade=Math.Min(1,Math.Min((double)f/ramp,(count-1-f)/(2.5*ramp)));
                fade=fade*fade*(3-2*fade);
                for(int c=0;c<channels;c++)
                    result[f*channels+c]=(float)(pcm[(first+f)*channels+c]*fade*trim);
            }
            return result;
        }
    }
}
