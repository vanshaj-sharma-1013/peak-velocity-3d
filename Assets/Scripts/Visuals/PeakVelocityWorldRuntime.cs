using PeakVelocity3D.Vehicles;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PeakVelocity3D.Visuals
{
  public static class PeakVelocityWorldRuntime
  {
    private const string GroundName = "Ground Plane";
    private const string EnvironmentRootName = "Environment";
    private const string VehicleName = "Test_Vehicle";
    private const string VehiclesRootName = "World_Vehicles";
    private const int HijackableLayerIndex = 8;
    private const string UrpLitShaderName = "Universal Render Pipeline/Lit";
    private const float GroundPlaneScale = 50f;

    private static readonly Color AsphaltColor = HexToColor("52545A");
    private static readonly Color AsphaltAccentColor = HexToColor("6A6C72");
    private static readonly Color VehiclePaintColor = HexToColor("0C0C14");
    private static readonly Color VehicleNeonCyan = HexToColor("00E8FF");
    private static readonly Color VehicleNeonMagenta = HexToColor("FF2DA8");
    private static readonly Color MoonlightColor = HexToColor("7B8FBE");
    private static readonly Color BuildingGlassColor = HexToColor("0A1428");
    private static readonly Color BuildingFrameColor = HexToColor("1A2238");
    private static readonly Color NeonCyan = HexToColor("00E5FF");
    private static readonly Color NeonMagenta = HexToColor("E040FB");
    private static readonly Color PoolWaterColor = HexToColor("082840");
    private static readonly Color RampColor = HexToColor("2A3048");
    private static readonly Color WheelColor = new Color(0.08f, 0.09f, 0.12f);
    private static readonly Color TreeTrunkColor = new Color(0.28f, 0.18f, 0.1f, 1f);
    private static readonly Color TreeLeafColor = new Color(0.12f, 0.42f, 0.22f, 1f);
    private static readonly Color TreeLeafHighlightColor = new Color(0.22f, 0.58f, 0.32f, 1f);
    private static readonly Color SkyscraperColor = HexToColor("101828");
    private static readonly Color CanyonColor = HexToColor("1A1828");
    private static readonly Color HedgeColor = HexToColor("142030");

    private static readonly Vector3[] VehicleSpawnPositions = ArchitectureCityLayout.VehicleSpawnPositions;

    public static void BuildVehiclesIfNeeded()
    {
      if (!NeedsVehicleRebuild())
      {
        return;
      }

      MaterialBank.EnsureInitialized();
      RebuildVehicles();
    }

    public static void BuildIfNeeded()
    {
      var needsWorld = NeedsWorldRebuild();
      var needsVehicles = NeedsVehicleRebuild();

      if (!needsWorld && !needsVehicles)
      {
        return;
      }

      if (needsWorld)
      {
        MaterialBank.ResetCache();
      }

      MaterialBank.EnsureInitialized();

      if (needsWorld)
      {
        UpdateGround();
        RebuildEnvironment();
        ApplyDayLighting();
      }

      if (needsVehicles)
      {
        RebuildVehicles();
      }
    }

    public static void ApplyDayLighting()
    {
      PeakVelocityVisualSettings.ApplyDayLighting();
    }

    public static void ApplyNightLighting()
    {
      PeakVelocityVisualSettings.ApplyLighting();
      PeakVelocityVisualSettings.EnsureFillLights();
    }

    public static bool NeedsWorldRebuild()
    {
      var environment = GameObject.Find(EnvironmentRootName);
      if (environment == null)
      {
        return true;
      }

      if (environment.transform.Find(ArchitectureCityLayout.VersionMarkerName) == null)
      {
        return true;
      }

      var cityRoot = environment.transform.Find(ArchitectureCityLayout.CityRootName);
      if (cityRoot == null)
      {
        return true;
      }

      return ArchitectureCityBuilder.CountBuildingRenderers(cityRoot) < 20;
    }

    private static bool NeedsVehicleRebuild()
    {
      var vehiclesRoot = GameObject.Find(VehiclesRootName);
      Transform firstVehicle;

      if (vehiclesRoot != null && vehiclesRoot.transform.childCount > 0)
      {
        firstVehicle = vehiclesRoot.transform.GetChild(0);
      }
      else
      {
        var legacy = GameObject.Find(VehicleName);
        if (legacy == null)
        {
          return true;
        }

        firstVehicle = legacy.transform;
      }

      return firstVehicle.Find("Circuit_1") == null;
    }

    private static void UpdateGround()
    {
      var ground = GameObject.Find(GroundName);
      if (ground == null)
      {
        ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = GroundName;
      }

      ground.transform.position = Vector3.zero;
      ground.transform.rotation = Quaternion.identity;
      ground.transform.localScale = new Vector3(GroundPlaneScale, 1f, GroundPlaneScale);
      ApplyMaterial(ground, MaterialBank.Ground);
    }

    private static void RebuildEnvironment()
    {
      var environmentRoot = GameObject.Find(EnvironmentRootName);
      if (environmentRoot == null)
      {
        environmentRoot = new GameObject(EnvironmentRootName);
      }

      MaterialBank.EnsureInitialized();
      ArchitectureCityBuilder.BuildEnvironment(
        environmentRoot.transform,
        MaterialBank.Road,
        MaterialBank.RoadNeon);
    }

    private static void RebuildVehicles()
    {
      var vehiclesRoot = GameObject.Find(VehiclesRootName);
      if (vehiclesRoot == null)
      {
        vehiclesRoot = new GameObject(VehiclesRootName);
      }

      ClearChildren(vehiclesRoot.transform);

      var legacyVehicle = GameObject.Find(VehicleName);
      if (legacyVehicle != null && legacyVehicle.transform.parent != vehiclesRoot.transform)
      {
        Object.Destroy(legacyVehicle);
      }

      for (var i = 0; i < VehicleSpawnPositions.Length; i++)
      {
        var vehicleName = i == 0 ? VehicleName : $"{VehicleName}_{i + 1}";
        var yaw = (i * 47) % 360;
        CreateVehicleAt(
          vehiclesRoot.transform,
          vehicleName,
          VehicleSpawnPositions[i],
          Quaternion.Euler(0f, yaw, 0f),
          MaterialBank.VehiclePaint,
          MaterialBank.VehicleNeonCyan,
          MaterialBank.VehicleNeonMagenta,
          MaterialBank.Wheel);
      }
    }

    private static void GenerateCentralPlaza(
      Transform parent,
      System.Random random,
      Material poolWaterMaterial,
      Material neonCyanMaterial,
      Material neonMagentaMaterial,
      Material trunkMaterial,
      Material leafMaterial,
      Material hedgeMaterial)
    {
      var plazaRoot = new GameObject("Central_Plaza");
      plazaRoot.transform.SetParent(parent, false);

      CreatePool(plazaRoot.transform, "Plaza_Pool_Main", new Vector3(0f, 0.02f, 8f), new Vector3(22f, 0.04f, 14f), poolWaterMaterial, neonCyanMaterial);
      CreatePool(plazaRoot.transform, "Plaza_Pool_North", new Vector3(-28f, 0.02f, -18f), new Vector3(14f, 0.04f, 10f), poolWaterMaterial, neonMagentaMaterial);
      CreatePool(plazaRoot.transform, "Plaza_Pool_East", new Vector3(32f, 0.02f, 22f), new Vector3(12f, 0.04f, 18f), poolWaterMaterial, neonCyanMaterial);

      for (var i = 0; i < 24; i++)
      {
        var angle = (float)random.NextDouble() * Mathf.PI * 2f;
        var radius = 18f + (float)random.NextDouble() * 42f;
        var position = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        CreateRealisticTree(plazaRoot.transform, $"Realistic_Tree_{i}", position, trunkMaterial, leafMaterial, random);
      }

      for (var i = 0; i < 16; i++)
      {
        var angle = (float)random.NextDouble() * Mathf.PI * 2f;
        var radius = 10f + (float)random.NextDouble() * 30f;
        var position = new Vector3(Mathf.Cos(angle) * radius, 0.35f, Mathf.Sin(angle) * radius);
        CreatePlanter(plazaRoot.transform, $"Planter_{i}", position, hedgeMaterial, i % 2 == 0 ? neonCyanMaterial : neonMagentaMaterial);
      }
    }

    private static void CreatePool(
      Transform parent,
      string name,
      Vector3 position,
      Vector3 scale,
      Material waterMaterial,
      Material edgeNeonMaterial)
    {
      var pool = GameObject.CreatePrimitive(PrimitiveType.Cube);
      pool.name = name;
      pool.transform.SetParent(parent, false);
      pool.transform.position = position;
      pool.transform.localScale = scale;
      Object.Destroy(pool.GetComponent<BoxCollider>());
      ApplyMaterial(pool, waterMaterial);

      CreateNeonStrip(parent, $"{name}_Edge_F", position + new Vector3(0f, 0.08f, scale.z * 0.5f), new Vector3(scale.x, 0.06f, 0.12f), edgeNeonMaterial);
      CreateNeonStrip(parent, $"{name}_Edge_B", position + new Vector3(0f, 0.08f, -scale.z * 0.5f), new Vector3(scale.x, 0.06f, 0.12f), edgeNeonMaterial);
      CreateNeonStrip(parent, $"{name}_Edge_L", position + new Vector3(-scale.x * 0.5f, 0.08f, 0f), new Vector3(0.12f, 0.06f, scale.z), edgeNeonMaterial);
      CreateNeonStrip(parent, $"{name}_Edge_R", position + new Vector3(scale.x * 0.5f, 0.08f, 0f), new Vector3(0.12f, 0.06f, scale.z), edgeNeonMaterial);
    }

    private static void CreateRealisticTree(
      Transform parent,
      string name,
      Vector3 position,
      Material trunkMaterial,
      Material leafMaterial,
      System.Random random)
    {
      var treeRoot = new GameObject(name);
      treeRoot.transform.SetParent(parent, false);
      treeRoot.transform.position = position;

      var trunkHeight = 2.4f + (float)random.NextDouble() * 1.8f;
      var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
      trunk.name = "Trunk";
      trunk.transform.SetParent(treeRoot.transform, false);
      trunk.transform.localPosition = new Vector3(0f, trunkHeight * 0.5f, 0f);
      trunk.transform.localScale = new Vector3(0.35f, trunkHeight * 0.5f, 0.35f);
      Object.Destroy(trunk.GetComponent<CapsuleCollider>());
      ApplyMaterial(trunk, trunkMaterial);

      var canopyCenter = new Vector3(0f, trunkHeight + 1.2f, 0f);
      var clusterCount = 4 + random.Next(3);
      for (var c = 0; c < clusterCount; c++)
      {
        var offset = new Vector3(
          ((float)random.NextDouble() - 0.5f) * 2.4f,
          ((float)random.NextDouble() - 0.2f) * 1.6f,
          ((float)random.NextDouble() - 0.5f) * 2.4f);
        var scale = 1.4f + (float)random.NextDouble() * 1.6f;

        var foliage = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        foliage.name = $"Canopy_{c}";
        foliage.transform.SetParent(treeRoot.transform, false);
        foliage.transform.localPosition = canopyCenter + offset;
        foliage.transform.localScale = Vector3.one * scale;
        Object.Destroy(foliage.GetComponent<SphereCollider>());
        ApplyMaterial(foliage, leafMaterial);
      }
    }

    private static void CreateNeonPalm(
      Transform parent,
      string name,
      Vector3 position,
      Material trunkMaterial,
      Material leafMaterial,
      System.Random random)
    {
      var palmRoot = new GameObject(name);
      palmRoot.transform.SetParent(parent, false);
      palmRoot.transform.position = position;

      var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
      trunk.name = "Trunk";
      trunk.transform.SetParent(palmRoot.transform, false);
      trunk.transform.localPosition = new Vector3(0f, 2.8f, 0f);
      trunk.transform.localScale = new Vector3(0.22f, 2.8f, 0.22f);
      Object.Destroy(trunk.GetComponent<CapsuleCollider>());
      ApplyMaterial(trunk, trunkMaterial);

      for (var i = 0; i < 5; i++)
      {
        var frond = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frond.name = $"Frond_{i}";
        frond.transform.SetParent(palmRoot.transform, false);
        frond.transform.localPosition = new Vector3(0f, 5.4f, 0f);
        frond.transform.localRotation = Quaternion.Euler(25f + i * 8f, i * 72f, 0f);
        frond.transform.localScale = new Vector3(0.08f, 0.08f, 2.8f + (float)random.NextDouble());
        Object.Destroy(frond.GetComponent<BoxCollider>());
        ApplyMaterial(frond, leafMaterial);
      }
    }

    private static void CreatePlanter(
      Transform parent,
      string name,
      Vector3 position,
      Material planterMaterial,
      Material neonMaterial)
    {
      var planter = GameObject.CreatePrimitive(PrimitiveType.Cube);
      planter.name = name;
      planter.transform.SetParent(parent, false);
      planter.transform.position = position;
      planter.transform.localScale = new Vector3(2.4f, 0.7f, 2.4f);
      Object.Destroy(planter.GetComponent<BoxCollider>());
      ApplyMaterial(planter, planterMaterial);

      CreateNeonStrip(parent, $"{name}_Rim", position + Vector3.up * 0.42f, new Vector3(2.5f, 0.05f, 2.5f), neonMaterial);
    }

    private static void GenerateCityDistrict(
      Transform parent,
      System.Random random,
      Material roadMaterial,
      Material roadNeonMaterial,
      Material skyscraperMaterial,
      Material glassMaterial,
      Material neonCyanMaterial,
      Material neonMagentaMaterial)
    {
      var cityRoot = new GameObject("City_District");
      cityRoot.transform.SetParent(parent, false);

      const int roadSpacing = 36;
      const int minCoord = 60;
      const int maxCoord = 220;

      for (var x = minCoord; x <= maxCoord; x += roadSpacing)
      {
        CreateRoadStrip(
          cityRoot.transform,
          $"Road_NS_{x}",
          new Vector3(x, 0.05f, 20f),
          new Vector3(5f, 0.1f, 260f),
          roadMaterial);
        CreateNeonStrip(
          cityRoot.transform,
          $"Road_NS_{x}_Lane_L",
          new Vector3(x - 1.8f, 0.12f, 20f),
          new Vector3(0.15f, 0.02f, 260f),
          roadNeonMaterial);
        CreateNeonStrip(
          cityRoot.transform,
          $"Road_NS_{x}_Lane_R",
          new Vector3(x + 1.8f, 0.12f, 20f),
          new Vector3(0.15f, 0.02f, 260f),
          roadNeonMaterial);
      }

      for (var z = -80; z <= 180; z += roadSpacing)
      {
        CreateRoadStrip(
          cityRoot.transform,
          $"Road_EW_{z}",
          new Vector3(140f, 0.05f, z),
          new Vector3(220f, 0.1f, 5f),
          roadMaterial);
        CreateNeonStrip(
          cityRoot.transform,
          $"Road_EW_{z}_Lane",
          new Vector3(140f, 0.12f, z),
          new Vector3(220f, 0.02f, 0.15f),
          roadNeonMaterial);
      }

      CreateElevatedHighway(cityRoot.transform, new Vector3(100f, 6f, 40f), new Vector3(180f, 0.35f, 8f), roadMaterial, roadNeonMaterial);
      CreateElevatedHighway(cityRoot.transform, new Vector3(160f, 10f, 120f), new Vector3(140f, 0.35f, 7f), roadMaterial, roadNeonMaterial);
      CreateElevatedHighway(cityRoot.transform, new Vector3(120f, 14f, 160f), new Vector3(200f, 0.35f, 7f), roadMaterial, roadNeonMaterial);

      for (var x = minCoord; x <= maxCoord; x += roadSpacing)
      {
        for (var z = -70; z <= 170; z += roadSpacing)
        {
          if (random.NextDouble() < 0.14d)
          {
            continue;
          }

          var height = 28f + (float)random.NextDouble() * 52f;
          var footprint = 9f + (float)random.NextDouble() * 10f;
          var useCyan = random.NextDouble() > 0.5d;
          CreateSkyscraper(
            cityRoot.transform,
            $"Skyscraper_{x}_{z}",
            new Vector3(x, 0f, z),
            new Vector3(footprint, height, footprint),
            skyscraperMaterial,
            glassMaterial,
            useCyan ? neonCyanMaterial : neonMagentaMaterial,
            random);
        }
      }
    }

    private static void CreateElevatedHighway(
      Transform parent,
      Vector3 position,
      Vector3 scale,
      Material roadMaterial,
      Material neonMaterial)
    {
      var highway = GameObject.CreatePrimitive(PrimitiveType.Cube);
      highway.name = $"Elevated_Highway_{position.x}_{position.z}";
      highway.transform.SetParent(parent, false);
      highway.transform.position = position;
      highway.transform.localScale = scale;
      ApplyMaterial(highway, roadMaterial);

      CreateNeonStrip(parent, $"{highway.name}_Edge_L", position + new Vector3(0f, scale.y * 0.55f, -scale.z * 0.5f), new Vector3(scale.x, 0.08f, 0.12f), neonMaterial);
      CreateNeonStrip(parent, $"{highway.name}_Edge_R", position + new Vector3(0f, scale.y * 0.55f, scale.z * 0.5f), new Vector3(scale.x, 0.08f, 0.12f), neonMaterial);

      for (var i = -3; i <= 3; i++)
      {
        var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pillar.name = $"{highway.name}_Pillar_{i}";
        pillar.transform.SetParent(parent, false);
        pillar.transform.position = new Vector3(position.x + i * (scale.x / 6f), position.y * 0.45f, position.z);
        pillar.transform.localScale = new Vector3(1.2f, position.y * 0.9f, 1.2f);
        ApplyMaterial(pillar, roadMaterial);
      }
    }

    private static void CreateSkyscraper(
      Transform parent,
      string name,
      Vector3 groundPosition,
      Vector3 size,
      Material frameMaterial,
      Material glassMaterial,
      Material neonMaterial,
      System.Random random)
    {
      var towerRoot = new GameObject(name);
      towerRoot.transform.SetParent(parent, false);
      towerRoot.transform.position = groundPosition;

      var basePlatform = GameObject.CreatePrimitive(PrimitiveType.Cube);
      basePlatform.name = "Base";
      basePlatform.transform.SetParent(towerRoot.transform, false);
      basePlatform.transform.localPosition = new Vector3(0f, 1.2f, 0f);
      basePlatform.transform.localScale = new Vector3(size.x * 1.15f, 2.4f, size.z * 1.15f);
      ApplyMaterial(basePlatform, frameMaterial);

      var tower = GameObject.CreatePrimitive(PrimitiveType.Cube);
      tower.name = "Tower";
      tower.transform.SetParent(towerRoot.transform, false);
      tower.transform.localPosition = new Vector3(0f, 2.4f + size.y * 0.5f, 0f);
      tower.transform.localScale = new Vector3(size.x * 0.92f, size.y, size.z * 0.92f);
      ApplyMaterial(tower, glassMaterial);

      var halfX = size.x * 0.46f;
      var halfZ = size.z * 0.46f;
      var towerCenterY = 2.4f + size.y * 0.5f;
      CreateNeonStripLocal(towerRoot.transform, "Neon_FL", new Vector3(-halfX, towerCenterY, -halfZ), new Vector3(0.18f, size.y, 0.18f), neonMaterial);
      CreateNeonStripLocal(towerRoot.transform, "Neon_FR", new Vector3(halfX, towerCenterY, -halfZ), new Vector3(0.18f, size.y, 0.18f), neonMaterial);
      CreateNeonStripLocal(towerRoot.transform, "Neon_BL", new Vector3(-halfX, towerCenterY, halfZ), new Vector3(0.18f, size.y, 0.18f), neonMaterial);
      CreateNeonStripLocal(towerRoot.transform, "Neon_BR", new Vector3(halfX, towerCenterY, halfZ), new Vector3(0.18f, size.y, 0.18f), neonMaterial);

      var bandCount = Mathf.Max(3, Mathf.RoundToInt(size.y / 12f));
      for (var b = 0; b < bandCount; b++)
      {
        var bandY = 6f + b * (size.y / bandCount);
        CreateNeonStripLocal(
          towerRoot.transform,
          $"WindowBand_{b}",
          new Vector3(0f, bandY, halfZ + 0.1f),
          new Vector3(size.x * 0.85f, 0.12f, 0.08f),
          neonMaterial);
      }

      var spire = GameObject.CreatePrimitive(PrimitiveType.Cube);
      spire.name = "Spire";
      spire.transform.SetParent(towerRoot.transform, false);
      spire.transform.localPosition = new Vector3(0f, 2.4f + size.y + 3f, 0f);
      spire.transform.localScale = new Vector3(size.x * 0.15f, 6f, size.z * 0.15f);
      Object.Destroy(spire.GetComponent<BoxCollider>());
      ApplyMaterial(spire, frameMaterial);

      if (random.NextDouble() > 0.35d)
      {
        var lightObject = new GameObject("RooftopLight");
        lightObject.transform.SetParent(towerRoot.transform, false);
        lightObject.transform.localPosition = new Vector3(0f, 2.4f + size.y + 1f, 0f);
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = neonMaterial.color;
        light.intensity = 2.5f + (float)random.NextDouble() * 2f;
        light.range = 18f + (float)random.NextDouble() * 12f;
        light.shadows = LightShadows.None;
      }
    }

    private static void CreateNeonStripLocal(
      Transform parent,
      string name,
      Vector3 localPosition,
      Vector3 scale,
      Material neonMaterial)
    {
      var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
      strip.name = name;
      strip.transform.SetParent(parent, false);
      strip.transform.localPosition = localPosition;
      strip.transform.localScale = scale;
      Object.Destroy(strip.GetComponent<BoxCollider>());
      ApplyMaterial(strip, neonMaterial);
    }

    private static void CreateNeonStrip(
      Transform parent,
      string name,
      Vector3 position,
      Vector3 scale,
      Material neonMaterial)
    {
      var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
      strip.name = name;
      strip.transform.SetParent(parent, false);
      strip.transform.position = position;
      strip.transform.localScale = scale;
      Object.Destroy(strip.GetComponent<BoxCollider>());
      ApplyMaterial(strip, neonMaterial);
    }

    private static void GenerateCanyonDistrict(
      Transform parent,
      System.Random random,
      Material canyonMaterial,
      Material rampMaterial)
    {
      var canyonRoot = new GameObject("Canyon_District");
      canyonRoot.transform.SetParent(parent, false);

      for (var i = 0; i < 18; i++)
      {
        var position = new Vector3(
          -70f - (float)random.NextDouble() * 140f,
          0f,
          -140f + (float)random.NextDouble() * 280f);

        var dune = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dune.name = $"Canyon_Dune_{i}";
        dune.transform.SetParent(canyonRoot.transform, false);
        dune.transform.position = position + Vector3.up * 2.5f;
        dune.transform.localScale = new Vector3(
          16f + (float)random.NextDouble() * 24f,
          3f + (float)random.NextDouble() * 8f,
          12f + (float)random.NextDouble() * 20f);
        dune.transform.rotation = Quaternion.Euler(
          8f + (float)random.NextDouble() * 18f,
          (float)random.NextDouble() * 360f,
          4f);
        ApplyMaterial(dune, canyonMaterial);
      }

      for (var i = 0; i < 8; i++)
      {
        var position = new Vector3(
          -90f - i * 14f,
          0f,
          -60f + i * 22f);
        CreateRamp(canyonRoot.transform, $"Canyon_Ramp_{i}", position, rampMaterial);
      }
    }

    private static void CreateSpawnLandmark(
      Transform parent,
      Material frameMaterial,
      Material glassMaterial,
      Material neonMaterial)
    {
      CreateSkyscraper(
        parent,
        "Spawn_Landmark",
        new Vector3(0f, 0f, -12f),
        new Vector3(10f, 38f, 10f),
        frameMaterial,
        glassMaterial,
        neonMaterial,
        new System.Random(42));
    }

    private static void CreateRoadStrip(
      Transform parent,
      string name,
      Vector3 position,
      Vector3 scale,
      Material material)
    {
      var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
      road.name = name;
      road.transform.SetParent(parent, false);
      road.transform.position = position;
      road.transform.localScale = scale;
      ApplyMaterial(road, material);
    }

    private static void CreateRamp(Transform parent, string name, Vector3 position, Material material)
    {
      var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
      ramp.name = name;
      ramp.transform.SetParent(parent, false);
      ramp.transform.position = position + Vector3.up * 0.75f;
      ramp.transform.localScale = new Vector3(6f, 0.4f, 4f);
      ramp.transform.rotation = Quaternion.Euler(18f, 0f, 0f);
      ApplyMaterial(ramp, material);
    }

    private static GameObject CreateVehicleAt(
      Transform parent,
      string name,
      Vector3 position,
      Quaternion rotation,
      Material vehiclePaintMaterial,
      Material vehicleNeonCyan,
      Material vehicleNeonMagenta,
      Material wheelMaterial)
    {
      var vehicle = new GameObject(name);
      vehicle.transform.SetParent(parent, false);
      vehicle.transform.position = position;
      vehicle.transform.rotation = rotation;

      var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
      body.name = "Vehicle_Body";
      body.transform.SetParent(vehicle.transform, false);
      body.transform.localPosition = new Vector3(0f, 0.28f, 0.1f);
      body.transform.localScale = new Vector3(2.15f, 0.42f, 4.6f);
      Object.Destroy(body.GetComponent<BoxCollider>());
      ApplyMaterial(body, vehiclePaintMaterial);

      var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
      nose.name = "Vehicle_Nose";
      nose.transform.SetParent(vehicle.transform, false);
      nose.transform.localPosition = new Vector3(0f, 0.22f, 2.15f);
      nose.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
      nose.transform.localScale = new Vector3(1.85f, 0.28f, 0.9f);
      Object.Destroy(nose.GetComponent<BoxCollider>());
      ApplyMaterial(nose, vehiclePaintMaterial);

      var cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
      cabin.name = "Vehicle_Cabin";
      cabin.transform.SetParent(vehicle.transform, false);
      cabin.transform.localPosition = new Vector3(0f, 0.58f, -0.15f);
      cabin.transform.localScale = new Vector3(1.55f, 0.38f, 1.6f);
      Object.Destroy(cabin.GetComponent<BoxCollider>());
      ApplyMaterial(cabin, vehiclePaintMaterial);

      var windshield = GameObject.CreatePrimitive(PrimitiveType.Cube);
      windshield.name = "Vehicle_Windshield";
      windshield.transform.SetParent(vehicle.transform, false);
      windshield.transform.localPosition = new Vector3(0f, 0.62f, 0.55f);
      windshield.transform.localRotation = Quaternion.Euler(-32f, 0f, 0f);
      windshield.transform.localScale = new Vector3(1.4f, 0.06f, 0.75f);
      Object.Destroy(windshield.GetComponent<BoxCollider>());
      ApplyMaterial(windshield, MaterialBank.BuildingGlass);

      var spoiler = GameObject.CreatePrimitive(PrimitiveType.Cube);
      spoiler.name = "Vehicle_Spoiler";
      spoiler.transform.SetParent(vehicle.transform, false);
      spoiler.transform.localPosition = new Vector3(0f, 0.72f, -2.15f);
      spoiler.transform.localScale = new Vector3(2.35f, 0.06f, 0.45f);
      Object.Destroy(spoiler.GetComponent<BoxCollider>());
      ApplyMaterial(spoiler, vehiclePaintMaterial);

      var wingSupportL = GameObject.CreatePrimitive(PrimitiveType.Cube);
      wingSupportL.name = "WingSupport_L";
      wingSupportL.transform.SetParent(vehicle.transform, false);
      wingSupportL.transform.localPosition = new Vector3(-0.85f, 0.58f, -2f);
      wingSupportL.transform.localScale = new Vector3(0.08f, 0.28f, 0.08f);
      Object.Destroy(wingSupportL.GetComponent<BoxCollider>());
      ApplyMaterial(wingSupportL, vehiclePaintMaterial);

      var wingSupportR = GameObject.CreatePrimitive(PrimitiveType.Cube);
      wingSupportR.name = "WingSupport_R";
      wingSupportR.transform.SetParent(vehicle.transform, false);
      wingSupportR.transform.localPosition = new Vector3(0.85f, 0.58f, -2f);
      wingSupportR.transform.localScale = new Vector3(0.08f, 0.28f, 0.08f);
      Object.Destroy(wingSupportR.GetComponent<BoxCollider>());
      ApplyMaterial(wingSupportR, vehiclePaintMaterial);

      var skirtL = GameObject.CreatePrimitive(PrimitiveType.Cube);
      skirtL.name = "SideSkirt_L";
      skirtL.transform.SetParent(vehicle.transform, false);
      skirtL.transform.localPosition = new Vector3(-1.05f, 0.14f, 0f);
      skirtL.transform.localScale = new Vector3(0.12f, 0.18f, 3.8f);
      Object.Destroy(skirtL.GetComponent<BoxCollider>());
      ApplyMaterial(skirtL, vehiclePaintMaterial);

      var skirtR = GameObject.CreatePrimitive(PrimitiveType.Cube);
      skirtR.name = "SideSkirt_R";
      skirtR.transform.SetParent(vehicle.transform, false);
      skirtR.transform.localPosition = new Vector3(1.05f, 0.14f, 0f);
      skirtR.transform.localScale = new Vector3(0.12f, 0.18f, 3.8f);
      Object.Destroy(skirtR.GetComponent<BoxCollider>());
      ApplyMaterial(skirtR, vehiclePaintMaterial);

      var underglow = GameObject.CreatePrimitive(PrimitiveType.Cube);
      underglow.name = "Vehicle_Underglow";
      underglow.transform.SetParent(vehicle.transform, false);
      underglow.transform.localPosition = new Vector3(0f, 0.04f, 0f);
      underglow.transform.localScale = new Vector3(2f, 0.03f, 4.2f);
      Object.Destroy(underglow.GetComponent<BoxCollider>());
      ApplyMaterial(underglow, vehicleNeonCyan);

      CreateVehicleNeonStrip(vehicle.transform, "Circuit_1", new Vector3(-0.95f, 0.32f, 0.5f), new Vector3(0.04f, 0.02f, 2.8f), vehicleNeonCyan);
      CreateVehicleNeonStrip(vehicle.transform, "Circuit_2", new Vector3(0.95f, 0.32f, -0.8f), new Vector3(0.04f, 0.02f, 2.2f), vehicleNeonMagenta);
      CreateVehicleNeonStrip(vehicle.transform, "Circuit_3", new Vector3(0f, 0.35f, -1.2f), new Vector3(1.6f, 0.02f, 0.04f), vehicleNeonCyan);
      CreateVehicleNeonStrip(vehicle.transform, "Circuit_4", new Vector3(0f, 0.3f, 1.4f), new Vector3(1.2f, 0.02f, 0.04f), vehicleNeonMagenta);

      CreateVehicleNeonStrip(vehicle.transform, "Headlight_L", new Vector3(-0.72f, 0.28f, 2.35f), new Vector3(0.35f, 0.08f, 0.06f), vehicleNeonCyan);
      CreateVehicleNeonStrip(vehicle.transform, "Headlight_R", new Vector3(0.72f, 0.28f, 2.35f), new Vector3(0.35f, 0.08f, 0.06f), vehicleNeonCyan);

      CreateVehicleNeonStrip(vehicle.transform, "Taillight_L", new Vector3(-0.82f, 0.35f, -2.28f), new Vector3(0.42f, 0.1f, 0.06f), vehicleNeonMagenta);
      CreateVehicleNeonStrip(vehicle.transform, "Taillight_R", new Vector3(0.82f, 0.35f, -2.28f), new Vector3(0.42f, 0.1f, 0.06f), vehicleNeonMagenta);
      CreateVehicleNeonStrip(vehicle.transform, "Taillight_Bar", new Vector3(0f, 0.38f, -2.3f), new Vector3(1.8f, 0.06f, 0.05f), vehicleNeonMagenta);

      CreateVehicleNeonStrip(vehicle.transform, "Exhaust_L", new Vector3(-0.55f, 0.2f, -2.35f), new Vector3(0.18f, 0.12f, 0.18f), vehicleNeonCyan);
      CreateVehicleNeonStrip(vehicle.transform, "Exhaust_R", new Vector3(0.55f, 0.2f, -2.35f), new Vector3(0.18f, 0.12f, 0.18f), vehicleNeonMagenta);

      CreateWheel(vehicle.transform, "Wheel_FL", new Vector3(-1.02f, 0.18f, 1.45f), wheelMaterial, 0.62f);
      CreateWheel(vehicle.transform, "Wheel_FR", new Vector3(1.02f, 0.18f, 1.45f), wheelMaterial, 0.62f);
      CreateWheel(vehicle.transform, "Wheel_BL", new Vector3(-1.08f, 0.18f, -1.35f), wheelMaterial, 0.68f);
      CreateWheel(vehicle.transform, "Wheel_BR", new Vector3(1.08f, 0.18f, -1.35f), wheelMaterial, 0.68f);

      var boxCollider = vehicle.AddComponent<BoxCollider>();
      boxCollider.center = new Vector3(0f, 0.38f, 0f);
      boxCollider.size = new Vector3(2.15f, 0.75f, 4.6f);

      var rigidbody = vehicle.AddComponent<Rigidbody>();
      rigidbody.mass = 1200f;
      rigidbody.linearDamping = 0.5f;
      rigidbody.angularDamping = 1.5f;
      rigidbody.interpolation = RigidbodyInterpolation.Interpolate;

      var controller = vehicle.AddComponent<ArcadeVehicleController>();
      controller.enabled = false;

      vehicle.layer = HijackableLayerIndex;
      return vehicle;
    }

    private static void CreateVehicleNeonStrip(
      Transform parent,
      string name,
      Vector3 localPosition,
      Vector3 localScale,
      Material neonMaterial)
    {
      var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
      strip.name = name;
      strip.transform.SetParent(parent, false);
      strip.transform.localPosition = localPosition;
      strip.transform.localScale = localScale;
      Object.Destroy(strip.GetComponent<BoxCollider>());
      ApplyMaterial(strip, neonMaterial);
    }

    private static void CreateWheel(Transform parent, string name, Vector3 localPosition, Material wheelMaterial, float scale = 0.55f)
    {
      var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
      wheel.name = name;
      wheel.transform.SetParent(parent, false);
      wheel.transform.localPosition = localPosition;
      wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
      wheel.transform.localScale = new Vector3(scale, 0.18f, scale);
      Object.Destroy(wheel.GetComponent<CapsuleCollider>());
      ApplyMaterial(wheel, wheelMaterial);
    }

    private static void ApplyMaterial(GameObject target, Material material)
    {
      var renderer = target.GetComponent<Renderer>();
      if (renderer != null && material != null)
      {
        renderer.sharedMaterial = material;
      }
    }

    private static void ClearChildren(Transform parent)
    {
      for (var i = parent.childCount - 1; i >= 0; i--)
      {
        Object.Destroy(parent.GetChild(i).gameObject);
      }
    }

    private static Color HexToColor(string hex)
    {
      if (ColorUtility.TryParseHtmlString($"#{hex}", out var color))
      {
        return color;
      }

      return Color.magenta;
    }

    private static class MaterialBank
    {
      private static bool _initialized;

      public static Material Ground { get; private set; }
      public static Material Road { get; private set; }
      public static Material RoadNeon { get; private set; }
      public static Material Building { get; private set; }
      public static Material BuildingGlass { get; private set; }
      public static Material NeonCyan { get; private set; }
      public static Material NeonMagenta { get; private set; }
      public static Material PoolWater { get; private set; }
      public static Material Ramp { get; private set; }
      public static Material Skyscraper { get; private set; }
      public static Material Canyon { get; private set; }
      public static Material Hedge { get; private set; }
      public static Material TreeTrunk { get; private set; }
      public static Material TreeLeaf { get; private set; }
      public static Material Wheel { get; private set; }
      public static Material VehiclePaint { get; private set; }
      public static Material VehicleNeonCyan { get; private set; }
      public static Material VehicleNeonMagenta { get; private set; }

      public static void ResetCache()
      {
        _initialized = false;
      }

      public static void EnsureInitialized()
      {
        if (_initialized)
        {
          return;
        }

        Ground = CreateUrpMaterial(new Color(0.74f, 0.72f, 0.66f), smoothness: 0.25f, metallic: 0f);
        Road = CreateUrpMaterial(AsphaltColor, smoothness: 0.45f, metallic: 0.05f);
        RoadNeon = CreateUrpMaterial(new Color(0.92f, 0.92f, 0.9f), smoothness: 0.2f, metallic: 0f);
        Building = CreateUrpMaterial(BuildingFrameColor, smoothness: 0.78f, metallic: 0.72f);
        BuildingGlass = CreateGlassMaterial();
        NeonCyan = CreateNeonEmissiveMaterial(PeakVelocityWorldRuntime.NeonCyan, 7.5f);
        NeonMagenta = CreateNeonEmissiveMaterial(PeakVelocityWorldRuntime.NeonMagenta, 7.5f);
        PoolWater = CreatePoolWaterMaterial();
        Ramp = CreateUrpMaterial(RampColor, smoothness: 0.65f, metallic: 0.45f);
        Skyscraper = CreateBuildingMaterial();
        Canyon = CreateUrpMaterial(CanyonColor, smoothness: 0.55f, metallic: 0.35f);
        Hedge = CreateUrpMaterial(HedgeColor, smoothness: 0.42f, metallic: 0.25f);
        TreeTrunk = CreateBarkMaterial();
        TreeLeaf = CreateFoliageMaterial();
        Wheel = CreateUrpMaterial(WheelColor, smoothness: 0.82f, metallic: 0.92f);
        VehiclePaint = CreateCarPaintMaterial();
        VehicleNeonCyan = CreateNeonEmissiveMaterial(PeakVelocityWorldRuntime.VehicleNeonCyan, 6.5f);
        VehicleNeonMagenta = CreateNeonEmissiveMaterial(PeakVelocityWorldRuntime.VehicleNeonMagenta, 6.5f);

        _initialized = true;
      }

      private static Material CreateUrpMaterial(
        Color color,
        float smoothness = 0.35f,
        float metallic = 0.02f)
      {
        var shader = Shader.Find(UrpLitShaderName) ?? Shader.Find("Standard");
        var material = new Material(shader);
        ConfigureMaterial(material, color, smoothness, metallic);
        return material;
      }

      private static Material CreateNeonEmissiveMaterial(Color color, float emissionIntensity)
      {
        var material = CreateUrpMaterial(color, smoothness: 0.92f, metallic: 0f);
        ApplyEmission(material, color, emissionIntensity);
        return material;
      }

      private static Material CreateBarkMaterial()
      {
        var material = CreateUrpMaterial(TreeTrunkColor, smoothness: 0.28f, metallic: 0.05f);
        ApplyTexture(material, CreateNoiseTexture(TreeTrunkColor, TreeTrunkColor * 0.75f, 128, 5150), new Vector2(3f, 6f));
        return material;
      }

      private static Material CreateFoliageMaterial()
      {
        var material = CreateUrpMaterial(TreeLeafColor, smoothness: 0.38f, metallic: 0.02f);
        ApplyTexture(
          material,
          CreateNoiseTexture(TreeLeafColor, TreeLeafHighlightColor, 128, 8800),
          new Vector2(4f, 4f));
        ApplyEmission(material, TreeLeafHighlightColor, 0.35f);
        return material;
      }

      private static Material CreateBuildingMaterial()
      {
        var material = CreateUrpMaterial(SkyscraperColor, smoothness: 0.82f, metallic: 0.72f);
        ApplyTexture(material, CreateWindowGridTexture(), new Vector2(2f, 4f));
        return material;
      }

      private static Material CreateCarPaintMaterial()
      {
        var material = CreateUrpMaterial(VehiclePaintColor, smoothness: 0.96f, metallic: 0.92f);
        ApplyTexture(
          material,
          CreateNoiseTexture(VehiclePaintColor, VehiclePaintColor * 1.15f, 64, 2200),
          new Vector2(8f, 8f));
        return material;
      }

      private static Texture2D CreateWindowGridTexture()
      {
        const int width = 128;
        const int height = 256;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
          filterMode = FilterMode.Bilinear,
          wrapMode = TextureWrapMode.Repeat
        };

        var frame = BuildingFrameColor;
        var glass = BuildingGlassColor;
        var litWindow = new Color(0.95f, 0.82f, 0.55f, 1f);
        var random = new System.Random(6060);

        for (var y = 0; y < height; y++)
        {
          for (var x = 0; x < width; x++)
          {
            var cellX = x % 16;
            var cellY = y % 24;
            var isFrame = cellX < 2 || cellY < 3;
            if (isFrame)
            {
              texture.SetPixel(x, y, frame);
              continue;
            }

            var lit = random.NextDouble() > 0.62d;
            texture.SetPixel(x, y, lit ? litWindow : glass);
          }
        }

        texture.Apply();
        return texture;
      }

      private static Texture2D CreateNoiseTexture(Color dark, Color light, int resolution, int seed)
      {
        var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
        {
          filterMode = FilterMode.Bilinear,
          wrapMode = TextureWrapMode.Repeat
        };

        var random = new System.Random(seed);
        for (var y = 0; y < resolution; y++)
        {
          for (var x = 0; x < resolution; x++)
          {
            var noise = (float)random.NextDouble();
            texture.SetPixel(x, y, Color.Lerp(dark, light, noise));
          }
        }

        texture.Apply();
        return texture;
      }

      private static void ApplyTexture(Material material, Texture2D texture, Vector2 scale)
      {
        if (material.HasProperty("_BaseMap"))
        {
          material.SetTexture("_BaseMap", texture);
          material.SetTextureScale("_BaseMap", scale);
        }

        if (material.HasProperty("_MainTex"))
        {
          material.SetTexture("_MainTex", texture);
          material.mainTextureScale = scale;
        }
      }

      private static Material CreateGlassMaterial()
      {
        var material = CreateUrpMaterial(BuildingGlassColor, smoothness: 0.95f, metallic: 0.65f);
        ApplyEmission(material, new Color(0.08f, 0.18f, 0.35f), 0.6f);
        return material;
      }

      private static Material CreatePoolWaterMaterial()
      {
        var material = CreateUrpMaterial(PoolWaterColor, smoothness: 0.98f, metallic: 0.15f);
        ApplyEmission(material, new Color(0.05f, 0.35f, 0.55f), 1.2f);
        return material;
      }

      private static Material CreateAsphaltMaterial()
      {
        var material = CreateUrpMaterial(AsphaltColor, smoothness: 0.82f, metallic: 0.28f);
        var asphaltTexture = CreateAsphaltNoiseTexture(256);

        if (material.HasProperty("_BaseMap"))
        {
          material.SetTexture("_BaseMap", asphaltTexture);
          material.SetTextureScale("_BaseMap", new Vector2(80f, 80f));
        }

        if (material.HasProperty("_MainTex"))
        {
          material.SetTexture("_MainTex", asphaltTexture);
          material.mainTextureScale = new Vector2(80f, 80f);
        }

        return material;
      }

      private static Texture2D CreateAsphaltNoiseTexture(int resolution)
      {
        var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
        {
          filterMode = FilterMode.Bilinear,
          wrapMode = TextureWrapMode.Repeat
        };

        var random = new System.Random(4242);
        for (var y = 0; y < resolution; y++)
        {
          for (var x = 0; x < resolution; x++)
          {
            var noise = (float)random.NextDouble() * 0.08f;
            var seam = (x % 32 == 0 || y % 32 == 0) ? 0.06f : 0f;
            var value = Mathf.Clamp01(noise + seam);
            var color = Color.Lerp(AsphaltColor, AsphaltAccentColor, value);
            texture.SetPixel(x, y, color);
          }
        }

        texture.Apply();
        return texture;
      }

      private static void ApplyEmission(Material material, Color color, float emissionIntensity)
      {
        if (material.HasProperty("_EmissionColor"))
        {
          material.SetColor("_EmissionColor", color * emissionIntensity);
        }

        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
      }

      private static void ConfigureMaterial(
        Material material,
        Color color,
        float smoothness,
        float metallic = 0.02f)
      {
        if (material.HasProperty("_BaseColor"))
        {
          material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Color"))
        {
          material.SetColor("_Color", color);
        }

        material.color = color;

        if (material.HasProperty("_Smoothness"))
        {
          material.SetFloat("_Smoothness", smoothness);
        }

        if (material.HasProperty("_Metallic"))
        {
          material.SetFloat("_Metallic", metallic);
        }
      }
    }
  }
}
