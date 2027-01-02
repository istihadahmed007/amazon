using System.Collections.Generic;
using UnityEngine;

namespace AmazonSurvival
{
    // Bind the three unrigged glTF meshes in their original local coordinates.
    // The scene's mesh transform already handles species scale and ground offset.
    internal sealed class JungleRig
    {
        internal enum Species { Explorer, Jaguar, Caiman }
        readonly Transform[] joints;
        readonly Mesh source;
        readonly SkinnedMeshRenderer skin;
        Avatar avatar;
        public bool Humanoid => avatar && avatar.isValid && avatar.isHuman;
        sealed class Shared
        {
            public Mesh mesh;
            public int users;
        }
        static readonly Dictionary<Mesh, Shared> cache = new();

        public static JungleRig Bind(Transform model, Species species)
        {
            var filter = model.GetComponentInChildren<MeshFilter>();
            if (!filter || !filter.sharedMesh || !filter.TryGetComponent<MeshRenderer>(out var renderer)) return null;
            if (!filter.sharedMesh.isReadable)
            {
                Debug.LogWarning($"Enable mesh read access for {filter.sharedMesh.name} to use articulated animation.", model);
                return null;
            }
            return new JungleRig(filter, renderer, species);
        }

        JungleRig(MeshFilter filter, MeshRenderer original, Species species)
        {
            source = filter.sharedMesh;
            var root = filter.transform;
            joints = new Transform[species == Species.Explorer ? 16 : 10];
            void Joint(int index, int parent, string name, float x, float y, float z)
            {
                Transform joint = new GameObject(name).transform;
                joint.SetParent(parent < 0 ? root : joints[parent], false);
                joint.position = root.TransformPoint(x,y,z);
                joints[index] = joint;
            }
            Joint(0,-1,"Hips",0,0,0);
            if (species == Species.Explorer)
            {
                Joint(1,0,"Spine",0,.08f,0);
                Joint(2,1,"Neck",0,.65f,0);
                Joint(3,2,"Head",0,.72f,0);
                for (int i=0; i<2; i++)
                {
                    int k = 4+i*6, s = i*2-1;
                    string side = i==0 ? "Left" : "Right";
                    Joint(k,0,side+"UpperLeg",s*.127f,-.105f,0);
                    Joint(k+1,k,side+"LowerLeg",s*.154f,-.493f,.025f);
                    Joint(k+2,k+1,side+"Foot",s*.17f,-.84f,0);
                    Joint(k+3,1,side+"UpperArm",s*.19f,.534f,0);
                    Joint(k+4,k+3,side+"LowerArm",s*.352f,.257f,0);
                    Joint(k+5,k+4,side+"Hand",s*.489f,-.065f,.02f);
                }
            }
            else
            {
                bool cat = species == Species.Jaguar;
                for (int i=0; i<4; i++)
                    Joint(i+1,0,"Leg "+i,(i%2==0 ? -1 : 1)*(cat ? .16f : .24f),
                        cat ? -.09f : -.045f, i<2 ? (cat ? .51f : .36f) : (cat ? -.31f : -.16f));
                for (int i=0; i<3; i++)
                    Joint(5+i,i==0 ? 0 : 4+i,"Tail "+i,0,cat ? .19f-i*.17f : 0,-.38f-i*.18f);
                Joint(8,0,"Head",0,cat ? .25f : .04f,cat ? .53f : .44f);
                Joint(9,8,"Jaw",0,cat ? .19f : .002f,cat ? .69f : .56f);
            }

            if (!cache.TryGetValue(source, out var shared))
            {
                var mesh = Object.Instantiate(source);
                var positions = mesh.vertices;
                var weights = new BoneWeight[positions.Length];
                for (int i=0; i<positions.Length; i++) weights[i] = Weights(positions[i],species);
                Smooth(positions,mesh.triangles,weights,joints.Length);
                var bind = new Matrix4x4[joints.Length];
                for (int i=0; i<bind.Length; i++) bind[i] = joints[i].worldToLocalMatrix * root.localToWorldMatrix;
                mesh.bindposes = bind;
                mesh.boneWeights = weights;
                shared = new Shared { mesh = mesh };
                cache.Add(source,shared);
            }
            shared.users++;
            var go = new GameObject("Articulated "+species);
            go.transform.SetParent(root,false);
            skin = go.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = shared.mesh;
            skin.bones = joints;
            skin.rootBone = joints[0];
            skin.sharedMaterials = original.sharedMaterials;
            skin.shadowCastingMode = original.shadowCastingMode;
            skin.quality = SkinQuality.Bone2;
            var bounds = source.bounds;
            bounds.Expand(.85f);
            skin.localBounds = bounds;
            var group = root.GetComponentInParent<LODGroup>();
            if (group)
            {
                var levels = group.GetLODs();
                foreach (var level in levels)
                    for (int i=0; i<level.renderers.Length; i++)
                        if (level.renderers[i] == original) level.renderers[i] = skin;
                group.SetLODs(levels);
            }
            original.forceRenderingOff = true;
            if (species == Species.Explorer) ConfigureAvatar(root);
        }

        void ConfigureAvatar(Transform root)
        {
            // Retargeting uses a T pose. The imported explorer rests with arms angled down.
            var human = new HumanBone[joints.Length];
            var skeleton = new SkeletonBone[joints.Length+1];
            skeleton[0] = new SkeletonBone { name=root.name, position=root.localPosition,
                rotation=root.localRotation, scale=root.localScale };
            for (int i=0;i<joints.Length;i++)
            {
                var joint = joints[i];
                human[i] = new HumanBone { boneName=joint.name, humanName=joint.name,
                    limit=new HumanLimit { useDefaultValues=true } };
                Quaternion rest = Quaternion.identity;
                if (i==7 || i==13) rest = Quaternion.Euler(0,0,i==7 ? -60 : 60);
                if (i==8 || i==14) rest = Quaternion.Euler(0,0,i==8 ? -7 : 7);
                skeleton[i+1] = new SkeletonBone { name=joint.name, position=joint.localPosition,
                    rotation=rest, scale=Vector3.one };
            }
            // AvatarBuilder expects a hierarchy root. Keep the player's live render hierarchy in place.
            var reference = new GameObject(root.name);
            var referenceBones = new Dictionary<Transform,Transform> { [root] = reference.transform };
            for (int i=0;i<joints.Length;i++)
            {
                var joint = joints[i];
                var copy = new GameObject(joint.name).transform;
                copy.SetParent(referenceBones[joint.parent],false);
                copy.localPosition = skeleton[i+1].position;
                copy.localRotation = skeleton[i+1].rotation;
                referenceBones.Add(joint,copy);
            }
            avatar = AvatarBuilder.BuildHumanAvatar(reference,new HumanDescription
            {
                human=human, skeleton=skeleton, upperArmTwist=.5f, lowerArmTwist=.5f,
                upperLegTwist=.5f, lowerLegTwist=.5f, armStretch=.05f, legStretch=.05f
            });
            Object.Destroy(reference);
            if (!Humanoid) return;
            var animator = root.GetComponent<Animator>();
            if (!animator) animator = root.gameObject.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.applyRootMotion = false;
        }

        static BoneWeight Pair(int a, int b, float t)
        {
            t = Mathf.SmoothStep(0,1,t);
            if (t > .5f) { (a,b) = (b,a); t = 1-t; }
            return new BoneWeight { boneIndex0=a,boneIndex1=b,weight0=1-t,weight1=t };
        }

        static BoneWeight Weights(Vector3 p, Species species)
        {
            float x = Mathf.Abs(p.x), y = p.y, z = p.z;
            if (species == Species.Explorer)
            {
                int k = p.x < 0 ? 4 : 10;
                if (y > .65f) return Pair(2,3,(y-.65f)/.09f);
                if (y > .56f) return Pair(1,2,(y-.56f)/.09f);
                if (x > .24f && x > .435f-.51f*y && y > -.18f)
                {
                    if (y < .04f) return Pair(k+4,k+5,(.04f-y)/.12f);
                    return y < .36f ? Pair(k+3,k+4,(.34f-y)/.17f) : Pair(1,k+3,(.56f-y)/.18f);
                }
                if (y < -.715f) return Pair(k+1,k+2,(-.76f-y)/.13f);
                if (y < -.32f) return Pair(k,k+1,(-.395f-y)/.19f);
                return y < 0 ? Pair(0,k,(-.06f-y)/.225f) : Pair(0,1,y/.24f);
            }
            bool cat = species == Species.Jaguar;
            if (z < (cat ? -.54f : -.31f) || (cat && z < -.46f && x < .085f && y > -.15f))
            {
                float u = Mathf.Clamp((-z-(cat ? .54f : .31f))/(cat ? .135f : .18f),0,2.99f);
                int segment = (int)u;
                return Pair(segment==0 ? 0 : 4+segment,5+segment,u-segment);
            }
            if (z > .48f && y > (cat ? .07f : -.12f))
            {
                if (z > .69f) return Pair(8,9,((cat ? .22f : .036f)-y)/.06f);
                return Pair(0,8,(z-.48f)/.21f);
            }
            int leg = (z > .1f ? 1 : 3)+(p.x > 0 ? 1 : 0);
            return Pair(0,leg,cat ? (-.11f-y)/.2f : (x-.145f)/.14f);
        }

        // Weld only for weight computation so duplicated UV seams bend together.
        // Keep the two strongest influences for the low-end skinning path.
        static void Smooth(Vector3[] positions, int[] triangles, BoneWeight[] weights, int count)
        {
            var unique = new Dictionary<Vector3,int>(positions.Length);
            var index = new int[positions.Length];
            for (int i=0;i<index.Length;i++)
            {
                if (!unique.TryGetValue(positions[i],out int id))
                {
                    id = unique.Count;
                    unique.Add(positions[i],id);
                }
                index[i] = id*count;
            }
            var votes = new float[unique.Count*count];
            for (int pass=0;pass<3;pass++)
            {
                System.Array.Clear(votes,0,votes.Length);
                for (int i=0;i<triangles.Length;i+=3)
                for (int j=0;j<3;j++)
                {
                    int offset = index[triangles[i+j]];
                    for (int k=0;k<3;k++)
                    {
                        var w = weights[triangles[i+k]];
                        votes[offset+w.boneIndex0] += w.weight0;
                        votes[offset+w.boneIndex1] += w.weight1;
                    }
                }
                for (int i=0;i<index.Length;i++)
                {
                    int offset = index[i], a=0, b=1;
                    if (votes[offset+b] > votes[offset+a]) (a,b) = (b,a);
                    for (int k=2;k<count;k++)
                    {
                        if (votes[offset+k] > votes[offset+a]) { b=a; a=k; }
                        else if (votes[offset+k] > votes[offset+b]) b=k;
                    }
                    float sum = votes[offset+a]+votes[offset+b];
                    if (sum <= 0) continue;
                    float t = votes[offset+b]/sum;
                    weights[i] = new BoneWeight { boneIndex0=a,boneIndex1=b,weight0=1-t,weight1=t };
                }
            }
        }

        public Transform RightHand => joints[15];
        public void Rotate(int index,float pitch,float yaw=0,float roll=0) =>
            joints[index].localRotation = Quaternion.Euler(pitch,yaw,roll);

        public void Animal(float phase,float effort,bool cat,float jaw,float attention)
        {
            for (int i=0; i<4; i++)
                Rotate(i+1, Mathf.Sin(phase+(i==0 || i==3 ? 0 : Mathf.PI))*effort*(cat ? 31 : 15));
            for (int i=0; i<3; i++)
                Rotate(5+i,0,Mathf.Sin(phase*.65f-i*.68f)*(cat ? 9 : 3+effort*10));
            Rotate(8,attention*9,Mathf.Sin(Time.time*1.7f)*(1-effort)*6);
            Rotate(9,jaw);
        }

        public void Release()
        {
            if (avatar) Object.Destroy(avatar);
            if (!cache.TryGetValue(source,out var shared) || --shared.users > 0) return;
            cache.Remove(source);
            Object.Destroy(shared.mesh);
        }
    }
}
