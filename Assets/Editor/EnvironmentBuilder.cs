using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RelicStack.Tools
{
    /// Builds the temple environment: materials, the boulder mesh, and the prefabs that EnvironmentFactory spawns from
    /// Resources/Environment. Every prefab is real size, with its base at y = 0 and its row starting at z = 0.
    /// Menu: Relic Stack > Build Environment. Batch: -executeMethod RelicStack.Tools.EnvironmentBuilder.BuildEnvironment
    public static class EnvironmentBuilder
    {
        private const string MaterialFolder = "Assets/Environment/Materials";
        private const string MeshFolder = "Assets/Environment/Meshes";
        private const string PrefabFolder = "Assets/Resources/Environment";
        private const string BoulderMeshPath = MeshFolder + "/Boulder.asset";

        private static readonly Color Orange = new Color(1f, 0.45f, 0.1f, 1f);
        private static readonly Color Yellow = new Color(1f, 0.85f, 0.3f, 1f);

        private static Material _stone;
        private static Material _mossStone;
        private static Material _boulder;
        private static Material _wood;
        private static Material _leaves;
        private static Material _vine;
        private static Material _grassFlat;
        private static Material _grassBlades;
        private static Material _rose;
        private static Material _flame;
        private static Material _coals;

        [MenuItem("Relic Stack/Build Environment")]
        public static void BuildEnvironment()
        {
            try
            {
                EnsureFolder(MaterialFolder);
                EnsureFolder(MeshFolder);
                EnsureFolder(PrefabFolder);

                CreateMaterials();
                Mesh boulder = CreateBoulderMesh();

                var pathMeshes = new Mesh[EnvironmentRules.GrassVariants];
                var sideMeshes = new Mesh[EnvironmentRules.GrassVariants];
                for (int v = 0; v < EnvironmentRules.GrassVariants; v++)
                {
                    pathMeshes[v] = SaveMesh(BuildPathGrassMesh(11 + 37 * v), "PathGrass" + v);
                    sideMeshes[v] = SaveMesh(BuildSideGrassMesh(101 + 53 * v), "SideGrass" + v);
                }

                SavePrefab(BuildRock(boulder));
                SavePrefab(BuildRockPile(boulder));
                SavePrefab(BuildFireBar());
                SavePrefab(BuildHangingBeam());
                for (int v = 0; v < EnvironmentRules.GrassVariants; v++)
                {
                    SavePrefab(BuildPathSlab(v, pathMeshes[v]));
                    SavePrefab(BuildSideGrass(v, sideMeshes[v]));
                }
                SavePrefab(BuildSideWall());
                SavePrefab(BuildPillar());
                SavePrefab(BuildTorch());
                SavePrefab(BuildJungleTree());
                SavePrefab(BuildGround());

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("Relic Stack: built the temple environment in " + PrefabFolder);
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogError("Relic Stack: environment build failed: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        // ---------- Materials ----------

        private static void CreateMaterials()
        {
            _stone = MakeMaterial("Stone", new Color(0.74f, 0.68f, 0.56f), "Universal Render Pipeline/Lit");
            _mossStone = MakeMaterial("MossStone", new Color(0.45f, 0.52f, 0.38f), "Universal Render Pipeline/Lit");
            _boulder = MakeMaterial("Boulder", new Color(0.42f, 0.44f, 0.4f), "Universal Render Pipeline/Lit");
            _wood = MakeMaterial("Wood", new Color(0.42f, 0.28f, 0.16f), "Universal Render Pipeline/Lit");
            _leaves = MakeMaterial("Leaves", new Color(0.22f, 0.5f, 0.24f), "Universal Render Pipeline/Lit");
            _vine = MakeMaterial("Vine", new Color(0.16f, 0.38f, 0.14f), "Universal Render Pipeline/Lit");
            _grassFlat = MakeMaterial("GrassFlat", GrassFlatColour, "Universal Render Pipeline/Lit");
            _grassBlades = MakeBladeMaterial();
            _rose = MakeMaterial("RosePetal", new Color(0.8f, 0.06f, 0.12f), "Universal Render Pipeline/Lit");
            _flame = MakeFlameMaterial();
            _coals = MakeMaterial("Coals", new Color(0.3f, 0.06f, 0.02f), "Universal Render Pipeline/Lit");
            _coals.EnableKeyword("_EMISSION");
            _coals.SetColor("_EmissionColor", new Color(1f, 0.4f, 0.06f) * 4f);
        }

        private static Material MakeMaterial(string name, Color color, string shaderName)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find(shaderName);
                if (shader == null) throw new System.Exception("Shader not found: " + shaderName);
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- Boulder mesh ----------

        /// A lumpy rock whose bounds are exactly one lane wide and one lane tall, standing on y = 0.
        private static Mesh CreateBoulderMesh()
        {
            if (AssetDatabase.LoadAssetAtPath<Mesh>(BoulderMeshPath) != null) AssetDatabase.DeleteAsset(BoulderMeshPath);

            const int rings = 10;
            const int segments = 14;
            var verts = new List<Vector3>();
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                for (int s = 0; s <= segments; s++)
                {
                    float theta = 2f * Mathf.PI * s / segments;
                    var dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    float lumps = 1f + 0.16f * Mathf.Sin(3.1f * dir.x + 1.7f * dir.z) * Mathf.Cos(2.3f * dir.y + 0.9f * dir.z)
                                  + 0.08f * Mathf.Sin(7.3f * dir.y + 5.1f * dir.x);
                    verts.Add(dir * (0.5f * lumps));
                }
            }

            var tris = new List<int>();
            int cols = segments + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * cols + s;
                    int b = a + cols;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
            }

            // Make the faces point outward. If most of them face inward, flip the winding.
            float facing = 0f;
            for (int i = 0; i < tris.Count; i += 3)
            {
                Vector3 p0 = verts[tris[i]], p1 = verts[tris[i + 1]], p2 = verts[tris[i + 2]];
                facing += Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), (p0 + p1 + p2) / 3f);
            }
            if (facing < 0f)
            {
                for (int i = 0; i < tris.Count; i += 3)
                {
                    (tris[i + 1], tris[i + 2]) = (tris[i + 2], tris[i + 1]);
                }
            }

            // Stretch each axis so the bounds are exactly the lane rock size, with the base on y = 0.
            Vector3 min = verts[0];
            Vector3 max = verts[0];
            foreach (Vector3 v in verts)
            {
                min = Vector3.Min(min, v);
                max = Vector3.Max(max, v);
            }
            Vector3 mid = (min + max) * 0.5f;
            var k = new Vector3(EnvironmentRules.RockWidth / (max.x - min.x),
                                EnvironmentRules.RockHeight / (max.y - min.y),
                                EnvironmentRules.RockDepth / (max.z - min.z));
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 v = verts[i];
                verts[i] = new Vector3((v.x - mid.x) * k.x, (v.y - min.y) * k.y, (v.z - mid.z) * k.z);
            }

            var mesh = new Mesh { name = "Boulder" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, BoulderMeshPath);
            return mesh;
        }

        // ---------- Prefabs ----------

        private static GameObject BuildRock(Mesh boulder)
        {
            GameObject root = new GameObject("Rock");
            Rock(root, "Boulder", boulder, Vector3.zero, Vector3.one);
            return root;
        }

        private static GameObject BuildRockPile(Mesh boulder)
        {
            GameObject root = new GameObject("RockPile");
            Rock(root, "BoulderA", boulder, Vector3.zero, new Vector3(2.2f, 2.6f, 2.0f));
            Rock(root, "BoulderB", boulder, new Vector3(1.8f, 0f, -0.6f), new Vector3(1.4f, 1.6f, 1.4f));
            Rock(root, "BoulderC", boulder, new Vector3(-1.5f, 0f, 0.8f), new Vector3(1.2f, 1.2f, 1.2f));
            return root;
        }

        /// A stone trough across the full width, with flames rising from it to the jump line.
        private static GameObject BuildFireBar()
        {
            GameObject root = new GameObject("FireBar");
            Box(root, "Trough", new Vector3(0f, EnvironmentRules.FireTroughHeight * 0.5f, 0f),
                new Vector3(EnvironmentRules.BarWidth, EnvironmentRules.FireTroughHeight, 1f), _stone);
            // Glowing coals along the top of the trough, just above its rim
            Box(root, "Coals", new Vector3(0f, EnvironmentRules.FireTroughHeight + 0.03f, 0f),
                new Vector3(EnvironmentRules.BarWidth - 0.2f, 0.06f, 0.7f), _coals);
            float rise = EnvironmentRules.LowBarTop - EnvironmentRules.FireTroughHeight;
            Flames(root, "Flames", new Vector3(0f, EnvironmentRules.FireTroughHeight, 0f),
                   new Vector3(EnvironmentRules.BarWidth, 0.05f, 0.8f), rise, 0.5f, 260f, 0.85f);
            // A few sparks drift up to the same jump line
            Flames(root, "Embers", new Vector3(0f, EnvironmentRules.FireTroughHeight, 0f),
                   new Vector3(EnvironmentRules.BarWidth, 0.05f, 0.8f), rise, 0.7f, 10f, 0.06f);
            return root;
        }

        /// A stone arch across the path. The lintel fills HighBarBottom to HighBarTop, which is the slide window.
        private static GameObject BuildHangingBeam()
        {
            GameObject root = new GameObject("HangingBeam");
            float beamHeight = EnvironmentRules.HighBarTop - EnvironmentRules.HighBarBottom;
            float beamMid = (EnvironmentRules.HighBarTop + EnvironmentRules.HighBarBottom) * 0.5f;
            float pillarX = EnvironmentRules.BarWidth * 0.5f + 0.6f;

            Box(root, "Lintel", new Vector3(0f, beamMid, 0f),
                new Vector3(EnvironmentRules.BarWidth + 0.6f, beamHeight, 1f), _stone);
            Box(root, "Cap", new Vector3(0f, EnvironmentRules.HighBarTop + 0.1f, 0f),
                new Vector3(EnvironmentRules.BarWidth + 1f, 0.2f, 1.2f), _mossStone);
            Box(root, "PillarLeft", new Vector3(-pillarX, EnvironmentRules.HighBarTop * 0.5f, 0f),
                new Vector3(0.8f, EnvironmentRules.HighBarTop, 1f), _mossStone);
            Box(root, "PillarRight", new Vector3(pillarX, EnvironmentRules.HighBarTop * 0.5f, 0f),
                new Vector3(0.8f, EnvironmentRules.HighBarTop, 1f), _mossStone);
            return root;
        }

        /// The walkway for one row: a mossy slab the width of the path, with darker edges.
        /// Flat grass under the path, with grass-coloured edges, and real grass blades standing on it.
        private static GameObject BuildPathSlab(int variant, Mesh grass)
        {
            GameObject root = new GameObject(EnvironmentRules.VariantName("PathSlab", variant));
            float half = EnvironmentRules.RowSpacing * 0.5f;
            Box(root, "Slab", new Vector3(0f, -0.1f, half),
                new Vector3(EnvironmentRules.PathWidth, 0.2f, EnvironmentRules.RowSpacing), _grassFlat);
            float edgeX = EnvironmentRules.PathWidth * 0.5f - 0.25f;
            Box(root, "EdgeLeft", new Vector3(-edgeX, 0.02f, half), new Vector3(0.5f, 0.24f, EnvironmentRules.RowSpacing), _grassFlat);
            Box(root, "EdgeRight", new Vector3(edgeX, 0.02f, half), new Vector3(0.5f, 0.24f, EnvironmentRules.RowSpacing), _grassFlat);
            AddMeshChild(root, "PathGrass", grass, _grassBlades);
            return root;
        }

        /// Grass beside the path, out to 22 m on each side, with a few red roses. Scenery only, so it never blocks the runner.
        private static GameObject BuildSideGrass(int variant, Mesh grass)
        {
            GameObject root = new GameObject(EnvironmentRules.VariantName("SideGrass", variant));
            AddMeshChild(root, "SideGrass", grass, _grassBlades, _rose);
            return root;
        }

        private static void AddMeshChild(GameObject parent, string name, Mesh mesh, params Material[] materials)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            child.AddComponent<MeshRenderer>().sharedMaterials = materials;
        }

        /// A temple wall beside the path, with hanging vines on both faces.
        private static GameObject BuildSideWall()
        {
            GameObject root = new GameObject("SideWall");
            float half = EnvironmentRules.RowSpacing * 0.5f;
            Box(root, "Wall", new Vector3(0f, EnvironmentRules.WallHeight * 0.5f, half),
                new Vector3(0.6f, EnvironmentRules.WallHeight, EnvironmentRules.RowSpacing), _stone);
            foreach (float z in new[] { 1.5f, 4.5f })
            {
                Box(root, "VineLeft", new Vector3(-0.31f, 1.0f, z), new Vector3(0.05f, 0.6f, 0.05f), _vine);
                Box(root, "VineRight", new Vector3(0.31f, 1.0f, z), new Vector3(0.05f, 0.6f, 0.05f), _vine);
            }
            return root;
        }

        /// A mossy column with a stone cap. Its base sits at the origin, so it stands on the path's edge.
        private static GameObject BuildPillar()
        {
            GameObject root = new GameObject("Pillar");
            Box(root, "Column", new Vector3(0f, EnvironmentRules.PillarHeight * 0.5f, 0f),
                new Vector3(1.2f, EnvironmentRules.PillarHeight, 1.2f), _mossStone);
            Box(root, "Cap", new Vector3(0f, EnvironmentRules.PillarHeight + 0.2f, 0f),
                new Vector3(1.5f, 0.4f, 1.5f), _stone);
            return root;
        }

        /// A small brazier. Its base is at the origin, so the pillar code can put it on the pillar's cap.
        private static GameObject BuildTorch()
        {
            GameObject root = new GameObject("Torch");
            Cylinder(root, "Bowl", Vector3.zero, 0.25f, 0.3f, _wood);
            Flames(root, "Fire", new Vector3(0f, 0.3f, 0f), new Vector3(0.15f, 0.02f, 0.15f), 0.45f, 0.4f, 25f, 0.3f);
            return root;
        }

        private static GameObject BuildJungleTree()
        {
            GameObject root = new GameObject("JungleTree");
            Cylinder(root, "Trunk", Vector3.zero, 0.35f, 6f, _wood);
            Sphere(root, "CanopyA", new Vector3(0f, 6.4f, 0f), 2.2f, _leaves);
            Sphere(root, "CanopyB", new Vector3(0.9f, 7.2f, 0.4f), 1.8f, _leaves);
            Sphere(root, "CanopyC", new Vector3(-0.9f, 6.9f, -0.5f), 1.6f, _leaves);
            return root;
        }

        /// Flat grass under the run. Its top sits just below the path, so the two never flicker. SceneryGenerator moves it.
        private static GameObject BuildGround()
        {
            GameObject root = new GameObject("Ground");
            Box(root, "Moss", new Vector3(0f, -0.25f, 0f), new Vector3(120f, 0.4f, 400f), _grassFlat);
            return root;
        }

        // ---------- Grass ----------

        private const string BladeTexturePath = "Assets/Environment/Textures/GrassBlades.png";
        private const int BladeColumns = 8; // each column is one shade, and every blade picks one at random
        private const int BladeRows = 32;   // rows run from the root (bottom) to the tip (top)
        private static readonly Color GrassRoot = new Color(0.26f, 0.42f, 0.16f, 1f);
        private static readonly Color GrassTip = new Color(0.68f, 0.88f, 0.46f, 1f);
        private static readonly Color GrassFlatColour = new Color(0.46f, 0.66f, 0.3f, 1f);

        /// Blades are thin triangles, shaded dark at the root and light at the tip. Their normals point up, so they
        /// catch the light the same way as the flat grass beside them.
        private static Material MakeBladeMaterial()
        {
            EnsureFolder("Assets/Environment/Textures");
            WriteBladeTexture();
            AssetDatabase.ImportAsset(BladeTexturePath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(BladeTexturePath);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            Material mat = MakeMaterial("GrassBlades", Color.white, "Universal Render Pipeline/Lit");
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(BladeTexturePath));
            mat.SetFloat("_Cull", 0f); // blades are thin, so both faces draw
            mat.doubleSidedGI = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void WriteBladeTexture()
        {
            var rng = new System.Random(7);
            var pixels = new Color[BladeColumns * BladeRows];
            for (int col = 0; col < BladeColumns; col++)
            {
                float shift = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.07f; // this shade runs a little lighter or darker
                for (int row = 0; row < BladeRows; row++)
                {
                    float t = Mathf.Pow((row + 0.5f) / BladeRows, 0.85f);
                    Color c = Color.Lerp(GrassRoot, GrassTip, t);
                    c.r = Mathf.Clamp01(c.r + shift);
                    c.g = Mathf.Clamp01(c.g + shift);
                    c.b = Mathf.Clamp01(c.b + shift * 0.5f);
                    pixels[row * BladeColumns + col] = c;
                }
            }
            var tex = new Texture2D(BladeColumns, BladeRows, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply();
            string disk = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), BladeTexturePath);
            System.IO.File.WriteAllBytes(disk, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        /// Builds grass as real geometry. A blade is a thin triangle that stands up from the ground and leans a little.
        /// A rose is a green stem with two leaves and a red bloom with five petals. Blades go in submesh 0 and blooms
        /// in submesh 1, so each gets its own material.
        private sealed class GrassMesh
        {
            private readonly System.Random _rng;
            private readonly List<Vector3> _verts = new List<Vector3>();
            private readonly List<Vector3> _normals = new List<Vector3>();
            private readonly List<Vector2> _uvs = new List<Vector2>();
            private readonly List<int> _blades = new List<int>();
            private readonly List<int> _blooms = new List<int>();

            public GrassMesh(int seed)
            {
                _rng = new System.Random(seed);
            }

            public float Range(float min, float max)
            {
                return min + (float)_rng.NextDouble() * (max - min);
            }

            public int Int(int min, int max)
            {
                return _rng.Next(min, max + 1);
            }

            /// Scatters clumps of blades over x in [xMin, xMax] and z in [zMin, zMax].
            public void Clumps(float xMin, float xMax, float zMin, float zMax, float perSquareMetre,
                               int bladesMin, int bladesMax, float heightMin, float heightMax)
            {
                int clumps = Mathf.RoundToInt((xMax - xMin) * (zMax - zMin) * perSquareMetre);
                for (int c = 0; c < clumps; c++)
                {
                    var centre = new Vector3(Range(xMin, xMax), 0f, Range(zMin, zMax));
                    int blades = Int(bladesMin, bladesMax);
                    for (int b = 0; b < blades; b++)
                    {
                        Vector3 at = centre + new Vector3(Range(-0.12f, 0.12f), 0f, Range(-0.12f, 0.12f));
                        float height = Range(heightMin, heightMax) * (_rng.NextDouble() < 0.2 ? 1.25f : 1f);
                        Blade(at, Range(0f, 360f), height, Range(0.035f, 0.06f), Range(0f, 0.12f), Column(-1));
                    }
                }
            }

            /// A rose: a green stem, two leaves, and a red bloom on top.
            public void Rose(Vector3 at)
            {
                float stem = Range(0.26f, 0.38f);
                Blade(at, Range(0f, 360f), stem, 0.025f, 0f, Column(0));
                for (int l = 0; l < 2; l++)
                {
                    Vector3 leafAt = at + new Vector3(Range(-0.03f, 0.03f), 0f, Range(-0.03f, 0.03f));
                    Blade(leafAt, Range(0f, 360f), Range(0.1f, 0.16f), 0.05f, Range(0.02f, 0.06f), Column(-1));
                }
                Bloom(at + Vector3.up * stem);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(_verts);
                mesh.SetNormals(_normals);
                mesh.SetUVs(0, _uvs);
                mesh.subMeshCount = _blooms.Count > 0 ? 2 : 1;
                mesh.SetTriangles(_blades, 0);
                if (_blooms.Count > 0) mesh.SetTriangles(_blooms, 1);
                mesh.RecalculateBounds();
                return mesh;
            }

            private float Column(int column)
            {
                int k = column < 0 ? _rng.Next(BladeColumns) : column;
                return (k + 0.5f) / BladeColumns;
            }

            private void Blade(Vector3 at, float yawDegrees, float height, float width, float lean, float u)
            {
                float yaw = yawDegrees * Mathf.Deg2Rad;
                var across = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)) * (width * 0.5f);
                var forward = new Vector3(-Mathf.Sin(yaw), 0f, Mathf.Cos(yaw)) * lean;
                int i = _verts.Count;
                _verts.Add(at - across);
                _verts.Add(at + across);
                _verts.Add(at + forward + Vector3.up * height);
                for (int k = 0; k < 3; k++) _normals.Add(Vector3.up);
                _uvs.Add(new Vector2(u - 0.04f, 0.02f));
                _uvs.Add(new Vector2(u + 0.04f, 0.02f));
                _uvs.Add(new Vector2(u, 0.98f));
                _blades.Add(i);
                _blades.Add(i + 1);
                _blades.Add(i + 2);
            }

            private void Bloom(Vector3 centre)
            {
                const float radius = 0.07f;
                const int rings = 4;
                const int segments = 8;
                int start = _verts.Count;
                for (int r = 0; r <= rings; r++)
                {
                    float phi = Mathf.PI * r / rings;
                    for (int s = 0; s <= segments; s++)
                    {
                        float theta = 2f * Mathf.PI * s / segments;
                        var dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                        _verts.Add(centre + new Vector3(dir.x * radius, dir.y * radius * 0.8f, dir.z * radius));
                        _normals.Add(dir.normalized);
                        _uvs.Add(Vector2.zero);
                    }
                }
                int ring = segments + 1;
                for (int r = 0; r < rings; r++)
                {
                    for (int s = 0; s < segments; s++)
                    {
                        int a = start + r * ring + s;
                        int b = a + ring;
                        _blooms.Add(a);
                        _blooms.Add(b);
                        _blooms.Add(a + 1);
                        _blooms.Add(a + 1);
                        _blooms.Add(b);
                        _blooms.Add(b + 1);
                    }
                }
                // five petals around the bloom, flared outward so it reads as a rose head
                for (int p = 0; p < 5; p++)
                {
                    float a0 = 2f * Mathf.PI * p / 5f;
                    Vector3 inner = centre + new Vector3(Mathf.Cos(a0), -0.01f, Mathf.Sin(a0)) * 0.05f;
                    Vector3 left = centre + new Vector3(Mathf.Cos(a0 - 0.5f), 0.02f, Mathf.Sin(a0 - 0.5f)) * 0.11f;
                    Vector3 right = centre + new Vector3(Mathf.Cos(a0 + 0.5f), 0.02f, Mathf.Sin(a0 + 0.5f)) * 0.11f;
                    int i = _verts.Count;
                    _verts.Add(inner);
                    _verts.Add(left);
                    _verts.Add(right);
                    for (int k = 0; k < 3; k++)
                    {
                        _normals.Add(Vector3.up);
                        _uvs.Add(Vector2.zero);
                    }
                    _blooms.Add(i);
                    _blooms.Add(i + 1);
                    _blooms.Add(i + 2);
                }
            }
        }

        private static Mesh BuildPathGrassMesh(int seed)
        {
            var grass = new GrassMesh(seed);
            grass.Clumps(-3.9f, 3.9f, 0f, EnvironmentRules.RowSpacing, 0.7f, 4, 6, 0.14f, 0.3f);
            return grass.ToMesh("PathGrass");
        }

        private static Mesh BuildSideGrassMesh(int seed)
        {
            var grass = new GrassMesh(seed);
            float depth = EnvironmentRules.RowSpacing;
            grass.Clumps(4.9f, 22f, 0f, depth, 1.2f, 4, 7, 0.22f, 0.5f);
            grass.Clumps(-22f, -4.9f, 0f, depth, 1.2f, 4, 7, 0.22f, 0.5f);
            int roses = grass.Int(1, 3);
            for (int r = 0; r < roses; r++)
            {
                float side = grass.Int(0, 1) == 0 ? -1f : 1f;
                grass.Rose(new Vector3(side * grass.Range(5.5f, 12f), 0f, grass.Range(0.5f, depth - 0.5f)));
            }
            return grass.ToMesh("SideGrass");
        }

        private static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = MeshFolder + "/" + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }

        // ---------- Flame texture ----------

        private const string FlameTexturePath = "Assets/Environment/Textures/FlameSoft.png";
        private const int FlameWidth = 64;
        private const int FlameHeight = 128;

        /// A flame tongue: wide at the bottom, pointed at the top, white-hot in the middle and orange at the soft edge.
        /// The edges wobble a little, so the shape doesn't read as a cut-out.
        private static void WriteFlameTexture()
        {
            EnsureFolder("Assets/Environment/Textures");
            var pixels = new Color[FlameWidth * FlameHeight];
            var inner = new Color(1f, 0.97f, 0.75f, 1f);
            var outer = new Color(1f, 0.42f, 0.08f, 1f);
            for (int y = 0; y < FlameHeight; y++)
            {
                float v = (y + 0.5f) / FlameHeight; // 0 at the bottom, 1 at the tip
                float width = 0.95f * Mathf.Pow(1f - v, 0.75f) + 0.03f;
                for (int x = 0; x < FlameWidth; x++)
                {
                    float u = (x + 0.5f) / FlameWidth * 2f - 1f; // -1 at the left edge, 1 at the right
                    float wobble = 1f + 0.12f * Mathf.Sin(7f * v + 3f * u) + 0.08f * Mathf.Sin(13f * v - 5f * u);
                    float d = Mathf.Abs(u) / Mathf.Max(0.001f, width * wobble); // 0 on the centre line, 1 at the edge
                    float alpha = Mathf.Clamp01((1f - d) * 2.4f) * Mathf.Lerp(1f, 0.2f, v);
                    float hot = Mathf.Clamp01(1f - d * 1.3f);
                    Color c = Color.Lerp(outer, inner, hot * hot);
                    c.a = alpha;
                    pixels[y * FlameWidth + x] = c;
                }
            }
            var tex = new Texture2D(FlameWidth, FlameHeight, TextureFormat.RGBA32, true);
            tex.SetPixels(pixels);
            tex.Apply();
            string disk = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), FlameTexturePath);
            System.IO.File.WriteAllBytes(disk, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        /// Soft additive flame: transparent, no depth writes, so overlapping tongues brighten each other.
        private static Material MakeFlameMaterial()
        {
            WriteFlameTexture();
            AssetDatabase.ImportAsset(FlameTexturePath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(FlameTexturePath);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            Material mat = MakeMaterial("Flame", Color.white, "Universal Render Pipeline/Particles/Unlit");
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(FlameTexturePath));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- Shape helpers ----------

        private static GameObject Box(GameObject parent, string name, Vector3 center, Vector3 size, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            Place(go, parent, name, center, size, mat);
            return go;
        }

        /// A unit cylinder is 1 wide and 2 tall, so the scale is halved in height. Its base sits at baseCenter.
        private static GameObject Cylinder(GameObject parent, string name, Vector3 baseCenter, float radius, float height, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            Place(go, parent, name, baseCenter + Vector3.up * (height * 0.5f),
                  new Vector3(radius * 2f, height * 0.5f, radius * 2f), mat);
            return go;
        }

        private static GameObject Sphere(GameObject parent, string name, Vector3 center, float radius, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            Place(go, parent, name, center, Vector3.one * (radius * 2f), mat);
            return go;
        }

        private static GameObject Rock(GameObject parent, string name, Mesh mesh, Vector3 localPos, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = _boulder;
            return go;
        }

        private static void Place(GameObject go, GameObject parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        /// Flames rise from localPos as soft, stretched tongues. Each one starts low, grows, then fades, and wobbles
        /// sideways with noise. Height is never noisy: the tallest tongue tops out exactly riseHeight above localPos,
        /// so the fire never climbs past the jump line.
        private static void Flames(GameObject parent, string name, Vector3 localPos, Vector3 boxSize,
                                   float riseHeight, float lifetime, float rate, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 1f;
            main.startLifetime = lifetime;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            // HDR colours, so the additive flames read brightly against the grass
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.6f, 0.75f, 0.3f, 1f), new Color(1.6f, 1.35f, 0.6f, 1f));
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 900;
            // Keep flames simulating when the camera can't see them yet. Unity pauses a system that has no
            // particles, so with the default culling the flames never start.
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = rate;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;

            ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            // Each tongue rises between 70% and 100% of riseHeight, so the tips flicker. The highest is riseHeight.
            // Unity needs all three velocity curves in the same mode, so x and z are ranges too.
            float rise = riseHeight / lifetime;
            velocity.y = new ParticleSystem.MinMaxCurve(rise * 0.7f, rise);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);

            ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.5f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.1f)));

            var fade = new Gradient();
            fade.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(new Color(1f, 0.75f, 0.35f), 0.35f),
                    new GradientColorKey(new Color(0.9f, 0.3f, 0.08f), 0.75f),
                    new GradientColorKey(new Color(0.4f, 0.1f, 0.05f), 1f),
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.1f),
                    new GradientAlphaKey(0.9f, 0.6f),
                    new GradientAlphaKey(0f, 1f),
                });
            ParticleSystem.ColorOverLifetimeModule colour = ps.colorOverLifetime;
            colour.enabled = true;
            colour.color = new ParticleSystem.MinMaxGradient(fade);

            // Sideways noise makes the tongues lick and sway. Vertical noise is off, so the height stays exact.
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.separateAxes = true;
            noise.strengthX = 0.25f;
            noise.strengthY = 0f;
            noise.strengthZ = 0.25f;
            noise.frequency = 1.2f;
            noise.scrollSpeed = 1f;
            noise.damping = true;

            // Stretched billboards lean along the direction of travel, so each tongue reads as rising flame
            ParticleSystemRenderer rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.velocityScale = 0.2f;
            rend.lengthScale = 1.2f;
            rend.sharedMaterial = _flame;
        }

        private static void SavePrefab(GameObject root)
        {
            string path = PrefabFolder + "/" + root.name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) AssetDatabase.DeleteAsset(path);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
