using System;
using UnityEngine;
using Sakiko.Live;

// A carry cel sometimes includes both characters. Use the encounter's
// already loaded Lace-only drawing if the game's own Lace child is off.
// No original texture data is shipped, edited, or read back.
public sealed partial class SakikoMotion {
    sealed class CarryLayers {
        readonly MeshRenderer stock;
        readonly tk2dSprite owner;
        tk2dSprite local;
        MeshRenderer picture;
        tk2dSpriteCollectionData library;
        readonly int[] choices=new int[11];
        int slot;
        public CarryLayers(tk2dSprite source){
            owner=source;
            var child=source.transform.Find("Lace Dummy");
            if(child)stock=child.GetComponent<MeshRenderer>();
        }
        public void Clear(){
            if(picture)picture.enabled=false;
        }
        public void Dispose(){
            Clear();if(local)Destroy(local.gameObject);
        }
        bool Select(tk2dSpriteCollectionData collection,int number){
            if(!collection||collection.spriteDefinitions==null)return false;
            if(library!=collection){
                library=collection;
                for(int i=0;i<choices.Length;i++)choices[i]=-1;
                for(int i=0;i<library.spriteDefinitions.Length;i++){
                    var d=library.spriteDefinitions[i];
                    if(d==null||d.name==null)continue;
                    if(d.name=="ll_superjump_start_lace")choices[10]=i;
                    const string key="LL_superjump_Lace_over000";
                    if(d.name.Length==key.Length+1&&d.name.StartsWith(key,StringComparison.Ordinal)){
                        int j=d.name[key.Length]-'0';if(j>=0&&j<10)choices[j]=i;
                    }
                }
            }
            slot=choices[number];return slot>=0;
        }
        public bool Prepare(MeshRenderer body,CarryCell cell,out int order){
            order=body.sortingOrder;
            if(stock&&stock.enabled&&stock.gameObject.activeInHierarchy&&!stock.forceRenderingOff){
                if(stock.sortingLayerID==body.sortingLayerID)order=Math.Max(order,stock.sortingOrder);
                Clear();return true;
            }
            if(!Select(owner.Collection,cell.plate)){
                var alt=stock?stock.GetComponent<tk2dSprite>():null;
                if(!alt||!Select(alt.Collection,cell.plate))return false;
            }
            if(!local){
                var g=new GameObject("Sakiko | Native Lace foreground");
                g.layer=body.gameObject.layer;g.hideFlags=HideFlags.HideAndDontSave;
                g.transform.SetParent(owner.transform,false);
                local=tk2dSprite.AddComponent(g,library,slot);
                picture=g.GetComponent<MeshRenderer>();
            }
            if(local.Collection!=library||local.spriteId!=slot)local.SetSprite(library,slot);
            var sc=owner.scale;
            local.scale=sc;local.color=owner.color;
            local.transform.localPosition=new Vector3(cell.x*sc.x/64f,-cell.y*sc.y/64f,-.002f);
            picture.sortingLayerID=body.sortingLayerID;
            picture.sortingOrder=order;picture.enabled=true;
            return true;
        }
    }
}
