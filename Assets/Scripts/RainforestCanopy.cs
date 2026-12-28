using UnityEngine;
using UnityEngine.Rendering;

namespace AmazonSurvival
{
    internal sealed partial class RainforestModels
    {
        void Forest(Transform forest)
        {
            int variant=0;
            foreach(Transform tree in forest)
            {
                if(!tree.name.StartsWith("CanopyTree_",System.StringComparison.Ordinal)) continue;
                var trunk=tree.Find("Trunk");
                if(!trunk || tree.GetComponent<LODGroup>()) continue;
                bool palm=tree.Find("PalmFrond_0")!=null;
                int seed=variant++%4;
                string kind=palm?"Palm":"Kapok";
                Mesh high=Shape(kind+seed,()=>Tree(palm,seed,true));
                Mesh low=Shape(kind+" silhouette",()=>Tree(palm,0,false));
                HideOld(tree);
                var near=Mount(tree,high);
                var far=Mount(tree,low);
                float height=trunk.localPosition.y*2;
                near.transform.localScale=far.transform.localScale=Vector3.one*(height/10f);
                near.transform.localRotation=far.transform.localRotation=Quaternion.Euler(0,variant*137.51f,0);
                far.shadowCastingMode=ShadowCastingMode.Off;
                var group=tree.gameObject.AddComponent<LODGroup>();
                group.SetLODs(new[]{
                    new LOD(.27f,new Renderer[]{near}),
                    new LOD(.048f,new Renderer[]{far})
                });
                group.RecalculateBounds();
            }
        }

        void Tree(bool palm,int seed,bool near)
        {
            var rng=new System.Random(413+seed);
            float width=palm ? .33f:.51f;
            Loft(Bark,Vector3.zero,Up,near?10:5,(-.55f,0,width*1.6f,width*1.6f),
                (.66f,0,width,width),(5,.08f,width*.78f,width*.78f),
                (9.9f,0,width*.49f,width*.49f),(10.12f,0,0,0));
            if(!palm)
            {
                for(int i=0;i<8;i++)
                {
                    float angle=i*2.4f;
                    Vector3 axis=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                    Vector3 centre=Vector3.up*(8.5f+i*.57f)+axis*(2.42f-i*.26f);
                    if(near)
                    {
                        Vector3 foot=Vector3.up*(centre.y-2.65f);
                        Vector3 branch=centre-foot;
                        Loft(Bark,foot,Quaternion.LookRotation(branch),6,
                            (0,0,.19f,.19f),(branch.magnitude,0,.04f,.04f));
                    }
                    Oval(i<4?Leaf:Fern,centre.x,centre.y,centre.z,2.65f,1.19f,2.3f,0,near?9:5);
                    if(!near) continue;
                    for(int j=0;j<24;j++)
                    {
                        float a=j*2.4f+seed;
                        Vector3 outdir=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                        Vector3 basePos=centre+outdir*(1.26f+(float)rng.NextDouble()*.8f);
                        basePos.y+=(float)rng.NextDouble()*1.45f-.7f;
                        Frond(basePos,outdir,1.53f,.63f,.49f,.77f,j%3==0?Fern:Leaf,3);
                    }
                }
            }
            else
            {
                for(int i=0;i<13;i++)
                {
                    float a=i*2.4f;
                    var dir=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                    Frond(Vector3.up*9.83f,dir,5.2f-i*.158f,.62f,2.45f+i*.19f,4.9f,i<7?Leaf:Fern,near?9:3);
                }
            }
            if(!near) return;
            for(int i=0;i<22;i++)
            {
                float a=i*2.4f;
                var dir=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                Frond(dir*.33f-Vector3.up*.08f,dir,1f+(float)rng.NextDouble()*1.32f,
                    .19f,2f+(float)rng.NextDouble(),1.74f,i%2==0?Leaf:Fern,5);
            }
        }

        // Two curved blade halves with a raised midrib. Duplicate back vertices
        // for independent underside normals on the opaque, backface-culled material.
        void Frond(Vector3 root,Vector3 direction,float length,float width,float rise,float bend,int tile,int steps)
        {
            Vector3 side=Vector3.Cross(Vector3.up,direction);
            for(int face=0;face<2;face++)
            for(int i=0;i<=steps;i++)
            {
                float t=(float)i/steps;
                Vector3 mid=root+direction*(length*t)+Vector3.up*(rise*t-bend*t*t);
                float w=width*(.025f+Mathf.Sin(t*Mathf.PI));
                int q=vertices.Count;
                Point(mid-side*w-Vector3.up*(w*.28f),tile,0,t);
                Point(mid,tile,.5f,t);
                Point(mid+side*w-Vector3.up*(w*.28f),tile,1,t);
                if(i==0) continue;
                for(int k=q;k<=q+1;k++)
                    if(face==0) Quad(k-3,k,k+1,k-2);
                    else Quad(k-2,k+1,k,k-3);
            }
        }
    }
}
