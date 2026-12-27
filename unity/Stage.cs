using System;
using UnityEngine;

namespace Sakiko.Live {
    // One dynamic draw call. Masks use posed polygons so the pupils and highlights
    // cannot spill onto the face. Same solver and UV points as the replay.
    internal sealed partial class Stage {
        const int Limit=5120;
        Vector3[] pos=new Vector3[Limit],norm=new Vector3[Limit];
        Color32[] color=new Color32[Limit];
        Vector2[] uv=new Vector2[Limit];
        int[] tri=new int[Limit*5];
        int np,ni;
        float sx,sy,displayX,displayY,cutHeight;
        bool cutAtSurface;
        Color32 ink;
        struct Cut {
            public V p,t;
            public Cut(V xy,V uv){p=xy;t=uv;}
            public static Cut Mix(Cut a,Cut b,float t){return new Cut(V.Mix(a.p,b.p,t),V.Mix(a.t,b.t,t));}
        }
        Cut[] b0=new Cut[48],b1=new Cut[48];
        public int TipVertex=-1,HandVertex=-1,IndexCount;
        public int HookEnd,FaceVertex;
        public Stage(){for(int i=0;i<Limit;i++)norm[i]=Vector3.back;}
        void Push(V p,V t){
            Emit(p,new V(t.x,t.y*Bank.BodyV));
        }
        void Emit(V p,V t){
            pos[np]=new Vector3((p.x+displayX)*sx,(p.y+displayY)*sy,0f);
            uv[np]=new Vector2(t.x,t.y);color[np++]=ink;
        }
        // Only spa sprites end at the waterline. Clip the triangle itself
        // and interpolate its texture coordinates, leaving ordinary water
        // transparent to the boots and floating skirt below the surface.
        int WaterEdge(int above,int below){
            Vector3 a=pos[above],b=pos[below];
            float t=(cutHeight-a.y)/(b.y-a.y);
            if(t<=0)return above;
            Vector2 p=uv[above],q=uv[below];
            pos[np]=new Vector3(M.Mix(a.x,b.x,t),cutHeight,0);
            uv[np]=new Vector2(M.Mix(p.x,q.x,t),M.Mix(p.y,q.y,t));
            color[np]=color[above];return np++;
        }
        void WetFace(int lone,int p,int q,bool loneAbove){
            if(loneAbove){
                int u=WaterEdge(lone,p),v=WaterEdge(lone,q);
                Face(lone,u,v);
            }else{
                int u=WaterEdge(p,lone),v=WaterEdge(q,lone);
                Face(p,q,v);Face(p,v,u);
            }
        }
        void Triangle(int a,int b,int c){
            if(cutAtSurface){
                bool x=(pos[a].y-cutHeight)*sy<=0,y=(pos[b].y-cutHeight)*sy<=0,z=(pos[c].y-cutHeight)*sy<=0;
                if(x!=y||x!=z){
                    if(y==z)WetFace(a,b,c,x);
                    else if(x==z)WetFace(b,c,a,y);
                    else WetFace(c,a,b,z);
                    return;
                }
                if(!x)return;
            }
            Face(a,b,c);
        }
        void Face(int a,int b,int c){
            Vector3 p=pos[a],q=pos[b],v=pos[c];
            float area=(q.x-p.x)*(v.y-p.y)-(q.y-p.y)*(v.x-p.x);
            if(Math.Abs(area)<1e-10f)return;
            tri[ni++]=a;
            if(area>0){tri[ni++]=c;tri[ni++]=b;}
            else{tri[ni++]=b;tri[ni++]=c;}
        }
        void Masked(Layer layer,Layer mask,bool ownAtlas=false){
            V[] poly=mask.xy;float sign=0;
            for(int j=0;j<poly.Length;j++)sign+=V.Cross(poly[j],poly[(j+1)%poly.Length]);
            sign=sign<0?-1:1;
            for(int i=0;i<layer.triangles.Length;i+=3){
                var src=b0;var dst=b1;int n=3;
                for(int k=0;k<3;k++){
                    int v=layer.triangles[i+k];
                    src[k]=new Cut(layer.xy[v],layer.points[v].uv);
                }
                for(int k=0;k<poly.Length&&n>=3;k++){
                    V a=poly[k],e=poly[(k+1)%poly.Length]-a;
                    int m=0;Cut prev=src[n-1];
                    float d=sign*V.Cross(e,prev.p-a);
                    for(int j=0;j<n;j++){
                        Cut next=src[j];float z=sign*V.Cross(e,next.p-a);
                        if((d<0)!=(z<0))dst[m++]=Cut.Mix(prev,next,d/(d-z));
                        if(z>=0)dst[m++]=next;
                        d=z;prev=next;
                    }
                    var tmp=src;src=dst;dst=tmp;n=m;
                }
                if(n<3)continue;
                int start=np;
                for(int j=0;j<n;j++){
                    if(ownAtlas)Emit(src[j].p,src[j].t);else Push(src[j].p,src[j].t);
                }
                for(int j=1;j<n-1;j++)Triangle(start,start+j,start+j+1);
            }
        }
        static byte Mul(byte a,byte b){return (byte)((a*b+127)/255);}
        // The gold cup turns towards the viewer as the point crosses the
        // centre. Only add its near ribs and socket. The untinted steel
        // and the far side of the basket still share the original mesh.
        void Cup(Motion state,Color32 tint,float weight){
            V along=V.Ray(state.DrawBearing,1);
            V center=state.wrist+along*(11+4*(1-weight));
            V cross=new V(-along.y,along.x)*16;
            V depth=along*(4+8*weight);
            V a=state.data.cupUV;float d=120f/1664;
            int k=np;
            ink=tint;ink.a=(byte)Math.Round(ink.a*weight);
            Push(center-cross-depth,a);Push(center+cross-depth,new V(a.x+d,a.y));
            Push(center+cross+depth,new V(a.x+d,a.y-d));Push(center-cross+depth,new V(a.x,a.y-d));
            Triangle(k,k+1,k+2);Triangle(k,k+2,k+3);
        }
        void Surface(Layer a,Color32 tint,bool rear=false){
            ink=new Color32(Mul(a.red,tint.r),Mul(a.green,tint.g),Mul(a.blue,tint.b),Mul(a.alpha,tint.a));
            int start=np;
            if(rear){
                // Rear UVs already address the packed upper strip. The
                // independent back skeleton uses slot 65 for its glove.
                if(a.id==65)HandVertex=start;
                for(int i=0;i<a.xy.Length;i++)Emit(a.xy[i],a.points[i].uv);
            }else{
                if(a.id==116)TipVertex=start;if(a.id==68)HandVertex=start;
                for(int i=0;i<a.xy.Length;i++)Push(a.xy[i],a.points[i].uv);
            }
            int[] w=a.triangles;
            for(int i=0;i<w.Length;i+=3)Triangle(start+w[i],start+w[i+1],start+w[i+2]);
        }
        // The atlas has a separate strip of triangles for the blade.
        // Its extension weights start at the socket (raw V 55.2). Send
        // those faces behind the hair and draw the rest at the normal
        // weapon slot, reusing the very same vertices along the seam.
        void SplitSteel(Layer part,Color32 tint,bool far){
            if(far){
                TipVertex=np;
                ink=new Color32(Mul(part.red,tint.r),Mul(part.green,tint.g),Mul(part.blue,tint.b),Mul(part.alpha,tint.a));
                for(int i=0;i<part.xy.Length;i++)Push(part.xy[i],part.points[i].uv);
            }
            int[] faces=part.triangles;
            for(int i=0;i<faces.Length;i+=3){
                int a=faces[i],b=faces[i+1],c=faces[i+2];
                bool edge=part.points[a].edge>0||part.points[b].edge>0||part.points[c].edge>0;
                if(edge==far)Triangle(TipVertex+a,TipVertex+b,TipVertex+c);
            }
        }
        public int PalmVertex=-1;
        void GuardArt(Motion state,Color32 tint,bool fingers){
            GuardCel cel=state.Painted;
            V left=fingers?state.Fist-new V(14,14):state.shoulder+cel.min;
            V right=left+(fingers?new V(28,28):cel.size);
            V a=fingers?cel.finger0:cel.uv0,b=fingers?cel.finger1:cel.uv1;
            ink=tint;int start=np;
            if(fingers)HandVertex=start;else PalmVertex=start;
            Push(left,a);Push(new V(right.x,left.y),new V(b.x,a.y));
            Push(right,b);Push(new V(left.x,right.y),new V(a.x,b.y));
            Triangle(start,start+1,start+2);Triangle(start,start+2,start+3);
        }
        // Lace belongs between the body and the near forearm. Both passes
        // stream the very same solved vertices, without stepping the rig twice.
        public enum Pass { Whole, BehindLace, InFrontOfLace, UnderRing, OverRing }
        public void Stream(Motion state,Mesh mesh,Vector3 size,Color32 tint,bool away,Pass pass=Pass.Whole){
            np=ni=0;PalmVertex=TipVertex=HandVertex=FaceVertex=-1;PageDigits=HangingDigits=HookEnd=0;
            bool rearArm=pass==Pass.UnderRing;
            if(rearArm||pass==Pass.OverRing)M.Check(state.OnRing,"split without ring");
            sx=-size.x*state.TurnWidth/64f;sy=-size.y/64f;
            displayX=state.WallShift+state.SkillOffset.x;displayY=state.Dip+state.BodyOffset+state.SkillOffset.y;
            if(state.BodyOpacity<1)tint.a=(byte)(tint.a*state.BodyOpacity);
            cutAtSurface=state.Spa;cutHeight=state.SurfaceLimit*sy;
            CaptureCell capture=state.Captured;
            bool hem=capture!=null&&capture.Partial,faceOnly=capture!=null&&capture.FaceOnly;
            if(capture!=null&&capture.stop<999){
                cutAtSurface=true;
                cutHeight=(state.head.y+displayY+capture.stop/capture.scale)*sy;
            }
            bool flint=pass==Pass.Whole&&capture==null&&state.ToolType==Act.Flint&&!away&&!state.Stowed;
            if(pass==Pass.Whole&&capture==null){
                Resonance(state,tint);
                if(!flint&&(state.ToolBeat>=0||state.ToolLoad>0))ToolWake(state,tint);
            }
            if(state.wings.open>0&&!rearArm)StageWings(state.DisplayWings,tint);
            var stack=state.stack;bool omit=away||state.Stowed,lyre=state.HasLyre,spread=state.SpreadPalm&&!state.FoldedHands;
            bool behind=!flint&&state.ToolType!=Act.Screw&&!omit&&state.BehindLocks&&pass==Pass.Whole&&!hem&&!state.BackVisible;
            bool underChin=!flint&&state.ToolType!=Act.Screw&&!behind&&!omit&&state.BelowChin&&pass==Pass.Whole;
            if(behind){
                if(capture==null)Accents(state,tint);
                SplitSteel(state.data.layers[116],tint,true);
            }
            // The bare arm is on the far side. Split at the metal only.
            // The curled fingers are behind the rest of her, even when
            // a ring is not available and the two passes are combined.
            if(state.OnRing){
                if(pass!=Pass.OverRing){
                    var far=state.data.layers;
                    Surface(far[44],tint);Surface(far[45],tint);Surface(far[51],tint);
                    RingPalm(state,tint);Surface(far[50],tint);
                }
                if(!rearArm){RingKnuckles(state,tint);HookEnd=np;}
            }
            if(!rearArm){
                if(hem)CaughtHem(state,tint);
                else if(state.BackVisible){
                    foreach(Layer a in state.data.rear.layers)Surface(a,tint,true);
                }else for(int j=0;j<stack.Length;j++){
                    Layer a=stack[j];if(a.isMask)continue;
                    if(faceOnly&&!(a.id==12||a.id==23||(a.id>=74&&a.id<=113)))continue;
                    if(pass==Pass.BehindLace||pass==Pass.InFrontOfLace){
                        bool sleeve=a.id==61||a.id==68||a.id==69;
                        if(sleeve!=(pass==Pass.InFrontOfLace))continue;
                    }
                    if(a.id==110&&state.Mouth>.08f)a=state.data.layers[120];
                    // Reinsert the raised arm in front of the lowered lace.
                    // Both fabric pinching surfaces yield to the matched grasp.
                    if((lyre||state.FoldedHands||state.HandsBusy||state.ReadingMap)&&(a.id==45||a.id==18||a.id==50||a.id==21))continue;
                    if(state.OnRing&&(a.id==44||a.id==45||a.id==51||a.id==18||a.id==21||a.id==50))continue;
                    // The high cut passes under the chin. Keep the same
                    // gloved arm and its cuff in front, with no duplicate blade.
                    // Luminous inlays follow the blade's depth, under its steel,
                    // the painted fingers and the raised lip of the basket.
                    // Flint: body, bare forearm and open fingers, glow, steel, glove.
                    // Keep the fingers in this pass even when the sword is mirrored.
                    if(flint&&a.id==116){
                        if(spread){
                            Surface(state.data.layers[45],tint);
                            Surface(state.data.layers[0],tint);
                            for(int k=7;k<=11;k++)Surface(state.data.layers[k],tint);
                            Surface(state.data.layers[50],tint);
                        }
                        ToolWake(state,tint);
                    }
                    if(behind&&a.id==116){SplitSteel(a,tint,false);continue;}
                    if(a.id==(underChin?78:116)&&!omit&&pass==Pass.Whole&&capture==null)
                        Accents(state,tint);
                    if(underChin){
                        if(a.id==116)continue;
                        if(a.id==78)Surface(state.data.layers[116],tint);
                    }
                    if(a.id==78)FaceVertex=np;
                    if(spread){
                        bool wet=state.Wading;
                        if(a.id==18||a.id==21||a.id==45||(wet||flint)&&a.id==50)continue;
                        // At rest beside the hip the cloth hides this hand.
                        // Lay the forearm over the panels, under the bodice.
                        if(!flint&&a.id==(wet?55:50)){
                            Surface(state.data.layers[45],tint);
                            Surface(state.data.layers[0],tint);
                            for(int k=7;k<=11;k++)Surface(state.data.layers[k],tint);
                            if(wet)Surface(state.data.layers[50],tint);
                        }
                    }
                    if(state.Painted!=null){
                        // Back to front: sleeve and palm, original hilt, curled
                        // fingertips and thumb. Facing is applied by Emit only.
                        if(a.id==116)GuardArt(state,tint,false);
                        if(a.id==60||a.id==70||a.id==61||a.id==69)continue;
                        if(a.id==68){GuardArt(state,tint,true);continue;}
                    }
                    if(a.id==68&&(state.Wading||state.StormHands||state.OpenThrow)){
                        HandVertex=np;
                        // Thumb, palm, little finger through index, in the
                        // original order of the near gloved hand. No sword fist.
                        for(int k=62;k<=67;k++)Surface(state.data.layers[k],tint);
                        continue;
                    }
                    if(a.id==68&&capture!=null&&capture.Goo)BindingGoo(state,tint);
                    if(a.id==68&&state.Stitching)SewThread(state,tint);
                    if(a.id==68&&state.HasTool)CombatProp(state,tint);
                    if(a.id==68&&state.HoldingDice>.05f)Die(state,tint);
                    if(a.id==116&&omit){
                        if(state.HandsBusy||state.ReadingMap){
                            HandProp(state,tint);
                        }else if(state.FoldedHands){
                            // Fold both hands in front of the bodice. Leave silk
                            // strands, flashes and their timing to the game.
                            Surface(state.data.layers[45],tint);
                            if(state.StormHands){
                                Surface(state.data.layers[0],tint);
                                for(int k=7;k<=11;k++)Surface(state.data.layers[k],tint);
                                Surface(state.data.layers[50],tint);
                            }else{
                                Surface(state.data.layers[18],tint);
                                Surface(state.data.layers[50],tint);
                                Surface(state.data.layers[21],tint);
                            }
                        }else if(state.Stowed)Props(state,tint);
                        continue;
                    }
                    if(a.mask!=0){
                        ink=new Color32(Mul(a.red,tint.r),Mul(a.green,tint.g),Mul(a.blue,tint.b),Mul(a.alpha,tint.a));
                        if((a.id==97||a.id==103)&&state.EyeShine>.01f){
                            float warmth=state.EyeShine;
                            ink=new Color32(tint.r,Mul(tint.g,(byte)(255-18*warmth)),Mul(tint.b,(byte)(255-116*warmth)),tint.a);
                        }
                        Masked(a,state.data.layers[a.mask]);continue;
                    }
                    Surface(a,tint);
                    if(a.id==116&&state.ToolType==Act.Screw&&!omit&&pass==Pass.Whole)
                        Corkscrew(state,tint,true);
                    if(a.id==69&&!omit&&pass==Pass.Whole&&state.CupWeight>.005f)
                        Cup(state,tint,state.CupWeight);
                }
            }
            if(!rearArm&&capture!=null&&!hem)CaptiveFront(state,tint);
            M.Check(ni>0&&(omit?TipVertex<0:TipVertex>=0)&&
                (hem||faceOnly||(rearArm||pass==Pass.BehindLace?HandVertex<0:HandVertex>TipVertex)),"incomplete mesh");
            Upload(mesh);
        }
        void Upload(Mesh mesh){
            mesh.Clear(true);
            mesh.SetVertices(pos,0,np);mesh.SetUVs(0,uv,0,np);
            mesh.SetColors(color,0,np);mesh.SetNormals(norm,0,np);
            mesh.SetTriangles(tri,0,ni,0,false);
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(18f,18f,1f));
            IndexCount=ni;
        }
    }
}
