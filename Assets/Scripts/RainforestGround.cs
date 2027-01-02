using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AmazonSurvival
{
    internal sealed partial class RainforestModels
    {
        // Retain the imported near meshes and tree cards, including all authored colliders.
        public void InstallJungle(Transform forest, Terrain terrain)
        {
            PrepareSurface(true);
            foreach (Transform root in forest)
            {
                if (!root.TryGetComponent<LODGroup>(out var group)) continue;
                string name = root.name;
                if (name.StartsWith("HeroTree_") && group.lodCount == 2)
                {
                    var levels = group.GetLODs();
                    levels[0].screenRelativeTransitionHeight = .24f;
                    foreach (var card in levels[1].renderers)
                        if (card) card.shadowCastingMode = ShadowCastingMode.Off;
                    group.SetLODs(levels);
                }
                else if (name.StartsWith("TropicalPlant_") && group.lodCount == 1)
                {
                    var near = group.GetLODs()[0];
                    if (near.renderers.Length == 0 || !near.renderers[0]) continue;
                    Bounds bounds = near.renderers[0].bounds;
                    bool broad = root.Find("PlantMesh/Plant_Banana") != null;
                    var mesh = Shape(broad ? "Broadleaf mid" : "Fern mid", () => Crown(broad));
                    var mid = Mount(root, mesh);
                    mid.shadowCastingMode = ShadowCastingMode.Off;
                    mid.receiveShadows = false;
                    mid.transform.position = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                    var scale = root.lossyScale;
                    var size = mesh.bounds.size;
                    mid.transform.localScale = new Vector3(bounds.size.x / (scale.x * size.x),
                        bounds.size.y / (scale.y * size.y), bounds.size.z / (scale.z * size.z));
                    near.screenRelativeTransitionHeight = .17f;
                    group.SetLODs(new[] { near, new LOD(.045f, new Renderer[] { mid }) });
                }
            }
            if (terrain && terrain.terrainData) GroundCover(forest, terrain);
        }

        void Crown(bool broad)
        {
            float stem = broad ? .48f : .25f;
            Loft(Bark, Vector3.zero, Up, 5, (0,0,.047f,.047f), (stem,0,.022f,.022f));
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, t = i / 8f;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Frond(Vector3.up * stem, dir, .55f - .39f*t, broad ? .12f : .075f,
                    .42f + .4f*t, .58f - .32f*t, i % 3 == 0 ? Leaf : Fern, 3);
            }
        }

        // One material and renderer per 20 m cell. Coordinates are in the terrain's world space.
        void GroundCover(Transform forest, Terrain terrain)
        {
            var ground = new GameObject("Spawn forest floor").transform;
            ground.SetParent(forest, true);
            var centre = AmazonTerrainHeight.SpawnClearingCenter;
            var trees = new List<Vector3>[5,5];
            foreach (Transform root in forest)
            {
                var p = root.position;
                int column = Mathf.FloorToInt((p.x - centre.x + 50)/20);
                int row = Mathf.FloorToInt((p.z - centre.y + 50)/20);
                if (column < 0 || column >= 5 || row < 0 || row >= 5 || !root.name.StartsWith("HeroTree_")) continue;
                (trees[column,row] ??= new List<Vector3>()).Add(p);
            }
            for (int z = -2; z <= 2; z++)
            for (int x = -2; x <= 2; x++)
            {
                Vector2 cell = centre + new Vector2(x, z) * 20;
                int seed = 731 + x + 5*z;
                var mesh = Shape($"Forest floor {x} {z}", () => Scatter(terrain, trees[x+2,z+2], cell, seed));
                var renderer = Mount(ground, mesh);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                var lod = renderer.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(.38f, new Renderer[] { renderer }) });
                lod.RecalculateBounds();
            }
        }

        void Scatter(Terrain terrain, List<Vector3> trees, Vector2 cell, int seed)
        {
            var rng = new System.Random(seed);
            float Next() => (float)rng.NextDouble();
            Vector3 Ground(Vector3 p)
            {
                p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
                return p;
            }
            for (int i = 0; i < 32; i++)
            {
                var p = Ground(new Vector3(cell.x + Next()*20 - 10, 0, cell.y + Next()*20 - 10));
                float bank = AmazonTerrainHeight.GetRiverSignedDistance(p.x, p.z);
                if (bank < 0 || p.y <= AmazonTerrainHeight.WaterLevel) continue;
                if (i % 7 == 0 || bank < 3)
                {
                    float r = .08f + Next()*.23f;
                    Oval(Moss, p.x,p.y,p.z, r,r*.63f,r*1.31f,Next()*30,6);
                    continue;
                }
                // Cluster smaller plants in damp patches and leave the spawn clearing open.
                float cover = Mathf.PerlinNoise(p.x*.095f+50, p.z*.095f+50);
                var horizontal = new Vector2(p.x,p.z);
                if (cover > .52f && (horizontal - AmazonTerrainHeight.SpawnClearingCenter).sqrMagnitude > 36)
                {
                    float length = .26f + .46f*Next();
                    float heading = Next()*Mathf.PI*2;
                    for (int leaf = 0; leaf < 5; leaf++)
                    {
                        float a = heading + leaf*2.4f;
                        var dir = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        Frond(p - Vector3.up*.035f, dir, length*(1-.12f*leaf), length*.115f,
                            length*(1.4f+.12f*leaf), length*1.14f, leaf%2 == 0 ? Fern : Leaf, 2);
                    }
                }
                for (int j = 0; j < 6; j++)
                {
                    float angle = Next()*Mathf.PI*2;
                    var dir = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    var start = Ground(p + dir*Next()*.95f);
                    var end = Ground(start + dir*(.12f + Next()*.23f));
                    var side = Vector3.Cross(Vector3.up,dir)*(.035f + Next()*.045f);
                    var mid = (start+end)*.5f;
                    int tile = j % 3 == 0 ? Bark : j % 3 == 1 ? Hide : Moss;
                    int k = vertices.Count;
                    Point(start + Vector3.up*.016f,tile,0,.5f);
                    Point(Ground(mid + side) + Vector3.up*.022f,tile,.5f,1);
                    Point(end + Vector3.up*.03f,tile,1,.5f);
                    Point(Ground(mid - side) + Vector3.up*.022f,tile,.5f,0);
                    Quad(k,k+3,k+2,k+1);
                }
            }

            if (trees == null) return;
            foreach (Vector3 p in trees)
            {
                for (int j = 0; j < 5; j++)
                {
                    float angle = j*1.257f + Next()*.7f;
                    var dir = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    Vector3 a = Ground(p) + Vector3.up*.33f;
                    for (int section = 0; section < 3; section++)
                    {
                        dir = Quaternion.Euler(0, Next()*36-18, 0)*dir;
                        var b = Ground(a + dir*(.4f+Next()*.45f));
                        float r = .24f - .07f*section;
                        var axis = b - a;
                        Loft(Bark, a, Quaternion.LookRotation(axis), 6,
                            (-.07f,0,r,r), (axis.magnitude+.05f,0,r-.07f,r-.07f));
                        a = b;
                    }
                }
            }
        }
    }
}
