using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DeepBelowSceneBuilder : EditorWindow
{
    private const string Root = "Assets/_Project";
    private const string SceneFolder = Root + "/Scenes";
    private const string MaterialFolder = Root + "/Art/Materials/Generated";
    private const string ScenePath = SceneFolder + "/IntroCinematic.unity";

    private bool createJungle = true;
    private bool createCave = true;
    private bool createCamera = true;
    private bool createCreatureHands = true;

    private Material rockMat;
    private Material darkRockMat;
    private Material groundMat;
    private Material leafMat;
    private Material leafLightMat;
    private Material trunkMat;
    private Material handMat;

    [MenuItem("DEEP BELOW/Scene Builder")]
    public static void Open()
    {
        GetWindow<DeepBelowSceneBuilder>("DEEP BELOW Builder");
    }

    private void OnGUI()
    {
        GUILayout.Space(8);
        EditorGUILayout.LabelField("DEEP BELOW — Scene Builder v2.1", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Builds a more natural low-poly cave entrance and jungle for the 15-second intro. The central escape route is kept clear.", MessageType.Info);

        GUILayout.Space(8);
        createCave = EditorGUILayout.ToggleLeft("Create natural cave and tunnel", createCave);
        createJungle = EditorGUILayout.ToggleLeft("Create dense jungle environment", createJungle);
        createCamera = EditorGUILayout.ToggleLeft("Create cinematic camera and markers", createCamera);
        createCreatureHands = EditorGUILayout.ToggleLeft("Create creature hand placeholders", createCreatureHands);

        GUILayout.Space(12);
        GUI.backgroundColor = new Color(0.55f, 0.85f, 0.65f);
        if (GUILayout.Button("BUILD INTRO SCENE v2.1", GUILayout.Height(40)))
            BuildScene();
        GUI.backgroundColor = Color.white;

        EditorGUILayout.HelpBox("Output: " + ScenePath + "\nRebuilding replaces the current open scene. Save any manual changes first.", MessageType.None);

        GUILayout.Space(8);
        if (GUILayout.Button("ADD DENSE JUNGLE BACKDROP", GUILayout.Height(32)))
            AddJungleBackdropToCurrentScene();
        EditorGUILayout.HelpBox("Adds a dense natural tree and canopy screen to the existing jungle without rebuilding the scene or removing cameras and terrain.", MessageType.None);

        GUILayout.Space(6);
        if (GUILayout.Button("CLOSE OPEN CAVE SIDES AND ROOF", GUILayout.Height(32)))
            AddCaveExteriorRockMasses();
        EditorGUILayout.HelpBox("Adds exterior rock masses around the existing cave shell. Does not rebuild the scene or remove cameras and terrain.", MessageType.None);

        GUILayout.Space(6);
        if (GUILayout.Button("CLOSE REAR OF CAVE WITH DARKNESS", GUILayout.Height(32)))
            AddRearCaveDarkness();
        EditorGUILayout.HelpBox("Closes the deep rear opening with irregular dark rock and a subtle black particle veil.", MessageType.None);
    }

    private void AddJungleBackdropToCurrentScene()
    {
        GameObject jungle = GameObject.Find("Jungle — Dense Low Poly Vegetation");
        if (jungle == null)
        {
            EditorUtility.DisplayDialog("Jungle not found", "The existing Jungle — Dense Low Poly Vegetation group was not found in the active scene.", "OK");
            return;
        }

        if (jungle.transform.Find("Jungle Background Screen") != null)
        {
            EditorUtility.DisplayDialog("Backdrop already exists", "The dense jungle backdrop has already been added.", "OK");
            return;
        }

        EnsureAssetFolder(Root);
        EnsureAssetFolder(MaterialFolder);
        CreateMaterials();

        GameObject backdrop = CreateGroup("Jungle Background Screen", jungle.transform);
        Random.State oldState = Random.state;
        Random.InitState(6421);

        // A staggered line of tall trees closes the distant view without blocking the central path.
        for (int i = 0; i < 12; i++)
        {
            float x = -24f + i * 4.35f + Random.Range(-0.7f, 0.7f);
            float z = Random.Range(34f, 37f);
            CreateTree(backdrop.transform, new Vector3(x, 0f, z), Random.Range(9f, 12f));
        }

        // Overlapping upper crowns hide gaps of sky between the distant trees.
        for (int i = 0; i < 18; i++)
        {
            float x = -24f + i * 2.8f + Random.Range(-0.8f, 0.8f);
            float y = Random.Range(7.5f, 10.5f);
            float z = Random.Range(34f, 38f);
            Vector3 scale = new Vector3(Random.Range(3.0f, 4.8f), Random.Range(2.4f, 3.8f), Random.Range(2.8f, 4.2f));
            CreateLowPolyRock("Overlapping Jungle Canopy", new Vector3(x, y, z), scale,
                i % 3 == 0 ? leafLightMat : leafMat, backdrop.transform, 7, 3);
        }

        // Dense side growth prevents the viewer from seeing beyond the forest edges.
        for (int sideIndex = 0; sideIndex < 2; sideIndex++)
        {
            float side = sideIndex == 0 ? -1f : 1f;
            for (int i = 0; i < 7; i++)
            {
                float x = side * Random.Range(18f, 23f);
                float z = 10f + i * 4.2f + Random.Range(-1.0f, 1.0f);
                CreateTree(backdrop.transform, new Vector3(x, 0f, z), Random.Range(7f, 10f));
            }
        }

        // Low foliage fills the gaps near the ground while keeping the escape lane clear.
        for (int i = 0; i < 18; i++)
        {
            float x = -22f + i * 2.6f + Random.Range(-0.5f, 0.5f);
            CreateBush(backdrop.transform, new Vector3(x, Random.Range(0.25f, 0.65f), Random.Range(33f, 36f)), Random.Range(1.8f, 2.8f));
        }

        Random.state = oldState;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = backdrop;
        EditorUtility.DisplayDialog("Jungle backdrop added", "A dense tree line, overlapping canopy and side vegetation have been added. Your cameras and Terrain were left untouched. Save the scene with Ctrl+S.", "OK");
    }

    private void AddCaveExteriorRockMasses()
    {
        GameObject cave = GameObject.Find("Natural Cave — Arched Tunnel");
        if (cave == null)
        {
            EditorUtility.DisplayDialog("Cave not found", "The existing Natural Cave — Arched Tunnel group was not found in the active scene.", "OK");
            return;
        }

        if (cave.transform.Find("Exterior Rock Closure") != null)
        {
            EditorUtility.DisplayDialog("Already added", "The exterior cave rock masses have already been added.", "OK");
            return;
        }

        EnsureAssetFolder(Root);
        EnsureAssetFolder(MaterialFolder);
        CreateMaterials();

        GameObject closure = CreateGroup("Exterior Rock Closure", cave.transform);
        Random.State oldState = Random.state;
        Random.InitState(5187);

        // Broad side masses overlap the open edges of the arched shell from the outside.
        for (int sideIndex = 0; sideIndex < 2; sideIndex++)
        {
            float side = sideIndex == 0 ? -1f : 1f;
            for (int i = 0; i < 5; i++)
            {
                float z = -19f + i * 5.2f;
                Vector3 position = new Vector3(side * Random.Range(6.0f, 6.7f), Random.Range(1.0f, 1.8f), z);
                Vector3 scale = new Vector3(Random.Range(3.0f, 3.8f), Random.Range(3.7f, 4.8f), Random.Range(5.5f, 7.5f));
                GameObject mass = CreateLowPolyRock("Outer Cave Side Rock", position, scale,
                    i % 3 == 0 ? darkRockMat : rockMat, closure.transform, 8, 4);
                mass.transform.rotation = Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(-12f, 12f), Random.Range(-8f, 8f));
            }
        }

        // A broken, overlapping stone roof hides the open top without creating a flat slab.
        for (int i = 0; i < 7; i++)
        {
            float z = -20f + i * 3.7f;
            Vector3 position = new Vector3(Random.Range(-1.0f, 1.0f), Random.Range(5.2f, 5.9f), z);
            Vector3 scale = new Vector3(Random.Range(4.8f, 6.2f), Random.Range(2.0f, 2.8f), Random.Range(4.5f, 6.0f));
            GameObject mass = CreateLowPolyRock("Outer Cave Roof Rock", position, scale,
                i % 3 == 0 ? darkRockMat : rockMat, closure.transform, 8, 4);
            mass.transform.rotation = Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(-10f, 10f), Random.Range(-8f, 8f));
        }

        // Larger irregular shoulders frame the mouth and blend the tunnel into the cliff.
        CreateLowPolyRock("Outer Entrance Left Cliff", new Vector3(-6.0f, 2.0f, 2.5f), new Vector3(4.2f, 4.8f, 4.8f), rockMat, closure.transform, 8, 4);
        CreateLowPolyRock("Outer Entrance Right Cliff", new Vector3(6.0f, 2.0f, 2.5f), new Vector3(4.2f, 4.8f, 4.8f), rockMat, closure.transform, 8, 4);
        CreateLowPolyRock("Outer Entrance Overhang", new Vector3(0f, 6.0f, 2.0f), new Vector3(8.5f, 3.2f, 4.8f), darkRockMat, closure.transform, 9, 4);

        Random.state = oldState;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = closure;
        EditorUtility.DisplayDialog("Cave exterior closed", "Irregular rock masses have been added over the open side and roof areas. The central tunnel opening remains clear. Save the scene with Ctrl+S.", "OK");
    }

    private void AddRearCaveDarkness()
    {
        GameObject cave = GameObject.Find("Natural Cave — Arched Tunnel");
        if (cave == null)
        {
            EditorUtility.DisplayDialog("Cave not found", "The existing Natural Cave — Arched Tunnel group was not found in the active scene.", "OK");
            return;
        }

        if (cave.transform.Find("Rear Cave Darkness") != null)
        {
            EditorUtility.DisplayDialog("Already added", "The rear cave darkness has already been added.", "OK");
            return;
        }

        EnsureAssetFolder(Root);
        EnsureAssetFolder(MaterialFolder);
        CreateMaterials();

        GameObject rear = CreateGroup("Rear Cave Darkness", cave.transform);
        Random.State oldState = Random.state;
        Random.InitState(7731);

        // An uneven rock barrier closes the far end of the tunnel, behind the cave-run camera.
        for (int i = 0; i < 9; i++)
        {
            float x = -5.2f + i * 1.3f;
            float y = i % 2 == 0 ? 1.15f : 2.0f;
            Vector3 position = new Vector3(x, y, -23.6f + Random.Range(-0.45f, 0.45f));
            Vector3 scale = new Vector3(Random.Range(1.5f, 2.2f), Random.Range(2.0f, 3.0f), Random.Range(1.0f, 1.7f));
            GameObject rock = CreateLowPolyRock("Rear Blocking Rock", position, scale,
                i % 3 == 0 ? darkRockMat : rockMat, rear.transform, 7, 3);
            rock.transform.rotation = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(-10f, 10f), Random.Range(-12f, 12f));
        }

        // A dark central mass hides any remaining narrow gaps between the rocks.
        CreateLowPolyRock("Deep Rear Shadow Rock", new Vector3(0f, 2.0f, -24.0f),
            new Vector3(4.8f, 3.0f, 1.25f), darkRockMat, rear.transform, 8, 4);

        GameObject fog = new GameObject("Black Darkness Particles");
        fog.transform.SetParent(rear.transform, false);
        fog.transform.localPosition = new Vector3(0f, 2.0f, -21.8f);
        ParticleSystem particles = fog.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.loop = true;
        main.duration = 8f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.16f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
        main.startColor = new Color(0.005f, 0.006f, 0.008f, 0.78f);
        main.maxParticles = 36;
        var emission = particles.emission;
        emission.rateOverTime = 7f;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(8.5f, 4.5f, 0.8f);
        var velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
        velocity.y = new ParticleSystem.MinMaxCurve(-0.025f, 0.04f);
        var renderer = fog.GetComponent<ParticleSystemRenderer>();
        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (particleShader == null) particleShader = Shader.Find("Particles/Standard Unlit");
        if (particleShader != null)
        {
            Material fogMaterial = new Material(particleShader);
            fogMaterial.name = "MAT_Black Cave Fog";
            if (fogMaterial.HasProperty("_BaseColor")) fogMaterial.SetColor("_BaseColor", Color.black);
            if (fogMaterial.HasProperty("_Color")) fogMaterial.SetColor("_Color", Color.black);
            fogMaterial.color = Color.black;
            renderer.sharedMaterial = fogMaterial;
        }
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        particles.Play();

        Random.state = oldState;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = rear;
        EditorUtility.DisplayDialog("Rear cave closed", "A dark rock barrier and subtle black particle veil have been added to the rear of the tunnel. Check the Game view and save with Ctrl+S.", "OK");
    }

    private void BuildScene()
    {
        if (!EditorUtility.DisplayDialog("Build DEEP BELOW scene", "The current open scene will be replaced and saved as IntroCinematic.unity. Continue?", "Build", "Cancel"))
            return;

        EnsureAssetFolder(Root);
        EnsureAssetFolder(SceneFolder);
        EnsureAssetFolder(MaterialFolder);
        CreateMaterials();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "IntroCinematic";

        GameObject root = new GameObject("DEEP BELOW — Intro Scene");
        GameObject environment = CreateGroup("Environment", root.transform);
        GameObject lighting = CreateGroup("Lighting", root.transform);
        GameObject markers = CreateGroup("Cinematic Markers", root.transform);

        CreateLighting(lighting.transform);
        CreateGround(environment.transform);

        if (createCave) CreateCave(environment.transform);
        if (createJungle) CreateJungle(environment.transform);
        if (createCreatureHands) CreateHandPlaceholders(root.transform);
        if (createCamera) CreateCameraRig(root.transform, markers.transform);
        CreateTimelineMarkers(markers.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeGameObject = root;
        EditorUtility.DisplayDialog("Scene created", "IntroCinematic v2.1 created. Check the Game view: the cave path is open and the jungle begins beyond the cave mouth.", "OK");
    }

    private void CreateMaterials()
    {
        rockMat = MakeMaterial("MAT_Rock", new Color(0.22f, 0.23f, 0.22f));
        darkRockMat = MakeMaterial("MAT_DarkRock", new Color(0.075f, 0.085f, 0.085f));
        groundMat = MakeMaterial("MAT_JungleGround", new Color(0.16f, 0.19f, 0.105f));
        leafMat = MakeMaterial("MAT_JungleLeaves", new Color(0.075f, 0.22f, 0.075f));
        leafLightMat = MakeMaterial("MAT_JungleLeaves_Light", new Color(0.16f, 0.32f, 0.09f));
        trunkMat = MakeMaterial("MAT_TreeTrunk", new Color(0.20f, 0.12f, 0.065f));
        handMat = MakeMaterial("MAT_CreatureHands", new Color(0.43f, 0.48f, 0.43f));
    }

    private Material MakeMaterial(string materialName, Color color)
    {
        string path = MaterialFolder + "/" + materialName + ".mat";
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

    private void CreateGround(Transform parent)
    {
        CreatePrimitive("Jungle Floor", PrimitiveType.Cube, new Vector3(0, -0.65f, 16f), new Vector3(42f, 1.2f, 42f), groundMat, parent);
        CreatePrimitive("Cave Path Base", PrimitiveType.Cube, new Vector3(0, -0.55f, -8f), new Vector3(10f, 0.8f, 28f), darkRockMat, parent);

        // Broken stone plates along the margins add unevenness without obstructing the route.
        Random.InitState(3112);
        for (int i = 0; i < 22; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float z = Random.Range(-20f, 3f);
            float x = side * Random.Range(4.0f, 5.2f);
            GameObject slab = CreateLowPolyRock("Loose Floor Stone", new Vector3(x, -0.1f, z),
                new Vector3(Random.Range(0.8f, 1.8f), Random.Range(0.25f, 0.65f), Random.Range(0.8f, 1.8f)), rockMat, parent, 5, 3);
            slab.transform.rotation = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(0f, 360f), Random.Range(-12f, 12f));
        }
    }

    private void CreateCave(Transform parent)
    {
        GameObject cave = CreateGroup("Natural Cave — Arched Tunnel", parent);
        Random.InitState(9017);

        // A continuous arched shell replaces the oversized overlapping boulders.
        CreateTunnelShell(cave.transform);

        // Small irregular rock clusters break up the silhouette without narrowing the walking lane.
        for (int i = 0; i < 38; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float z = Random.Range(-21f, 2.2f);
            float x = side * Random.Range(4.0f, 4.65f);
            float y = Random.Range(0.35f, 1.15f);
            Vector3 scale = new Vector3(Random.Range(0.45f, 1.15f), Random.Range(0.45f, 1.25f), Random.Range(0.6f, 1.5f));
            GameObject rock = CreateLowPolyRock("Cave Wall Detail", new Vector3(x, y, z), scale,
                i % 4 == 0 ? darkRockMat : rockMat, cave.transform, 7, 3);
            rock.transform.rotation = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(0f, 360f), Random.Range(-12f, 12f));
        }

        // Sparse ceiling formations stay high and close to the sides of the tunnel.
        for (int i = 0; i < 9; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * Random.Range(2.2f, 3.65f);
            float z = Random.Range(-18f, 1.0f);
            float length = Random.Range(0.45f, 0.95f);
            GameObject spike = CreateLowPolyRock("Rock Stalactite", new Vector3(x, 3.65f - length * 0.25f, z),
                new Vector3(0.28f, length, 0.32f), darkRockMat, cave.transform, 5, 2);
        }

        // Natural entrance shoulders frame a wide, unobstructed opening.
        CreateLowPolyRock("Entrance Left Shoulder", new Vector3(-4.15f, 1.1f, 3.0f), new Vector3(1.7f, 2.5f, 1.8f), rockMat, cave.transform, 7, 3);
        CreateLowPolyRock("Entrance Right Shoulder", new Vector3(4.15f, 1.05f, 3.0f), new Vector3(1.7f, 2.4f, 1.8f), rockMat, cave.transform, 7, 3);
        CreateLowPolyRock("Entrance Crown Left", new Vector3(-1.75f, 4.05f, 3.0f), new Vector3(2.3f, 0.75f, 1.8f), darkRockMat, cave.transform, 7, 2);
        CreateLowPolyRock("Entrance Crown Right", new Vector3(1.85f, 4.1f, 3.0f), new Vector3(2.2f, 0.8f, 1.8f), rockMat, cave.transform, 7, 2);
    }

    private void CreateTunnelShell(Transform parent)
    {
        const int lengthSegments = 16;
        const int arcSegments = 18;
        const float startZ = -23f;
        const float endZ = 3.1f;
        Vector3[] vertices = new Vector3[(lengthSegments + 1) * (arcSegments + 1)];
        int[] triangles = new int[lengthSegments * arcSegments * 6];

        for (int zIndex = 0; zIndex <= lengthSegments; zIndex++)
        {
            float t = (float)zIndex / lengthSegments;
            float z = Mathf.Lerp(startZ, endZ, t);
            float centerX = Mathf.Sin(t * Mathf.PI * 1.35f) * 0.42f;
            float width = 4.45f + Mathf.Sin(t * Mathf.PI * 2.1f) * 0.22f;
            float height = 4.05f + Mathf.Sin(t * Mathf.PI * 1.7f) * 0.18f;

            for (int arc = 0; arc <= arcSegments; arc++)
            {
                float angle = Mathf.PI * arc / arcSegments;
                float irregular = 1f + Mathf.Sin(angle * 5f + t * 9f) * 0.025f + Mathf.Sin(t * 17f + angle * 3f) * 0.018f;
                float x = centerX + Mathf.Cos(angle) * width * irregular;
                float y = 0.05f + Mathf.Sin(angle) * height * irregular;
                vertices[zIndex * (arcSegments + 1) + arc] = new Vector3(x, y, z);
            }
        }

        int index = 0;
        for (int zIndex = 0; zIndex < lengthSegments; zIndex++)
        {
            for (int arc = 0; arc < arcSegments; arc++)
            {
                int a = zIndex * (arcSegments + 1) + arc;
                int b = a + 1;
                int c = a + arcSegments + 1;
                int d = c + 1;
                triangles[index++] = a; triangles[index++] = c; triangles[index++] = b;
                triangles[index++] = b; triangles[index++] = c; triangles[index++] = d;
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "Natural Arched Cave Shell";
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GameObject shell = new GameObject("Continuous Cave Wall And Ceiling");
        shell.transform.SetParent(parent, false);
        MeshFilter filter = shell.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = shell.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = rockMat;
    }

    private void CreateJungle(Transform parent)
    {
        GameObject jungle = CreateGroup("Jungle — Dense Low Poly Vegetation", parent);
        Random.InitState(2468);

        // Background forest wall; keep a broad central lane from the cave mouth into the clearing.
        for (int i = 0; i < 34; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * Random.Range(7.0f, 18f);
            float z = Random.Range(10f, 38f);
            CreateTree(jungle.transform, new Vector3(x, 0f, z), Random.Range(5.5f, 9.0f));
        }

        // A few trees frame the view but do not stand in the exit lane.
        CreateTree(jungle.transform, new Vector3(-7.0f, 0f, 8.5f), 7.5f);
        CreateTree(jungle.transform, new Vector3(7.2f, 0f, 9.5f), 8.2f);

        for (int i = 0; i < 42; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * Random.Range(4.8f, 16f);
            float z = Random.Range(7f, 31f);
            CreateBush(jungle.transform, new Vector3(x, Random.Range(0.25f, 0.75f), z), Random.Range(0.8f, 1.8f));
        }

        // Fern-like leaf fans near the ground, mainly at the sides of the path.
        for (int i = 0; i < 24; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            Vector3 position = new Vector3(side * Random.Range(4.5f, 10f), 0.0f, Random.Range(7f, 25f));
            CreateFern(jungle.transform, position, Random.Range(0.75f, 1.35f));
        }

        // Small stones at the forest edge, never in the central escape path.
        
    }

    private void CreateTree(Transform parent, Vector3 position, float height)
    {
        GameObject tree = CreateGroup("Jungle Tree", parent);
        tree.transform.position = position;
        float lean = Random.Range(-7f, 7f);
        GameObject trunk = CreatePrimitive("Tree Trunk", PrimitiveType.Cylinder, new Vector3(0f, height * 0.48f, 0f),
            new Vector3(Random.Range(0.28f, 0.48f), height * 0.5f, Random.Range(0.28f, 0.48f)), trunkMat, tree.transform, true);
        trunk.transform.localRotation = Quaternion.Euler(0f, 0f, lean);

        for (int i = 0; i < 5; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-1.0f, 1.0f), height * Random.Range(0.55f, 0.9f), Random.Range(-1.0f, 1.0f));
            GameObject crown = CreateLowPolyRock("Angular Tree Canopy", offset, new Vector3(Random.Range(1.8f, 3.0f), Random.Range(1.4f, 2.4f), Random.Range(1.8f, 3.0f)),
                i % 2 == 0 ? leafMat : leafLightMat, tree.transform, 6, 3, true);
            crown.transform.localRotation = Random.rotation;
        }
    }

    private void CreateBush(Transform parent, Vector3 position, float size)
    {
        GameObject bush = CreateGroup("Jungle Bush", parent);
        bush.transform.position = position;
        for (int i = 0; i < 4; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(0f, 0.45f), Random.Range(-0.45f, 0.45f));
            CreateLowPolyRock("Bush Leaf Cluster", offset, Vector3.one * size * Random.Range(0.55f, 0.9f),
                i % 2 == 0 ? leafMat : leafLightMat, bush.transform, 6, 3, true);
        }
    }

    private void CreateFern(Transform parent, Vector3 position, float size)
    {
        GameObject fern = CreateGroup("Fern", parent);
        fern.transform.position = position;
        for (int i = 0; i < 7; i++)
        {
            float angle = i * (360f / 7f);
            GameObject frond = CreatePrimitive("Fern Frond", PrimitiveType.Capsule, Vector3.zero,
                new Vector3(0.10f * size, 0.55f * size, 0.18f * size), i % 2 == 0 ? leafMat : leafLightMat, fern.transform, true);
            frond.transform.localPosition = new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad) * 0.35f * size, 0.45f * size, Mathf.Cos(angle * Mathf.Deg2Rad) * 0.35f * size);
            frond.transform.localRotation = Quaternion.Euler(-35f, angle, Random.Range(-18f, 18f));
        }
    }

    private void CreateHandPlaceholders(Transform parent)
    {
        GameObject hands = CreateGroup("Creature Hands — Animation Placeholder", parent);
        hands.transform.position = new Vector3(0f, 1.6f, 1.0f);

        GameObject left = CreateGroup("Left Hand", hands.transform);
        left.transform.localPosition = new Vector3(-0.78f, -0.05f, 0.15f);
        CreatePrimitive("Left Palm", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.42f, 0.55f, 0.22f), handMat, left.transform, true);
        for (int i = 0; i < 4; i++)
        {
            GameObject finger = CreatePrimitive("Left Finger " + i, PrimitiveType.Capsule,
                new Vector3(-0.23f + i * 0.15f, -0.42f, 0.04f), new Vector3(0.095f, 0.42f, 0.095f), handMat, left.transform, true);
            finger.transform.localRotation = Quaternion.Euler(0f, 0f, -12f + i * 8f);
        }

        GameObject right = CreateGroup("Right Hand", hands.transform);
        right.transform.localPosition = new Vector3(0.78f, -0.05f, 0.15f);
        CreatePrimitive("Right Palm", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.42f, 0.55f, 0.22f), handMat, right.transform, true);
        for (int i = 0; i < 4; i++)
        {
            GameObject finger = CreatePrimitive("Right Finger " + i, PrimitiveType.Capsule,
                new Vector3(-0.23f + i * 0.15f, -0.42f, 0.04f), new Vector3(0.095f, 0.42f, 0.095f), handMat, right.transform, true);
            finger.transform.localRotation = Quaternion.Euler(0f, 0f, -12f + i * 8f);
        }
        hands.SetActive(false);
    }

    private void CreateCameraRig(Transform parent, Transform markerParent)
    {
        GameObject cameraObject = new GameObject("Cinematic Camera");
        cameraObject.transform.SetParent(parent, false);
        cameraObject.transform.position = new Vector3(0f, 1.7f, -15f);
        cameraObject.transform.rotation = Quaternion.identity;
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 78f;
        camera.nearClipPlane = 0.05f;
        camera.farClipPlane = 220f;
        cameraObject.AddComponent<AudioListener>();

        CreateMarker("01_Run_Start", new Vector3(0f, 1.7f, -15f), Vector3.zero, markerParent);
        CreateMarker("02_Cave_Exit", new Vector3(0f, 1.7f, 2.0f), Vector3.zero, markerParent);
        CreateMarker("03_Jungle_Look_Around", new Vector3(0f, 1.7f, 8.0f), Vector3.zero, markerParent);
        CreateMarker("04_Creature_Grab", new Vector3(0f, 1.7f, 8.0f), new Vector3(0f, 180f, 0f), markerParent);
        CreateMarker("05_Title_Cut", new Vector3(0f, 1.7f, 8.0f), Vector3.zero, markerParent);
    }

    private void CreateTimelineMarkers(Transform parent)
    {
        string[] names = { "00-04s_Run", "04-07s_Exit", "07-11s_LookAround", "11-13s_Hands", "13-15s_Title" };
        float[] times = { 0f, 4f, 7f, 11f, 13f };
        GameObject group = CreateGroup("Cinematic Beats — Timeline Reference", parent);
        for (int i = 0; i < names.Length; i++)
        {
            GameObject beat = new GameObject(names[i] + " (" + times[i].ToString("0") + "s)");
            beat.transform.SetParent(group.transform, false);
            beat.transform.localPosition = new Vector3(0f, 0f, i * 0.5f);
        }
    }

    private void CreateLighting(Transform parent)
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.20f, 0.24f, 0.25f);
        RenderSettings.ambientEquatorColor = new Color(0.095f, 0.12f, 0.105f);
        RenderSettings.ambientGroundColor = new Color(0.025f, 0.03f, 0.025f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.30f, 0.38f, 0.29f);
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.008f;

        GameObject sunObject = new GameObject("Jungle Sun");
        sunObject.transform.SetParent(parent, false);
        sunObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        Light sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.35f;
        sun.color = new Color(1f, 0.88f, 0.70f);

        GameObject exitLightObject = new GameObject("Daylight At Cave Mouth");
        exitLightObject.transform.SetParent(parent, false);
        exitLightObject.transform.position = new Vector3(0f, 3.0f, 5.5f);
        Light exitLight = exitLightObject.AddComponent<Light>();
        exitLight.type = LightType.Point;
        exitLight.range = 15f;
        exitLight.intensity = 2.0f;
        exitLight.color = new Color(0.78f, 0.88f, 0.70f);
    }

    // Creates a deliberately faceted, irregular rock mesh. It uses no external models or packages.
    private GameObject CreateLowPolyRock(string objectName, Vector3 position, Vector3 scale, Material material,
        Transform parent, int segments = 6, int rings = 4, bool local = false)
    {
        GameObject obj = new GameObject(objectName);
        obj.transform.SetParent(parent, false);
        if (local)
        {
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
        }
        else
        {
            obj.transform.position = position;
            obj.transform.localScale = scale;
        }

        Mesh mesh = BuildFacetedRockMesh(segments, rings);
        mesh.name = objectName + "_Mesh";
        MeshFilter filter = obj.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        return obj;
    }

    private Mesh BuildFacetedRockMesh(int segments, int rings)
    {
        int vertexCount = (rings + 1) * segments;
        Vector3[] source = new Vector3[vertexCount];
        float[] ringOffsets = new float[rings + 1];
        for (int r = 0; r <= rings; r++) ringOffsets[r] = Random.Range(0.82f, 1.18f);

        for (int r = 0; r <= rings; r++)
        {
            float v = (float)r / rings;
            float latitude = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, v);
            for (int s = 0; s < segments; s++)
            {
                float angle = (float)s / segments * Mathf.PI * 2f;
                float radius = Mathf.Cos(latitude) * ringOffsets[r] * Random.Range(0.88f, 1.12f);
                float y = Mathf.Sin(latitude) * Random.Range(0.88f, 1.12f);
                source[r * segments + s] = new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
            }
        }

        int quadCount = rings * segments;
        Vector3[] vertices = new Vector3[quadCount * 6];
        int[] triangles = new int[vertices.Length];
        int index = 0;
        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s < segments; s++)
            {
                int next = (s + 1) % segments;
                Vector3 a = source[r * segments + s];
                Vector3 b = source[r * segments + next];
                Vector3 c = source[(r + 1) * segments + s];
                Vector3 d = source[(r + 1) * segments + next];
                AddFlatTriangle(vertices, triangles, ref index, a, c, b);
                AddFlatTriangle(vertices, triangles, ref index, b, c, d);
            }
        }

        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void AddFlatTriangle(Vector3[] vertices, int[] triangles, ref int index, Vector3 a, Vector3 b, Vector3 c)
    {
        vertices[index] = a; triangles[index] = index; index++;
        vertices[index] = b; triangles[index] = index; index++;
        vertices[index] = c; triangles[index] = index; index++;
    }

    private GameObject CreatePrimitive(string objectName, PrimitiveType type, Vector3 position, Vector3 scale,
        Material material, Transform parent, bool local = false)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = objectName;
        obj.transform.SetParent(parent, false);
        if (local)
        {
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
        }
        else
        {
            obj.transform.position = position;
            obj.transform.localScale = scale;
        }
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        Collider collider = obj.GetComponent<Collider>();
        if (collider != null) DestroyImmediate(collider);
        return obj;
    }

    private GameObject CreateGroup(string groupName, Transform parent)
    {
        GameObject group = new GameObject(groupName);
        group.transform.SetParent(parent, false);
        return group;
    }

    private void CreateMarker(string markerName, Vector3 position, Vector3 rotation, Transform parent)
    {
        GameObject marker = new GameObject(markerName);
        marker.transform.SetParent(parent, false);
        marker.transform.position = position;
        marker.transform.rotation = Quaternion.Euler(rotation);
    }

    private void EnsureAssetFolder(string folderPath)
    {
        folderPath = folderPath.Replace('\\', '/').TrimEnd('/');
        if (AssetDatabase.IsValidFolder(folderPath)) return;
        string parentPath = Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
        string folderName = Path.GetFileName(folderPath);
        if (string.IsNullOrEmpty(parentPath) || string.IsNullOrEmpty(folderName))
            throw new System.InvalidOperationException("Invalid Unity asset folder path: " + folderPath);
        if (!AssetDatabase.IsValidFolder(parentPath)) EnsureAssetFolder(parentPath);
        AssetDatabase.CreateFolder(parentPath, folderName);
    }
}
