using System;
using System.IO;
using UnityEngine;

public sealed partial class SakikoMotion {
    // The visible note slots in Special run from cell 110 through 378.
    const float NoteOn=110f/30,NoteOff=379f/30;
    AudioClip recordAudio;
    AudioSource recordPlayer;
    bool trackChecked,trackStarted;
    float lastRecordTime=-1;
    DateTime trackStamp;

    // Optional local stereo/mono PCM. Never change the game's music bus.
    static AudioClip ReadRecord(string path){
        using(var r=new BinaryReader(File.OpenRead(path))){
            var s=r.BaseStream;
            if(r.ReadUInt32()!=0x46464952)throw new InvalidDataException("RIFF");
            r.ReadUInt32();
            if(r.ReadUInt32()!=0x45564157)throw new InvalidDataException("WAVE");
            int channels=0,rate=0;
            while(s.Length-s.Position>=8){
                uint tag=r.ReadUInt32(),bytes=r.ReadUInt32();
                long end=s.Position+bytes;
                if(end>s.Length)throw new InvalidDataException("WAV length");
                if(tag==0x20746d66){
                    if(bytes<16||r.ReadUInt16()!=1)throw new InvalidDataException("Use 16-bit PCM");
                    channels=r.ReadUInt16();rate=r.ReadInt32();r.ReadUInt32();r.ReadUInt16();
                    if(channels<1||channels>2||rate<8000||rate>96000||r.ReadUInt16()!=16)
                        throw new InvalidDataException("Use mono/stereo 16-bit PCM");
                }else if(tag==0x61746164&&channels>0){
                    int count=(int)Math.Min(bytes/(2*channels),Math.Ceiling(rate*(NoteOff-NoteOn)));
                    if(count<1)throw new InvalidDataException("Empty WAV");
                    var pcm=new short[count*channels];
                    var data=r.ReadBytes(2*pcm.Length);
                    Buffer.BlockCopy(data,0,pcm,0,2*pcm.Length);
                    var samples=new float[pcm.Length];
                    for(int j=0;j<pcm.Length;j++)samples[j]=pcm[j]/32768f;
                    var clip=AudioClip.Create("Sakiko | Local record",count,channels,rate,false);
                    if(clip.SetData(samples,0))return clip;
                    Destroy(clip);throw new InvalidDataException("PCM import");
                }
                s.Position=end+(bytes&1);
            }
            throw new InvalidDataException("Missing WAV data");
        }
    }
    void StopRecord(){
        if(trackStarted&&recordPlayer)recordPlayer.Stop();
        lastRecordTime=-1;trackStarted=trackChecked=false;
    }
    void RecordSound(float t){
        try{
            if(t<lastRecordTime)StopRecord();
            lastRecordTime=t;
            if(!trackChecked){
                trackChecked=true;
                string file=Path.Combine(BepInEx.Paths.ConfigPath,"SakikoMotion","Gramophone.wav");
                if(!File.Exists(file)){if(recordAudio)Destroy(recordAudio);recordAudio=null;return;}
                DateTime stamp=File.GetLastWriteTimeUtc(file);
                if(!recordAudio||stamp!=trackStamp){
                    if(recordAudio)Destroy(recordAudio);
                    recordAudio=null;
                    recordAudio=ReadRecord(file);trackStamp=stamp;
                }
                if(!recordPlayer){
                    recordPlayer=gameObject.AddComponent<AudioSource>();
                    recordPlayer.playOnAwake=false;recordPlayer.spatialBlend=0;recordPlayer.loop=false;
                }
            }
            if(!recordAudio||!recordPlayer||t<NoteOn)return;
            float elapsed=t-NoteOn,remaining=Math.Min(NoteOff-NoteOn,recordAudio.length)-elapsed;
            if(remaining<=0){
                if(trackStarted)recordPlayer.Stop();
                trackStarted=false;return;
            }
            if(!trackStarted){
                recordPlayer.clip=recordAudio;recordPlayer.time=elapsed;recordPlayer.volume=0;
                recordPlayer.Play();trackStarted=true;
            }
            recordPlayer.pitch=Mathf.Clamp(Time.timeScale,0,2);
            if(Mathf.Abs(recordPlayer.time-elapsed)>.12f)recordPlayer.time=elapsed;
            recordPlayer.volume=.52f*Mathf.SmoothStep(0,1,elapsed/.18f)*Mathf.SmoothStep(0,1,remaining/.58f);
        }catch(Exception e){
            StopRecord();trackChecked=true;
            if(recordAudio)Destroy(recordAudio);recordAudio=null;
            Logger.LogWarning("Playing silent Special. "+e.Message);
        }
    }
}
