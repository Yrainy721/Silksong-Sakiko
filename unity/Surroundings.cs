using System;
using UnityEngine;
using Sakiko.Live;
using Sample=Sakiko.Live.Input;

public sealed partial class SakikoMotion {
    // Read the regions already tracked by the game. Do not create extra
    // player triggers or walk every object in the room.
    int sceneryRoom=-1;
    float nextWeather,nextEdge,lastFacing;
    bool ledgeSeen,sceneryWarning;
    AmbientCue weather;
    readonly RaycastHit2D[] groundSamples=new RaycastHit2D[6];

    static bool IsRainingHere(){
        var regions=RainVibrationRegion.rainVibrationRegions;
        if(regions!=null)for(int i=0;i<regions.Count;i++){
            // The native player trigger enables the region on Enter and
            // disables it on Exit, independently of controller vibration.
            var region=regions[i];
            if(region&&region.isActiveAndEnabled)return true;
        }
        return false;
    }
    float LocalWind(){
        float x=0;
        foreach(var area in UmbrellaWindRegion.EnumerateActiveRegions()){
            if(!area||!area.isActiveAndEnabled||!area.IsInside)continue;
            var objects=area.insideObjectsList;
            for(int i=0;i<objects.Count;i++){
                var obj=objects[i];
                if(!obj||!(obj==hero.gameObject||obj.transform.IsChildOf(hero.transform)))continue;
                float v=area.SpeedX;
                if(Mathf.Abs(v)>Mathf.Abs(x))x=v;
                break;
            }
        }
        return Mathf.Clamp(x/10f,-1,1);
    }
    bool FloorBelow(Vector2 p,float depth,ContactFilter2D solids){
        int hits=Physics2D.Raycast(p,Vector2.down,solids,groundSamples,depth);
        for(int i=0;i<hits;i++)if(groundSamples[i].normal.y>.47f)return true;
        return false;
    }
    bool OpenDrop(float face){
        var ground=new ContactFilter2D();
        ground.SetLayerMask(1<<(int)GlobalEnums.PhysLayers.TERRAIN);
        ground.useTriggers=false;
        Bounds box=hero.Bounds;
        Vector2 feet=new Vector2(box.center.x,box.min.y+.27f);
        float reach=Mathf.Clamp(box.extents.x+.47f,.69f,1.08f);
        // Require support, two clear probes beyond the toe, and an open
        // sightline. Ignore triggers, shallow steps and narrow seams.
        if(!FloorBelow(feet,.64f,ground))return false;
        Vector2 forward=new Vector2(face,0);
        if(Physics2D.Raycast(feet+Vector2.up*.23f,forward,ground,groundSamples,reach+.44f)>0)return false;
        return !FloorBelow(feet+forward*reach,1.72f,ground)&&
               !FloorBelow(feet+forward*(reach+.44f),2.06f,ground);
    }
    void ReadSurroundings(ref Sample u){
        if(u.air&&(u.clip.kind==Act.SilkRush||u.clip.kind==Act.Volley||actor.FollowingCast)){
            // A short terrain probe only during a cast and its exit. Keep
            // the original transform, collider, velocity and landing events.
            var terrain=new ContactFilter2D();
            terrain.SetLayerMask(1<<(int)GlobalEnums.PhysLayers.TERRAIN);
            terrain.useTriggers=false;
            Bounds bounds=hero.Bounds;
            Vector2 origin=new Vector2(bounds.center.x,bounds.min.y+.18f);
            int count=Physics2D.Raycast(origin,Vector2.down,terrain,groundSamples,1.62f);
            float gap=1.44f;
            for(int i=0;i<count;i++)if(groundSamples[i].normal.y>.47f)
                gap=Mathf.Min(gap,Mathf.Max(0,groundSamples[i].distance-.18f));
            u.castGap=gap;
        }
        if(!u.attention.live){sceneryRoom=-1;return;}
        try{
            if(sceneryRoom!=u.attention.room){
                sceneryRoom=u.attention.room;nextWeather=nextEdge=0;ledgeSeen=false;
                weather=new AmbientCue();
            }
            float now=Time.time;
            if(now>=nextWeather){
                nextWeather=now+.115f;
                weather.rain=IsRainingHere();
                weather.flow=LocalWind();
            }
            weather.windy=hero.cState.inWindRegion;
            weather.column=hero.cState.inUpdraft;
            weather.immersed=hero.cState.swimming;
            bool quiet=u.canIdle&&!u.air&&hero.cState.onGround&&!u.attention.threat&&
                (u.clip.name=="Idle"||u.clip.name=="Idle Windy")&&
                Mathf.Abs(u.vx)<.16f&&Mathf.Abs(u.vy)<.35f&&!panel;
            if(!quiet){ledgeSeen=false;nextEdge=0;}
            else if(now>=nextEdge||u.face!=lastFacing){
                nextEdge=now+.21f;lastFacing=u.face;
                ledgeSeen=OpenDrop(u.face);
            }
            weather.edge=ledgeSeen;u.ambient=weather;
        }catch(Exception e){
            if(!sceneryWarning){sceneryWarning=true;Logger.LogWarning("Environment cue skipped. "+e.Message);}
        }
    }
}
