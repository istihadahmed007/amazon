using System;
using System.Collections.Generic;
using UnityEngine;

namespace AmazonSurvival
{
    // Geometry is authored in metres in the existing rig's coordinate system.
    // One mipmapped atlas and one mesh per distinct moving part, shared across instances.
    internal sealed partial class RainforestModels : IDisposable
    {
        const int Coat=0, Cream=1, Dark=2, Iris=3, Scale=4, Hide=5, Bone=6, Moss=7,
                  Skin=8, Hair=9, Canvas=10, Denim=11, Leaf=12, Fern=13, Bark=14, Lip=15;
        readonly Dictionary<string,Mesh> library = new Dictionary<string,Mesh>();
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> indices = new List<int>();
        Material surface;
        Texture2D atlas;

        void PrepareSurface(bool jungle = false)
        {
            atlas = Paint(jungle);
            surface = new Material(ProceduralAssets.GetLitMaterial("ForestSource", Color.white));
            surface.name = "Rainforest shared surfaces";
            surface.SetTexture("_BaseMap", atlas);
            surface.SetFloat("_Smoothness", .22f);
            surface.enableInstancing = true;
        }

        public void Install()
        {
            PrepareSurface();
            foreach (var p in UnityEngine.Object.FindObjectsByType<PlayerSurvival>()) Explorer(p);
            foreach (var j in UnityEngine.Object.FindObjectsByType<JunglePredator>()) Jaguar(j);
            foreach (var s in UnityEngine.Object.FindObjectsByType<AmazonSnake>()) Snake(s);
            foreach (var c in UnityEngine.Object.FindObjectsByType<AmazonCrocodile>()) Crocodile(c);
            // Preserve Milestone 3's GPU-instanced tapered trunks & alpha-cutout palm/broadleaf/undergrowth flora.
        }

        public void Dispose()
        {
            foreach (var mesh in library.Values) UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(surface);
            UnityEngine.Object.Destroy(atlas);
        }

        static Texture2D Paint(bool jungle)
        {
            const int n=512, tile=128;
            var tex = new Texture2D(n,n,TextureFormat.RGBA32,true);
            tex.name = "Forest pigments";
            var pixels = new Color32[n*n];
            var rng = new System.Random(391);
            int[] palette = {0xc88840,0xe5c898,0x221a15,0xb58630,0x646033,0x4b5340,0xe1d6b6,0x333c26,
                             0xad704d,0x30211a,0x556044,0x49483c,0x326031,0x59803a,0x514334,0x86493a};
            // These two tiles are unused by the forest floor and foliage.
            if (jungle) { palette[Canvas] = 0x936344; palette[Denim] = 0xbd936a; }
            for (int k=0;k<16;k++)
            {
                int rgb=palette[k];
                Color baseCol=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
                for(int y=0;y<tile;y++)
                for(int x=0;x<tile;x++)
                {
                    float u=x/127f, v=y/127f;
                    float grain=(float)rng.NextDouble()-.5f;
                    float cloud=Mathf.PerlinNoise(u*7+k,v*9);
                    float light=.90f+.18f*cloud+.13f*grain;
                    if(k==Coat || k==Scale)
                    {
                        float a=u*(k==Coat?10:5)+cloud*.45f;
                        float b=v*(k==Coat?9:2)+.35f*Mathf.Sin(a*2);
                        a+=.5f*Mathf.Floor(b);
                        float r=new Vector2(Mathf.Repeat(a,1)-.5f,Mathf.Repeat(b,1)-.5f).magnitude;
                        if(k==Coat && r>.15f && r<.32f+grain*.09f && cloud>.28f) light*=.19f;
                        if(k==Scale && r<.32f) light*=.32f;
                        if(k==Scale && (x%7==0 || (y+3*(x/7))%6==0)) light*=.75f;
                    }
                    if(k==Hide) light*=.75f+.45f*Mathf.PerlinNoise(u*32,v*24);
                    if(k==Canvas || k==Denim)
                        light *= jungle ? .68f+.54f*Mathf.PerlinNoise(u*68,v*8)+grain*.18f
                            : ((x+y)%3==0 ? .91f:1f);
                    if(k==Hair || k==Bark) light*=.63f+.64f*Mathf.PerlinNoise(u*40,v*3);
                    if(k==Leaf || k==Fern)
                    {
                        float d=Mathf.Abs(u-.5f);
                        light*=.64f+.57f*v;
                        if(d<.022f || Mathf.Repeat(v*9-d*3,1)<.08f) light*=1.32f;
                    }
                    Color col=baseCol*light;
                    col.a=1;
                    pixels[(k/4*tile+y)*n+k%4*tile+x]=col;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            return tex;
        }

        Mesh Shape(string key, Action build)
        {
            if(library.TryGetValue(key,out Mesh mesh)) return mesh;
            vertices.Clear(); uv.Clear(); indices.Clear();
            build();
            mesh=new Mesh {name=key};
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            library.Add(key,mesh);
            return mesh;
        }

        static void HideOld(Transform root)
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (IsHeldGearTransform(r.transform)) continue;
                r.enabled = false;
            }
        }

        static bool IsHeldGearTransform(Transform t)
        {
            while (t != null)
            {
                if (t.name.StartsWith("TP_", StringComparison.Ordinal) || t.name.StartsWith("FP_", StringComparison.Ordinal))
                    return true;
                t = t.parent;
            }
            return false;
        }

        MeshRenderer Mount(Transform joint,Mesh mesh,bool cancelScale=false)
        {
            var part=new GameObject(mesh.name);
            part.transform.SetParent(joint,false);
            if(cancelScale)
            {
                Vector3 s=joint.localScale;
                part.transform.localScale=new Vector3(1/s.x,1/s.y,1/s.z);
            }
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=part.AddComponent<MeshRenderer>();
            r.sharedMaterial=surface;
            return r;
        }

        void Point(Vector3 p,int tile,float u,float v)
        {
            vertices.Add(p);
            uv.Add(new Vector2((tile%4+.04f+.92f*u)*.25f,(tile/4+.04f+.92f*v)*.25f));
        }

        void Quad(int a,int b,int c,int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
            indices.Add(a); indices.Add(c); indices.Add(d);
        }

        // A profile runs from back to front along Z. Each section gives depth,
        // vertical centre, half-width and half-height. Rotation also supports vertical limbs.
        void Loft(int tile,Vector3 origin,Quaternion rotation,int sides,
                  params (float z,float y,float w,float h)[] rings)
        {
            for(int j=0;j<rings.Length;j++)
            {
                var r=rings[j];
                for(int i=0;i<=sides;i++)
                {
                    float u=(float)i/sides, a=u*Mathf.PI*2;
                    Vector3 p=new Vector3(Mathf.Sin(a)*r.w,-Mathf.Cos(a)*r.h+r.y,r.z);
                    int q=vertices.Count;
                    Point(origin+rotation*p,tile,u,(float)j/(rings.Length-1));
                    if(j>0 && i>0) Quad(q-sides-2,q-sides-1,q,q-1);
                }
            }
        }

        static readonly Quaternion Up=Quaternion.Euler(-90,0,0);
        static readonly Quaternion Forward=Quaternion.identity;
        void Oval(int tile,float x,float y,float z,float w,float h,float depth,float tilt=0,int sides=10)
        {
            Loft(tile,new Vector3(x,y,z),Quaternion.Euler(tilt,0,0),sides,
                (-depth,0,0,0),(-depth*.7f,0,w*.71f,h*.71f),(0,0,w,h),
                (depth*.7f,0,w*.71f,h*.71f),(depth,0,0,0));
        }
    }
}
