using UnityEngine;

namespace AmazonSurvival
{
    internal sealed partial class RainforestModels
    {
        void Jaguar(JunglePredator cat)
        {
            if(!cat.bodyTransform || !cat.tailTransform || cat.legs==null || cat.legs.Length!=4) return;
            HideOld(cat.transform);
            Mount(cat.bodyTransform,Shape("Jaguar mantle",()=>{
                Loft(Coat,Vector3.zero,Forward,24,(-.71f,0,0,0),(-.62f,0,.21f,.21f),
                    (-.43f,.01f,.28f,.28f),(-.17f,.02f,.22f,.215f),(.12f,-.01f,.25f,.25f),
                    (.37f,0,.29f,.29f),(.55f,.055f,.23f,.21f),(.74f,.09f,.15f,.16f),(.81f,.1f,0,0));
                Oval(Cream,0,-.182f,.12f,.17f,.08f,.41f);
                Oval(Coat,0,.11f,.75f,.21f,.19f,.22f,0,18);
                foreach(int side in new[]{-1,1})
                {
                    Oval(Dark,side*.143f,.267f,.68f,.067f,.079f,.042f);
                    Oval(Cream,side*.143f,.27f,.705f,.044f,.049f,.028f);
                    Oval(Cream,side*.059f,.049f,.926f,.084f,.069f,.09f);
                    Oval(Dark,side*.09f,.145f,.924f,.044f,.025f,.022f);
                    Oval(Iris,side*.09f,.146f,.938f,.025f,.018f,.015f);
                    Oval(Dark,side*.09f,.145f,.95f,.009f,.015f,.006f);
                }
                Oval(Dark,0,.093f,1.003f,.049f,.03f,.025f);
                Oval(Cream,0,-.006f,.91f,.092f,.041f,.078f);
            }),true);
            // Isolate tail animation from the non-uniform scale of the old torso.
            var pivot=new GameObject("Tail hinge").transform;
            pivot.SetParent(cat.transform,false);
            pivot.localPosition=new Vector3(0,.71f,-.555f);
            cat.tailTransform=pivot;
            var tail=Mount(cat.tailTransform,Shape("Jaguar tail",()=>{
                Loft(Coat,Vector3.zero,Forward,10,(-.74f,-.08f,0,0),(-.67f,-.04f,.038f,.038f),
                    (-.48f,.025f,.044f,.044f),(-.26f,.04f,.054f,.054f),(0,0,.065f,.065f),(.13f,0,0,0));
                Oval(Dark,0,-.061f,-.701f,.04f,.039f,.085f,-25);
            }),true);
            tail.transform.localRotation=Quaternion.Euler(-63,0,0);
            foreach(var leg in cat.legs)
            {
                if(!leg) continue;
                bool rear=leg.localPosition.z<0;
                Mount(leg,Shape(rear?"Jaguar haunch":"Jaguar foreleg",()=>{
                    Loft(Coat,Vector3.zero,Up,12,(-.29f,0,0,0),(-.245f,0,.06f,.065f),
                        (-.10f,rear ? .058f:.012f,.066f,.075f),(.07f,rear?-.045f:.03f,.093f,.12f),
                        (.24f,0,.115f,.168f),(.38f,0,.092f,.12f),(.45f,0,0,0));
                    Oval(Cream,0,-.255f,.046f,.083f,.059f,.119f);
                }),true);
            }
        }

        void Snake(AmazonSnake snake)
        {
            if(!snake.headTransform || snake.spineSegments==null) return;
            Transform skull=snake.headTransform.Find("Skull");
            if(!skull) return;
            HideOld(skull);
            foreach(string name in new[]{"EyeL","EyeR"})
            {
                Transform eye=snake.headTransform.Find(name);
                if(eye) HideOld(eye);
            }
            Mount(snake.headTransform,Shape("Anaconda skull",()=>{
                Loft(Scale,Vector3.zero,Forward,18,(-.13f,0,0,0),(-.04f,.01f,.092f,.079f),
                    (.1f,.02f,.151f,.093f),(.235f,.025f,.12f,.074f),(.332f,.02f,.081f,.04f),(.355f,.02f,0,0));
                Oval(Cream,0,-.021f,.16f,.126f,.042f,.18f);
                foreach(int s in new[]{-1,1})
                {
                    Oval(Iris,.087f*s,.081f,.21f,.027f,.021f,.024f);
                    Oval(Dark,.093f*s,.093f,.222f,.011f,.013f,.014f);
                    Oval(Dark,.042f*s,.056f,.311f,.011f,.006f,.014f);
                }
            }));
            SnakeSkin(snake);
        }

        // Each ring follows one existing joint. The continuous surface spans the
        // joints, keeping the original patrol and terrain-following calculations.
        void SnakeSkin(AmazonSnake snake)
        {
            int count=snake.spineSegments.Length;
            if(count<2) return;
            foreach(var seg in snake.spineSegments) if(!seg) return;
            const int sides=12;
            var root=snake.transform;
            var bones=new Transform[count+1];
            var bind=new Matrix4x4[count+1];
            var weights=new BoneWeight[(count+1)*(sides+1)];
            vertices.Clear(); uv.Clear(); indices.Clear();
            for(int j=0;j<=count;j++)
            {
                Transform bone=j==0?root:snake.spineSegments[j-1];
                bones[j]=bone;
                bind[j]=bone.worldToLocalMatrix*root.localToWorldMatrix;
                Vector3 centre=root.InverseTransformPoint(bone.position);
                float w=j==0 ? .094f:bone.localScale.x*.51f;
                if(j==count) w=.004f;
                for(int i=0;i<=sides;i++)
                {
                    float u=(float)i/sides;
                    float a=2*Mathf.PI*u;
                    int q=vertices.Count;
                    Point(centre+new Vector3(Mathf.Sin(a)*w,-Mathf.Cos(a)*w*.83f,0),
                          Scale,u,Mathf.PingPong(j*.25f,1f));
                    weights[q]=new BoneWeight {boneIndex0=j,weight0=1};
                    if(i>0 && j>0) Quad(q-1,q,q-sides-1,q-sides-2);
                }
            }
            var mesh=new Mesh {name="Anaconda skin"};
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            mesh.bindposes=bind;
            mesh.boneWeights=weights;
            mesh.RecalculateNormals();
            library.Add("Snake "+root.GetInstanceID(),mesh);
            var skin=new GameObject(mesh.name).AddComponent<SkinnedMeshRenderer>();
            skin.transform.SetParent(root,false);
            skin.sharedMesh=mesh;
            skin.bones=bones;
            skin.rootBone=root;
            skin.quality=SkinQuality.Bone1;
            skin.localBounds=new Bounds(Vector3.zero,Vector3.one*(count*.56f+1));
            skin.sharedMaterial=surface;
            foreach(var seg in snake.spineSegments) HideOld(seg);
        }

        void Crocodile(AmazonCrocodile croc)
        {
            if(!croc.lowerJaw || croc.legs==null || croc.tailSegments==null) return;
            HideOld(croc.transform);
            Mount(croc.transform,Shape("Crocodile dorsal shield",()=>{
                Loft(Hide,Vector3.zero,Forward,20,(-1.39f,.18f,0,0),(-1.05f,.17f,.34f,.205f),
                    (-.64f,.18f,.51f,.277f),(0,.18f,.55f,.301f),(.6f,.175f,.47f,.265f),
                    (.92f,.198f,.34f,.196f),(1.15f,.219f,.319f,.155f),(1.55f,.211f,.21f,.1f),
                    (2.04f,.21f,.18f,.077f),(2.17f,.23f,.196f,.09f),(2.28f,.214f,0,0));
                foreach(int s in new[]{-1,1})
                {
                    for(int i=-5;i<=4;i++)
                    {
                        float z=i*.197f;
                        Oval(Moss,.128f*s,.448f-.11f*z*z,z,.078f,.077f,.122f,15,7);
                    }
                    Oval(Hide,s*.205f,.35f,1.078f,.103f,.098f,.164f);
                    Oval(Iris,s*.239f,.39f,1.18f,.042f,.034f,.036f);
                    Oval(Dark,s*.242f,.392f,1.21f,.009f,.027f,.008f);
                    Oval(Dark,s*.086f,.309f,2.16f,.031f,.017f,.042f);
                    for(int i=0;i<9;i++)
                        Loft(Bone,new Vector3(s*(.246f-.01f*i),.139f,1.26f+.108f*i),Up,6,
                            (-.064f,0,0,0),(.03f,0,.017f,.02f),(.05f,0,0,0));
                }
            }));
            Mount(croc.lowerJaw,Shape("Crocodile mandible",()=>{
                Loft(Hide,Vector3.zero,Forward,14,(-.16f,0,0,0),(.14f,0,.291f,.09f),
                    (.66f,-.026f,.219f,.063f),(1.21f,-.008f,.169f,.058f),(1.34f,0,0,0));
            }));
            for(int i=0;i<croc.tailSegments.Length;i++)
            {
                if(!croc.tailSegments[i]) continue;
                float w=.32f-i*.052f;
                Mount(croc.tailSegments[i],Shape("Crocodile tail "+i,()=>{
                    Loft(Hide,Vector3.zero,Forward,10,(-.63f,0,0,0),(-.52f,0,w*.81f,w*.56f),
                        (0,0,w,w*.71f),(.12f,0,0,0));
                    Oval(Moss,0,w*.62f,-.23f,w*.18f,w*.39f,.27f);
                }));
            }
            foreach(Transform leg in croc.legs)
            {
                if(!leg) continue;
                int s=leg.localPosition.x>0?1:-1;
                Mount(leg,Shape("Crocodile foot "+s,()=>{
                    Oval(Hide,-s*.087f,.027f,0,.239f,.106f,.137f);
                    Oval(Hide,s*.094f,-.057f,.076f,.088f,.086f,.23f,24);
                    for(int i=-1;i<=1;i++) Oval(Moss,s*.1f+i*.055f,-.142f,.28f,.028f,.031f,.112f);
                }));
            }
        }
    }
}
