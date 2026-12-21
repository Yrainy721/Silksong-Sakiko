using System;
using UnityEngine;
using Sakiko.Live;
using Cue=Sakiko.Live.Input;

public sealed partial class SakikoMotion {
    // If a controller temporarily plays a capture on the main body instead
    // of a room child, use exactly the same composition and restoration path.
    StandIn heldPlayer;
    bool ShowHeld(tk2dSprite s,MeshRenderer target,Clip track,int i,float fraction,float face,float dt){
        CaptureCell k=track.captures[i];
        if(k.mode==0||s.VertexColor.a==0)return Restore();
        if(heldPlayer==null||heldPlayer.native!=target||!heldPlayer.owned){
            Restore();
            if(target.forceRenderingOff)return false;
            if(heldPlayer==null||heldPlayer.native!=target){
                if(heldPlayer!=null)heldPlayer.Dispose();
                heldPlayer=new StandIn{native=target,body=s,view=new SceneView(bank,target)};
            }
        }
        var mat=target.sharedMaterial;
        if(!mat||!mat.HasProperty(main))return Restore();
        Cue u=new Cue{clip=track,frame=i+Math.Min(fraction,.9999f),face=-face*k.face,dt=dt};
        if(!heldPlayer.view.Draw(heldPlayer,u,mat,sheet,main,s.scale,Vector3.zero,s.VertexColor))return Restore();
        previous=false;shown=true;hidden=target;
        return true;
    }

    sealed partial class SceneView {
        MeshRenderer foreground;
        Mesh foregroundMesh;
        sealed class StripBuffer {
            public readonly Vector3[] positions=new Vector3[104],normals=new Vector3[104];
            public readonly Vector2[] uv=new Vector2[104];
            public readonly Color32[] tint=new Color32[104];
            public readonly int[] indices=new int[156];
            public readonly Vector2[] corners=new Vector2[4];
        }
        StripBuffer strips;
        // Reconstruct native UVs from all four corners. Unity can rotate
        // atlas entries; minU/minV is not necessarily the top-left texel.
        bool KeepForeground(StandIn s,CaptureCell c,Vector3 sc,Color32 dye){
            var d=s.body.CurrentSprite;
            if(d==null||d.positions==null||d.positions.Length!=4||d.uvs==null||d.uvs.Length!=4||
               Math.Abs(sc.x)<.0001f||Math.Abs(sc.y)<.0001f)return false;
            if(strips==null)strips=new StripBuffer();
            var z=strips;
            int seen=0;
            for(int i=0;i<4;i++){
                var v=d.positions[i];
                float x=v.x*64-c.top.x,y=-v.y*64-c.top.y;
                int slot=(x>c.span.x*.5f?1:0)+(y>c.span.y*.5f?2:0);
                if(Math.Abs(x-((slot&1)!=0?c.span.x:0))>.6f||
                   Math.Abs(y-((slot&2)!=0?c.span.y:0))>.6f)return false;
                z.corners[slot]=d.uvs[i];seen|=1<<slot;
            }
            if(seen!=15)return false;
            if(!foreground)foreground=NewLayer(s.native,"Sakiko | Native foreground",out foregroundMesh);
            int count=c.retained.Length,t=0;
            bool flip=sc.x*sc.y<0;
            for(int i=0;i<count;i++){
                var p=c.retained[i];
                z.positions[i]=new Vector3((c.top.x+c.span.x*p.x)*sc.x/64,
                                      -(c.top.y+c.span.y*p.y)*sc.y/64,d.positions[0].z*sc.z);
                z.uv[i]=Vector2.Lerp(Vector2.Lerp(z.corners[0],z.corners[1],p.x),
                                    Vector2.Lerp(z.corners[2],z.corners[3],p.x),p.y);
                z.normals[i]=Vector3.back;z.tint[i]=dye;
                if(i%4!=0)continue;
                int b=i+(flip?3:1),e=i+(flip?1:3);
                z.indices[t++]=i;z.indices[t++]=b;z.indices[t++]=i+2;
                z.indices[t++]=i;z.indices[t++]=i+2;z.indices[t++]=e;
            }
            foregroundMesh.Clear(true);
            foregroundMesh.SetVertices(z.positions,0,count);
            foregroundMesh.SetUVs(0,z.uv,0,count);foregroundMesh.SetColors(z.tint,0,count);
            foregroundMesh.SetNormals(z.normals,0,count);
            foregroundMesh.SetTriangles(z.indices,0,t,0,true);
            return true;
        }
        bool Compose(StandIn s,CaptureCell c,ref Vector3 size,ref Vector3 offset,Color32 dye){
            if(c.mode==0||!s.body)return false;
            if(c.retained!=null&&!KeepForeground(s,c,size,dye))return false;
            V o=c.Offset(pose);
            offset=new Vector3(o.x*size.x/64,-o.y*size.y/64,0);
            size.x*=-c.scale*c.face;size.y*=c.scale;
            return true;
        }
    }
}
