using System;
using System.IO;

namespace Sakiko.Voices {
    // Small non-streaming clips. Trim only quiet outer margins, never pauses in a line.
    internal static class VoiceSamples {
        internal static float[] Prepare(float[] pcm,int rate,int channels,Part part){
            if(channels<1||channels>2||rate<8000||rate>96000||pcm.Length%channels!=0||
                pcm.Length>rate*channels*8||pcm.Length==0)throw new InvalidDataException("clip format");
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
            double sum=0;
            for(int i=first*channels;i<last*channels;i++)sum+=pcm[i]*pcm[i];
            // Target a soft -20 dBFS, limit upward trim to +3 dB and peaks to -2 dBFS.
            double trim=Math.Min(1.412,Math.Min(.79/peak,.10/Math.Max(.0001,Math.Sqrt(sum/(count*channels)))));
            int ramp=Math.Max(1,rate/333);
            float[] result=new float[count*channels];
            for(int f=0;f<count;f++){
                double fade=Math.Min(1,Math.Min((double)f/ramp,(count-1-f)/(2.0*ramp)));
                for(int c=0;c<channels;c++)
                    result[f*channels+c]=(float)(pcm[(first+f)*channels+c]*fade*trim);
            }
            return result;
        }
    }
}
