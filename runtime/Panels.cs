using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        static readonly int[] panels={14,15,17,22,24,25,26,27,28,29,30,31,32,33};
        static readonly int[] folds={12,13,14,15,17,19,20,22,23,24,25,52,53,54,56,81};
        V lastRim;
        float turnAngle,turnFold,turnAge,turnDrag;
        static V Rim(V[] panel){return (panel[8]+panel[15])*.5f;}
        // Preserve the screen direction of the trailing skirt across the
        // instantaneous native facing change, then swing around the belt.
        // The narrow train swings through depth under the opaque back layer.
        void SettlePanels(Input u,V center,float dt,bool init){
            bool turn=!init&&before.face*u.face<0;
            V[] cloth=data.layers[22].xy;
            if(init||Pitched){
                turnAngle=turnFold=turnDrag=0;turnAge=1;
            }else if(turn){
                float activity=M.Smooth(Math.Max(Math.Max(Math.Abs(u.vx),Math.Abs(before.vx)),Math.Abs(hem)*.7f)/6f);
                V match=new V(-lastRim.x,lastRim.y);
                V arm=Rim(cloth)-center;
                // Split the offset into a small rotation and a lateral drag.
                // This keeps the upper seam and fringe upright even when the
                // kick-up and the facing change happen on the same frame.
                turnAngle=M.Clamp(.62f*M.Delta(arm.Bearing,match.Bearing),-22,22)*activity;
                V rotated=Mat.Rotate(new V(),turnAngle).XY(arm);
                turnDrag=M.Clamp((match.x-rotated.x)*activity/Math.Max(30,rotated.y),-.53f,.53f);
                turnFold=.57f*activity;
                turnAge=0;
            }else turnAge+=dt;
            if(turnAge<.19f){
                float ease=1-M.Smooth(turnAge/.19f);
                Mat swing=Mat.Rotate(center,turnAngle*ease);
                for(int i=0;i<panels.Length;i++){
                    V[] p=data.layers[panels[i]].xy;
                    for(int j=0;j<p.Length;j++){
                        V point=swing.XY(p[j]);
                        point.x+=turnDrag*ease*Math.Max(0,point.y-center.y);
                        p[j]=point;
                    }
                }
                V[] cord=data.layers[13].xy;
                float pivot=cord[0].x,scale=1-turnFold*ease;
                for(int j=0;j<cord.Length;j++)cord[j].x=pivot+(cord[j].x-pivot)*scale;
            }
            if(grounded&&!Pitched){
                // Project a grazing train onto the floor by bending from the
                // belt instead of shearing or cutting off its last ornament.
                V[] cord=data.layers[13].xy;
                V pivot=cord[0];float lift=0;
                for(int j=0;j<cord.Length;j++){
                    V p=cord[j];float extra=p.y-EaseLimit(p.y,Floor-2f+12*current.seat,4f);
                    lift=Math.Max(lift,extra/Math.Max(10,pivot.x-p.x));
                }
                if(lift>0){
                    float maxArc=M.Mix(100,17,current.seat);
                    Mat r=Mat.Rotate(pivot,Math.Min(lift*M.Deg,maxArc));
                    for(int j=1;j<cord.Length;j++)cord[j]=r.XY(cord[j]);
                }
                // Gather the scallops and hanging beads by one common amount.
                float limit=Floor-1.5f+10.5f*current.seat,lowest=0;
                for(int i=0;i<panels.Length;i++){
                    V[] p=data.layers[panels[i]].xy;
                    for(int j=0;j<p.Length;j++)lowest=Math.Max(lowest,p[j].y);
                }
                if(lowest>limit-5){
                    float scale=(EaseLimit(lowest,limit,5)-center.y)/Math.Max(1,lowest-center.y);
                    for(int i=0;i<panels.Length;i++){
                        V[] p=data.layers[panels[i]].xy;
                        for(int j=0;j<p.Length;j++)p[j].y=center.y+(p[j].y-center.y)*scale;
                    }
                }
            }
            if(current.bend>0){
                // Only gather below the held seam, including the normally
                // free front edge, which can brush the floor in a deep bow.
                for(int i=0;i<folds.Length;i++){
                    int id=folds[i];
                    if(id!=19&&id!=20&&id!=52&&id!=53&&id!=54)continue;
                    V[] points=data.layers[id].xy;
                    for(int j=0;j<points.Length;j++)points[j].y=EaseLimit(points[j].y,Floor-2,6);
                }
            }
            for(int i=0;i<folds.Length;i++)RelaxFaces(data.layers[folds[i]]);
            lastRim=Rim(cloth)-center;
        }
        // Positive signed area is the authored winding for these panels.
        // A small area barrier prevents the narrow pleats from turning inside
        // out where two driver chains meet. Each projection has zero net shift.
        static void RelaxFaces(Layer layer){
            V[] p=layer.xy;int[] order=layer.triangles;
            for(int pass=0;pass<3;pass++){
                bool changed=false;
                for(int i=0;i<order.Length;i+=3){
                    int a=order[i],b=order[i+1],c=order[i+2];
                    V u=p[b]-p[a],v=p[c]-p[a];
                    float area=V.Cross(u,v);
                    if(area>2.2f)continue;
                    V ga=new V(u.y-v.y,v.x-u.x),gb=new V(v.y,-v.x),gc=new V(-u.y,u.x);
                    float length=ga.x*ga.x+ga.y*ga.y+gb.x*gb.x+gb.y*gb.y+gc.x*gc.x+gc.y*gc.y;
                    float bias=(2.5f-area)/Math.Max(1,length);
                    p[a]+=ga*bias;p[b]+=gb*bias;p[c]+=gc*bias;
                    changed=true;
                }
                if(!changed)break;
            }
        }
    }
}
