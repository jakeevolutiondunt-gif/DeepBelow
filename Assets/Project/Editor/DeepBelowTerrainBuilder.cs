using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DeepBelowTerrainBuilder : EditorWindow
{
    private const string RootFolder = "Assets/_Project/Terrain/Generated";
    private const string TerrainDataPath = RootFolder + "/TD_JungleTerrain.asset";
    private const string GroundTexturePath = RootFolder + "/TEX_Terrain_Ground.png";
    private const string RockTexturePath = RootFolder + "/TEX_Terrain_Rock.png";
    private const string GrassTexturePath = RootFolder + "/TEX_Terrain_Grass.png";
    private const string GroundLayerPath = RootFolder + "/TL_Ground.terrainlayer";
    private const string RockLayerPath = RootFolder + "/TL_Rock.terrainlayer";
    private const string GrassLayerPath = RootFolder + "/TL_Grass.terrainlayer";
    private const string RootObjectName = "Jungle Terrain System";

    private Vector3 terrainPosition = new Vector3(-21f, -0.045f, 3f);
    private Vector3 terrainSize = new Vector3(42f, 20f, 34f);
    private int heightmapResolution = 129;
    private int alphamapResolution = 256;
    private bool createVegetation = true;
    private bool replaceOldJungleFloor = true;

    private Material groundMaterial;
    private Material rockMaterial;
    private Material trunkMaterial;
    private Material leafMaterial;
    private Material fernMaterial;

    [MenuItem("DEEP BELOW/Terrain Builder")]
    public static void Open()
    {
        GetWindow<DeepBelowTerrainBuilder>("DEEP BELOW Terrain");
    }

    private void OnGUI()
    {
        GUILayout.Space(8);
        EditorGUILayout.LabelField("DEEP BELOW — Terrain Builder v1.0", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Creates a Unity Terrain for the jungle outside the cave, with three generated texture layers and optional low-poly vegetation. Designed for the current IntroCinematic scene.", MessageType.Info);

        GUILayout.Space(8);
        EditorGUILayout.LabelField("Terrain Placement", EditorStyles.boldLabel);
        terrainPosition = EditorGUILayout.Vector3Field("Position", terrainPosition);
        terrainSize = EditorGUILayout.Vector3Field("Size", terrainSize);
        heightmapResolution = EditorGUILayout.IntPopup("Heightmap Resolution", heightmapResolution,
            new[] { "65", "129", "257" }, new[] { 65, 129, 257 });
        alphamapResolution = EditorGUILayout.IntPopup("Texture Resolution", alphamapResolution,
            new[] { "128", "256", "512" }, new[] { 128, 256, 512 });

        GUILayout.Space(6);
        createVegetation = EditorGUILayout.ToggleLeft("Create trees, rocks and ferns", createVegetation);
        replaceOldJungleFloor = EditorGUILayout.ToggleLeft("Replace generated Jungle Floor cube", replaceOldJungleFloor);

        GUILayout.Space(12);
        GUI.backgroundColor = new Color(0.55f, 0.85f, 0.65f);
        if (GUILayout.Button("BUILD JUNGLE TERRAIN", GUILayout.Height(38)))
            BuildTerrain();
        GUI.backgroundColor = Color.white;

        if (GUILayout.Button("REMOVE GENERATED TERRAIN", GUILayout.Height(24)))
            RemoveGeneratedTerrain();

        EditorGUILayout.HelpBox("Default placement: X -21, Y -0.045, Z 3. Size: 42 × 20 × 34. Keeps the central route clear near the cave exit.", MessageType.None);
    }

    private void BuildTerrain()
    {
        if (SceneManager.GetActiveScene().name != "IntroCinematic")
        {
            if (!EditorUtility.DisplayDialog("Different scene", "The active scene is not named IntroCinematic. Build the jungle terrain in the currently open scene anyway?", "Build", "Cancel"))
                return;
        }

        if (!EditorUtility.DisplayDialog("Build jungle terrain", "The generated Jungle Terrain System will be replaced. The existing cave will not be rebuilt. Continue?", "Build", "Cancel"))
            return;

        EnsureFolder("Assets/_Project");
        EnsureFolder("Assets/_Project/Terrain");
        EnsureFolder(RootFolder);

        RemoveGeneratedRootOnly();
        CreateMaterials();
        CreateOrUpdateTexture(GroundTexturePath, new Color(0.20f, 0.16f, 0.095f), new Color(0.31f, 0.25f, 0.14f), 1201, 0.18f);
        CreateOrUpdateTexture(RockTexturePath, new Color(0.20f, 0.21f, 0.20f), new Color(0.38f, 0.38f, 0.34f), 2202, 0.22f);
        CreateOrUpdateTexture(GrassTexturePath, new Color(0.075f, 0.16f, 0.045f), new Color(0.20f, 0.31f, 0.075f), 3303, 0.2f);
        AssetDatabase.Refresh();

        TerrainLayer groundLayer = CreateTerrainLayer(GroundLayerPath, GroundTexturePath, new Vector2(8f, 8f));
        TerrainLayer rockLayer = CreateTerrainLayer(RockLayerPath, RockTexturePath, new Vector2(7f, 7f));
        TerrainLayer grassLayer = CreateTerrainLayer(GrassLayerPath, GrassTexturePath, new Vector2(6f, 6f));

        if (AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath) != null)
            AssetDatabase.DeleteAsset(TerrainDataPath);

        TerrainData terrainData = new TerrainData();
        terrainData.name = "TD_JungleTerrain";
        terrainData.heightmapResolution = heightmapResolution;
        terrainData.alphamapResolution = alphamapResolution;
        terrainData.baseMapResolution = 256;
        terrainData.size = terrainSize;
        terrainData.terrainLayers = new[] { groundLayer, rockLayer, grassLayer };
        terrainData.SetHeights(0, 0, GenerateHeights(heightmapResolution));
        terrainData.SetAlphamaps(0, 0, GenerateAlphamaps(alphamapResolution, terrainSize));
        AssetDatabase.CreateAsset(terrainData, TerrainDataPath);

        GameObject root = new GameObject(RootObjectName);
        Undo.RegisterCreatedObjectUndo(root, "Create DEEP BELOW Jungle Terrain");

        GameObject terrainObject = Terrain.CreateTerrainGameObject(terrainData);
        terrainObject.name = "Jungle Terrain — 3 Texture Layers";
        terrainObject.transform.SetParent(root.transform, false);
        terrainObject.transform.position = terrainPosition;
        Terrain terrain = terrainObject.GetComponent<Terrain>();
        terrain.drawInstanced = true;
        terrain.heightmapPixelError = 5f;
        terrain.basemapDistance = 1000f;
        TerrainCollider terrainCollider = terrainObject.GetComponent<TerrainCollider>();
        terrainCollider.terrainData = terrainData;

        if (replaceOldJungleFloor)
        {
            GameObject oldFloor = GameObject.Find("Jungle Floor");
            if (oldFloor != null)
                Undo.DestroyObjectImmediate(oldFloor);
        }

        if (createVegetation)
            CreateVegetation(root.transform, terrain);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeGameObject = root;
        EditorUtility.DisplayDialog("Terrain created", "Jungle Terrain has been created with three texture layers, gentle terrain variation and low-poly vegetation. Check the Scene and Game views.", "OK");
    }

    private void CreateMaterials()
    {
        groundMaterial = MakeMaterial("MAT_TerrainBuilder_Ground", new Color(0.19f, 0.16f, 0.10f));
        rockMaterial = MakeMaterial("MAT_TerrainBuilder_Rock", new Color(0.27f, 0.27f, 0.24f));
        trunkMaterial = MakeMaterial("MAT_TerrainBuilder_Trunk", new Color(0.19f, 0.105f, 0.055f));
        leafMaterial = MakeMaterial("MAT_TerrainBuilder_Leaves", new Color(0.075f, 0.20f, 0.055f));
        fernMaterial = MakeMaterial("MAT_TerrainBuilder_Fern", new Color(0.16f, 0.29f, 0.065f));
    }

    private Material MakeMaterial(string materialName, Color color)
    {
        string path = RootFolder + "/" + materialName + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        EditorUtility.SetDirty(material);
        return material;
    }

    private void CreateOrUpdateTexture(string path, Color dark, Color light, int seed, float contrast)
    {
        const int resolution = 128;
        Texture2D texture = new Texture2D(resolution, resolution, TextureFormat.RGB24, false, true);
        texture.name = Path.GetFileNameWithoutExtension(path);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Bilinear;
        Random.State oldState = Random.state;
        Random.InitState(seed);
        float offsetX = Random.Range(0f, 1000f);
        float offsetY = Random.Range(0f, 1000f);
        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float n = Mathf.PerlinNoise((x + offsetX) * 0.075f, (y + offsetY) * 0.075f);
                float fine = Mathf.PerlinNoise((x + offsetY) * 0.23f, (y + offsetX) * 0.23f) * contrast;
                texture.SetPixel(x, y, Color.Lerp(dark, light, Mathf.Clamp01(n * 0.78f + fine)));
            }
        }
        texture.Apply();
        Random.state = oldState;
        File.WriteAllBytes(path, texture.EncodeToPNG());
        DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }
    }

    private TerrainLayer CreateTerrainLayer(string layerPath, string texturePath, Vector2 tileSize)
    {
        TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
        if (layer == null)
        {
            layer = new TerrainLayer();
            AssetDatabase.CreateAsset(layer, layerPath);
        }
        layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        layer.tileSize = tileSize;
        layer.tileOffset = Vector2.zero;
        EditorUtility.SetDirty(layer);
        return layer;
    }

    private float[,] GenerateHeights(int resolution)
    {
        float[,] heights = new float[resolution, resolution];
        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float nx = (float)x / (resolution - 1);
                float nz = (float)z / (resolution - 1);
                float worldX = Mathf.Lerp(terrainPosition.x, terrainPosition.x + terrainSize.x, nx);
                float worldZ = Mathf.Lerp(terrainPosition.z, terrainPosition.z + terrainSize.z, nz);

                float broad = Mathf.PerlinNoise((worldX + 41f) * 0.055f, (worldZ + 13f) * 0.055f) * 0.018f;
                float detail = Mathf.PerlinNoise((worldX + 8f) * 0.19f, (worldZ - 4f) * 0.19f) * 0.004f;
                float edge = Mathf.Clamp01((Mathf.Abs(worldX) - 4.5f) / 8f);
                float distanceFromEntrance = Mathf.Clamp01((worldZ - 8f) / 12f);
                float relief = (broad + detail) * edge * distanceFromEntrance;
                heights[z, x] = Mathf.Clamp01(relief);
            }
        }
        return heights;
    }

    private float[,,] GenerateAlphamaps(int resolution, Vector3 size)
    {
        float[,,] maps = new float[resolution, resolution, 3];
        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float nx = (float)x / (resolution - 1);
                float nz = (float)z / (resolution - 1);
                float worldX = Mathf.Lerp(terrainPosition.x, terrainPosition.x + size.x, nx);
                float worldZ = Mathf.Lerp(terrainPosition.z, terrainPosition.z + size.z, nz);
                float noise = Mathf.PerlinNoise((worldX + 23f) * 0.16f, (worldZ + 19f) * 0.16f);
                float path = Mathf.Clamp01(1f - Mathf.Abs(worldX) / 5.2f) * Mathf.Clamp01(1f - Mathf.Abs(worldZ - 12f) / 16f);
                float rock = Mathf.Clamp01((noise - 0.57f) * 3.5f);
                float grass = Mathf.Clamp01((noise - 0.28f) * 1.7f) * (1f - path) * (1f - rock * 0.65f);
                float ground = Mathf.Max(0.05f, 1f - rock - grass);
                float total = ground + rock + grass;
                maps[z, x, 0] = ground / total;
                maps[z, x, 1] = rock / total;
                maps[z, x, 2] = grass / total;
            }
        }
        return maps;
    }

    private void CreateVegetation(Transform parent, Terrain terrain)
    {
        GameObject vegetation = new GameObject("Low Poly Jungle Vegetation");
        vegetation.transform.SetParent(parent, false);
        Random.State oldState = Random.state;
        Random.InitState(7719);

        // Trees are placed along the sides and at the far end, leaving the central escape lane clear.
        for (int i = 0; i < 22; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * Random.Range(7f, 18f);
            float z = Random.Range(9f, 34f);
            float height = Random.Range(5.5f, 8.5f);
            float surfaceY = terrain.SampleHeight(new Vector3(x, terrainPosition.y, z)) + terrainPosition.y;
            CreateTree(vegetation.transform, new Vector3(x, surfaceY, z), height);
        }

        // Rocks and fern clusters decorate the margins; no props are placed in the central run-up.
        for (int i = 0; i < 34; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * Random.Range(5.5f, 18f);
            float z = Random.Range(5f, 34f);
            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = "Jungle Rock";
            rock.transform.SetParent(vegetation.transform, false);
            float surfaceY = terrain.SampleHeight(new Vector3(x, terrainPosition.y, z)) + terrainPosition.y;
            rock.transform.position = new Vector3(x, surfaceY + 0.25f, z);
            rock.transform.localScale = new Vector3(Random.Range(0.55f, 1.5f), Random.Range(0.35f, 0.85f), Random.Range(0.55f, 1.35f));
            rock.transform.rotation = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(0f, 360f), Random.Range(-12f, 12f));
            rock.GetComponent<Renderer>().sharedMaterial = rockMaterial;
            DestroyImmediate(rock.GetComponent<Collider>());
        }

        for (int i = 0; i < 28; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * Random.Range(5.3f, 13f);
            float z = Random.Range(6f, 30f);
            float surfaceY = terrain.SampleHeight(new Vector3(x, terrainPosition.y, z)) + terrainPosition.y;
            CreateFern(vegetation.transform, new Vector3(x, surfaceY + 0.05f, z), Random.Range(0.65f, 1.2f));
        }

        Random.state = oldState;
    }

    private void CreateTree(Transform parent, Vector3 position, float height)
    {
        GameObject tree = new GameObject("Low Poly Jungle Tree");
        tree.transform.SetParent(parent, false);
        tree.transform.position = new Vector3(position.x, terrainPosition.y, position.z);

        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Tree Trunk";
        trunk.transform.SetParent(tree.transform, false);
        trunk.transform.localPosition = new Vector3(0f, height * 0.34f, 0f);
        trunk.transform.localScale = new Vector3(0.32f, height * 0.36f, 0.32f);
        trunk.GetComponent<Renderer>().sharedMaterial = trunkMaterial;
        DestroyImmediate(trunk.GetComponent<Collider>());

        for (int i = 0; i < 3; i++)
        {
            GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "Faceted Tree Crown";
            crown.transform.SetParent(tree.transform, false);
            float y = height * (0.53f + i * 0.12f);
            crown.transform.localPosition = new Vector3(Random.Range(-0.25f, 0.25f), y, Random.Range(-0.25f, 0.25f));
            float scale = height * (0.30f - i * 0.035f);
            crown.transform.localScale = new Vector3(scale * 1.15f, scale * 0.82f, scale);
            crown.GetComponent<Renderer>().sharedMaterial = leafMaterial;
            DestroyImmediate(crown.GetComponent<Collider>());
        }
    }

    private void CreateFern(Transform parent, Vector3 position, float scale)
    {
        GameObject fern = new GameObject("Low Poly Fern");
        fern.transform.SetParent(parent, false);
        fern.transform.position = position;
        for (int i = 0; i < 7; i++)
        {
            float angle = i * (360f / 7f);
            GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            leaf.name = "Fern Frond";
            leaf.transform.SetParent(fern.transform, false);
            leaf.transform.localPosition = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0.32f * scale, 0.42f * scale);
            leaf.transform.localRotation = Quaternion.Euler(-48f, angle, Random.Range(-10f, 10f));
            leaf.transform.localScale = new Vector3(0.09f * scale, 0.48f * scale, 0.20f * scale);
            leaf.GetComponent<Renderer>().sharedMaterial = fernMaterial;
            DestroyImmediate(leaf.GetComponent<Collider>());
        }
    }

    private void RemoveGeneratedTerrain()
    {
        if (!EditorUtility.DisplayDialog("Remove generated terrain", "Delete the generated Jungle Terrain System from the active scene? Terrain assets will remain in the project.", "Remove", "Cancel"))
            return;
        RemoveGeneratedRootOnly();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    private void RemoveGeneratedRootOnly()
    {
        GameObject existing = GameObject.Find(RootObjectName);
        if (existing != null)
            Undo.DestroyObjectImmediate(existing);
    }

    private void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        string folder = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }
}
