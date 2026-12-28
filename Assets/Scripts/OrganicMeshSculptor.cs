using System.Collections.Generic;
using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Procedural smooth-shaded anatomical 3D mesh sculptor for a realistic human explorer,
    /// crocodiles, snakes, and organic Amazon environment geometry.
    /// Builds smooth lofted multi-ring meshes with proper normals and UVs (no blocky cubes).
    /// </summary>
    public static class OrganicMeshSculptor
    {
        public struct Ring
        {
            public float y;
            public float rx;
            public float rz;
            public float offsetX;
            public float offsetZ;

            public Ring(float y, float rx, float rz, float offsetX = 0f, float offsetZ = 0f)
            {
                this.y = y;
                this.rx = rx;
                this.rz = rz;
                this.offsetX = offsetX;
                this.offsetZ = offsetZ;
            }
        }

        /// <summary>
        /// Creates a smooth-shaded, UV-mapped, closed organic lofted 3D mesh from vertical ellipse rings.
        /// </summary>
        public static Mesh BuildLoftedMesh(string name, Ring[] rings, int radialSegs = 18)
        {
            int ringCount = rings.Length;
            int vertsPerRing = radialSegs + 1;
            var verts = new List<Vector3>(ringCount * vertsPerRing + 2);
            var uvs = new List<Vector2>(ringCount * vertsPerRing + 2);
            var tris = new List<int>();

            float minY = rings[0].y;
            float maxY = rings[ringCount - 1].y;
            float spanY = Mathf.Max(0.001f, maxY - minY);

            for (int r = 0; r < ringCount; r++)
            {
                Ring ring = rings[r];
                float v = (ring.y - minY) / spanY;
                for (int s = 0; s <= radialSegs; s++)
                {
                    float u = s / (float)radialSegs;
                    float ang = u * Mathf.PI * 2f;
                    float x = ring.offsetX + Mathf.Cos(ang) * ring.rx;
                    float z = ring.offsetZ + Mathf.Sin(ang) * ring.rz;
                    verts.Add(new Vector3(x, ring.y, z));
                    uvs.Add(new Vector2(u, v));
                }
            }

            for (int r = 0; r < ringCount - 1; r++)
            {
                int rowA = r * vertsPerRing;
                int rowB = (r + 1) * vertsPerRing;
                for (int s = 0; s < radialSegs; s++)
                {
                    int a = rowA + s;
                    int b = rowA + s + 1;
                    int c = rowB + s;
                    int d = rowB + s + 1;
                    // Outward-facing winding
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }

            // Bottom & top caps
            int botCenter = verts.Count;
            verts.Add(new Vector3(rings[0].offsetX, rings[0].y, rings[0].offsetZ));
            uvs.Add(new Vector2(0.5f, 0f));
            for (int s = 0; s < radialSegs; s++)
            {
                tris.Add(botCenter);
                tris.Add(s + 1);
                tris.Add(s);
            }

            int topCenter = verts.Count;
            int lastRow = (ringCount - 1) * vertsPerRing;
            verts.Add(new Vector3(rings[ringCount - 1].offsetX, rings[ringCount - 1].y, rings[ringCount - 1].offsetZ));
            uvs.Add(new Vector2(0.5f, 1f));
            for (int s = 0; s < radialSegs; s++)
            {
                tris.Add(topCenter);
                tris.Add(lastRow + s);
                tris.Add(lastRow + s + 1);
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Smooth anatomical human torso (hips -> waist -> ribcage -> broad chest -> shoulders -> collar).</summary>
        public static Mesh BuildHumanTorsoMesh()
        {
            Ring[] rings =
            {
                new(-0.08f, 0.145f, 0.115f, 0f, -0.01f), // Pelvis bottom
                new( 0.00f, 0.168f, 0.128f, 0f,  0.00f), // Hips
                new( 0.11f, 0.148f, 0.112f, 0f,  0.005f),// Waist
                new( 0.24f, 0.172f, 0.125f, 0f,  0.01f), // Lower ribs
                new( 0.38f, 0.212f, 0.138f, 0f,  0.018f),// Chest / Pecs
                new( 0.48f, 0.228f, 0.126f, 0f,  0.005f),// Broad shoulders
                new( 0.54f, 0.155f, 0.095f, 0f, -0.005f),// Trapezius / Collar
                new( 0.57f, 0.068f, 0.068f, 0f,  0.00f)  // Neck base
            };
            return BuildLoftedMesh("HumanTorsoMesh", rings, 22);
        }

        /// <summary>Smooth anatomical human head with natural proportions, jawline, cheekbones, brow, and cranium.</summary>
        public static Mesh BuildHumanHeadMesh()
        {
            Ring[] rings =
            {
                new(-0.100f, 0.048f, 0.052f, 0f,  0.022f), // Chin tip
                new(-0.072f, 0.084f, 0.088f, 0f,  0.018f), // Jawline
                new(-0.028f, 0.106f, 0.110f, 0f,  0.014f), // Mouth / Lower cheeks
                new( 0.018f, 0.114f, 0.118f, 0f,  0.012f), // Cheekbones / Nose level
                new( 0.062f, 0.112f, 0.120f, 0f,  0.008f), // Brow / Forehead
                new( 0.106f, 0.102f, 0.112f, 0f, -0.004f), // Upper cranium
                new( 0.138f, 0.064f, 0.072f, 0f, -0.008f), // Crown
                new( 0.152f, 0.014f, 0.016f, 0f, -0.008f)  // Top
            };
            return BuildLoftedMesh("HumanHeadMesh", rings, 22);
        }

        /// <summary>Sculpted hair cap fitted cleanly over the upper/back cranium.</summary>
        public static Mesh BuildHumanHairMesh()
        {
            Ring[] rings =
            {
                new( 0.012f, 0.118f, 0.122f, 0f, -0.016f),
                new( 0.064f, 0.120f, 0.126f, 0f, -0.010f),
                new( 0.112f, 0.110f, 0.118f, 0f, -0.008f),
                new( 0.148f, 0.074f, 0.080f, 0f, -0.008f),
                new( 0.165f, 0.018f, 0.020f, 0f, -0.008f)
            };
            return BuildLoftedMesh("HumanHairMesh", rings, 20);
        }

        /// <summary>Smooth anatomical limb segment pivoted at top (y=0) extending downward to y=-length.</summary>
        public static Mesh BuildLimbSegmentMesh(string name, float length, float topRadius, float midRadius, float botRadius)
        {
            Ring[] rings =
            {
                new(-length,          botRadius * 0.85f, botRadius * 0.85f),
                new(-length * 0.88f,  botRadius,         botRadius),
                new(-length * 0.50f,  midRadius,         midRadius * 1.05f),
                new(-length * 0.14f,  topRadius,         topRadius),
                new( 0.01f,           topRadius * 0.88f, topRadius * 0.88f)
            };
            return BuildLoftedMesh(name, rings, 16);
        }

        /// <summary>Sculpted hiking boot extending forward along +Z.</summary>
        public static Mesh BuildHikingBootMesh()
        {
            Ring[] rings =
            {
                new(0.00f, 0.056f, 0.125f, 0f,  0.042f), // Sole
                new(0.04f, 0.058f, 0.122f, 0f,  0.038f), // Midsole
                new(0.08f, 0.052f, 0.092f, 0f,  0.018f), // Vamp / Toe taper
                new(0.13f, 0.048f, 0.056f, 0f, -0.010f), // Ankle cuff
                new(0.16f, 0.046f, 0.052f, 0f, -0.012f)  // Top cuff
            };
            return BuildLoftedMesh("HikingBootMesh", rings, 14);
        }

        /// <summary>Smooth sculpted hand with palm taper.</summary>
        public static Mesh BuildHumanHandMesh()
        {
            Ring[] rings =
            {
                new(-0.15f, 0.022f, 0.032f, 0f, 0.005f), // Fingertips
                new(-0.09f, 0.028f, 0.045f, 0f, 0.004f), // Knuckles
                new(-0.03f, 0.030f, 0.042f, 0f, 0.000f), // Palm
                new( 0.00f, 0.026f, 0.030f, 0f, 0.000f)  // Wrist
            };
            return BuildLoftedMesh("HumanHandMesh", rings, 12);
        }
    }
}
