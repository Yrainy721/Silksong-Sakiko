using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using Sakiko.Live;

namespace Sakiko.Live {
    // One independent 334-bone base animation, sampled as deforming meshes.
    // No Unity animation state or additional renderer owns the player.
    internal sealed class ListeningClip {
        internal Texture2D sheet;
        internal readonly Layer[] parts;
        internal readonly int[] offsets;
        internal readonly byte[][] order;
        readonly short[] xy;
        readonly byte[] colors;
        readonly float[] tilt,closed;
        readonly int stride;
        internal ListeningClip(){
            byte[] image,raw;
            using(var stream=typeof(ListeningClip).Assembly.GetManifestResourceStream("Sakiko.Special"))
            using(var r=new BinaryReader(stream)){
                M.Check(r.ReadInt32()==0x314c4b53,"Special header");
                int png=r.ReadInt32(),size=r.ReadInt32();
                M.Check(png>1024&&png<2000000&&size>0&&size<16000000,"Special size");
                image=r.ReadBytes(png);raw=new byte[size];
                using(var deflate=new DeflateStream(stream,CompressionMode.Decompress)){
                    for(int i=0;i<size;){
                        int take=deflate.Read(raw,i,size-i);
                        if(take==0)throw new EndOfStreamException("Special data");
                        i+=take;
                    }
                }
            }
            using(var r=new BinaryReader(new MemoryStream(raw,false))){
                int frames=r.ReadUInt16();stride=r.ReadUInt16();int count=r.ReadByte();
                M.Check(frames==584&&stride<8000&&count>0,"Special timing");
                parts=new Layer[count];offsets=new int[count];
                int end=0;
                for(int id=0;id<count;id++){
                    int n=r.ReadUInt16(),t=r.ReadUInt16(),mask=r.ReadByte();
                    M.Check(n>0&&n<400&&t%3==0&&mask<=id,"Special shape");
                    var a=parts[id]=new Layer(n,t);
                    a.mask=mask;offsets[id]=end;end+=2*n;
                    for(int k=0;k<n;k++)a.points[k].uv=V.Read(r);
                    for(int k=0;k<t;k++)a.triangles[k]=r.ReadUInt16();
                }
                M.Check(end==stride,"Special vertex stride");
                order=new byte[frames][];tilt=new float[frames];closed=new float[frames];
                xy=new short[stride*frames];colors=new byte[frames*count*4];
                for(int f=0;f<frames;f++){
                    tilt[f]=r.ReadSingle();closed[f]=r.ReadByte();
                    var list=order[f]=new byte[r.ReadByte()];
                    for(int i=0;i<list.Length;i++){
                        int id=list[i]=r.ReadByte();
                        M.Check(id<count,"Special slot");
                        r.Read(colors,(f*count+id)*4,4);
                    }
                    int start=f*stride;
                    var src=r.BaseStream;
                    Buffer.BlockCopy(raw,(int)src.Position,xy,start*2,stride*2);
                    src.Position+=stride*2;
                    if(f!=0)for(int j=start;j<start+stride;j++)xy[j]=unchecked((short)(xy[j]+xy[j-stride]));
                }
                M.Check(r.BaseStream.Position==raw.Length,"Special tail");
            }
            sheet=new Texture2D(2,2,TextureFormat.RGBA32,false);
            sheet.name="Sakiko | Gramophone";sheet.hideFlags=HideFlags.HideAndDontSave;
            if(!ImageConversion.LoadImage(sheet,image,true)||sheet.width!=736||sheet.height!=736){
                UnityEngine.Object.Destroy(sheet);throw new InvalidDataException("Special atlas");
            }
            sheet.wrapMode=TextureWrapMode.Clamp;sheet.filterMode=FilterMode.Bilinear;
        }
        internal byte[] Sample(Motion actor){
            float time=M.Clamp(actor.RecordTime*30,0,583);
            int f=(int)time,g=Math.Min(583,f+1);
            float u=time-f;
            actor.RecordPitch=M.Mix(tilt[f],tilt[g],u);
            actor.RecordLids=M.Mix(closed[f],closed[g],u);
            foreach(int id in order[f]){
                Layer a=parts[id];
                int c=(f*parts.Length+id)*4,d=(g*parts.Length+id)*4;
                float mix=colors[d+3]==0?0:u;
                a.red=(byte)M.Mix(colors[c],colors[d],mix);
                a.green=(byte)M.Mix(colors[c+1],colors[d+1],mix);
                a.blue=(byte)M.Mix(colors[c+2],colors[d+2],mix);
                a.alpha=(byte)M.Mix(colors[c+3],colors[d+3],mix);
                int k=f*stride+offsets[id],j=g*stride+offsets[id];
                for(int i=0;i<a.xy.Length;i++,k+=2,j+=2){
                    // Preserve the base rig's fixed ground plane even when
                    // the chair appears and the feet cross above the floor.
                    a.xy[i]=new V(M.Mix(xy[k],xy[j],mix)*.016f,
                        98.25f+M.Mix(xy[k+1],xy[j+1],mix)*.016f);
                }
            }
            return order[f];
        }
    }
    internal sealed partial class Stage {
        internal void Listen(ListeningClip clip,Motion actor,Mesh mesh,Vector3 size,Color32 tint){
            np=ni=0;PalmVertex=TipVertex=HandVertex=FaceVertex=-1;
            PageDigits=HangingDigits=HookEnd=0;cutAtSurface=false;
            sx=-size.x/64f;sy=-size.y/64f;displayX=0;displayY=actor.BodyOffset;
            foreach(int id in clip.Sample(actor)){
                Layer a=clip.parts[id];
                if(a.triangles.Length==0)continue;
                if(a.mask==0)Surface(a,tint,true);
                else{
                    ink=new Color32(Mul(a.red,tint.r),Mul(a.green,tint.g),Mul(a.blue,tint.b),Mul(a.alpha,tint.a));
                    Masked(a,clip.parts[a.mask-1],true);
                }
            }
            Upload(mesh);
        }
    }
}
