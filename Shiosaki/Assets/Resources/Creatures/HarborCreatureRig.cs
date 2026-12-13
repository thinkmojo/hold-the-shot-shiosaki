using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Scrubbable, metre-scaled creature. Its caller owns the root's world transform.</summary>
public sealed class HarborCreatureRig : MonoBehaviour
{
    public enum Species { Bellback, RibbonRay }

    public Species Kind { get; private set; }
    public bool Juvenile { get; private set; }
    public float SizeMetres { get; private set; }

    private static readonly string[] LegPrefixes = { "FN", "FF", "RN", "RF" };
    private static readonly float[] LegPhase = { 0f, .52f, .72f, .24f };
    private readonly int[] hips = new int[4], knees = new int[4], feet = new int[4];
    private readonly int[] tail = new int[5], wings = new int[8];
    private int body, head, jaw, neck, shell;

    private Transform[] bones = Array.Empty<Transform>();
    private Vector3[] restLocal = Array.Empty<Vector3>();
    private readonly Dictionary<string,int> boneIndex = new Dictionary<string,int>();
    private static readonly Dictionary<Species, Skin> skinCache = new Dictionary<Species, Skin>();
    private static readonly Material[] sharedHides = new Material[2];
    private static readonly int JuvenileId = Shader.PropertyToID("_Juvenile");
    private static readonly int SignalId = Shader.PropertyToID("_Signal");
    private SkinnedMeshRenderer skinRenderer;
    private MaterialPropertyBlock properties;

    private sealed class Skin
    {
        public Mesh mesh;
        public string[] names;
        public int[] parents;
        public Vector3[] rest;
    }

    /// <param name="sizeMetres">Total length for Bellback, wingspan for Ribbon Ray.</param>
    public static HarborCreatureRig Create(Species species, Transform parent, float sizeMetres, bool juvenile = false)
    {
        var go = new GameObject(juvenile && species == Species.Bellback ? "Bellback calf" : species.ToString());
        go.transform.SetParent(parent, false);
        var rig = go.AddComponent<HarborCreatureRig>();
        rig.Kind = species;
        rig.SizeMetres = Mathf.Max(.001f, sizeMetres);
        rig.Juvenile = juvenile && species == Species.Bellback;
        rig.Build();
        rig.Pose(0f, .8f, 0f);
        return rig;
    }

    private void Build()
    {
        if (!skinCache.TryGetValue(Kind, out var skin) || skin.mesh == null)
        {
            var asset = Resources.Load<TextAsset>("Creatures/" + Kind);
            if (asset == null) { Debug.LogError("Missing creature skin: " + Kind); return; }
            skin = ReadSkin(asset);
            skinCache[Kind] = skin;
        }
        // This child owns the asset's unit conversion. The root stays freely steerable.
        Transform scaled = new GameObject("Model").transform;
        scaled.SetParent(transform, false);
        scaled.localScale = Vector3.one * SizeMetres;
        bones = new Transform[skin.names.Length];
        restLocal = new Vector3[bones.Length];
        for (int i = 0; i < bones.Length; ++i)
        {
            var b = new GameObject(skin.names[i]).transform;
            int parent = skin.parents[i];
            b.SetParent(parent < 0 ? scaled : bones[parent], false);
            b.localPosition = restLocal[i] = parent < 0 ? skin.rest[i] : skin.rest[i] - skin.rest[parent];
            bones[i] = b;
            boneIndex[skin.names[i]] = i;
        }
        body = boneIndex["Body"]; head = boneIndex["Head"]; jaw = boneIndex["Jaw"];
        int tailCount = Kind == Species.Bellback ? 3 : 5;
        for (int i = 0; i < tailCount; i++) tail[i] = boneIndex["Tail" + i];
        if (Kind == Species.Bellback)
        {
            neck = boneIndex["Neck"]; shell = boneIndex["Shell"];
            for (int i = 0; i < 4; i++)
            {
                hips[i] = boneIndex[LegPrefixes[i] + "Hip"];
                knees[i] = boneIndex[LegPrefixes[i] + "Knee"];
                feet[i] = boneIndex[LegPrefixes[i] + "Foot"];
            }
            if (Juvenile)
            {
                bones[head].localScale = Vector3.one * 1.13f;
                bones[shell].localScale = new Vector3(.95f, .85f, .92f);
            }
        }
        else
        {
            for (int i = 0; i < 4; i++)
            {
                wings[i] = boneIndex["WingN" + i];
                wings[i + 4] = boneIndex["WingF" + i];
            }
        }
        skinRenderer = scaled.gameObject.AddComponent<SkinnedMeshRenderer>();
        skinRenderer.sharedMesh = skin.mesh;
        skinRenderer.bones = bones;
        skinRenderer.rootBone = bones[0];
        skinRenderer.localBounds = new Bounds(Vector3.up * .1f, new Vector3(1.65f, 1.55f, 1.65f));
        skinRenderer.quality = SkinQuality.Bone2;
        skinRenderer.shadowCastingMode = ShadowCastingMode.On;
        skinRenderer.receiveShadows = true;
        Material sharedHide = sharedHides[(int)Kind];
        if (sharedHide == null)
        {
            var shader = Resources.Load<Shader>("Creatures/HarborHide");
            if (shader == null || !shader.isSupported)
                shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null)
            {
                sharedHide = new Material(shader) { name = "Harbor animal skin" };
                sharedHides[(int)Kind] = sharedHide;
                string albedo = Kind == Species.Bellback ? "BellbackKeratin" : "RayChromatophores";
                var pigment = Resources.Load<Texture2D>("Creatures/" + albedo);
                if (pigment != null && sharedHide.HasProperty("_Pigment")) sharedHide.SetTexture("_Pigment", pigment);
                var plate = Resources.Load<Texture2D>("Creatures/" + Kind + "Plate");
                if (plate != null && sharedHide.HasProperty("_SpecimenPlate")) sharedHide.SetTexture("_SpecimenPlate", plate);
                var detail = Resources.Load<Texture2D>("Creatures/HideDetail");
                if (detail != null && sharedHide.HasProperty("_HideDetail")) sharedHide.SetTexture("_HideDetail", detail);
            }
        }
        if (sharedHide != null) skinRenderer.sharedMaterial = sharedHide;
        properties = new MaterialPropertyBlock();
        properties.SetFloat(JuvenileId, Juvenile ? 1f : 0f);
        properties.SetFloat("_SkinMetres", SizeMetres);
        skinRenderer.SetPropertyBlock(properties);
    }

    private static Skin ReadSkin(TextAsset asset)
    {
        using var stream = new MemoryStream(asset.bytes, false);
        using var reader = new BinaryReader(stream);
        uint version = reader.ReadUInt32();
        bool hasPlate = version == 0x32524353;
        if (!hasPlate && version != 0x31524353) throw new InvalidDataException("Creature skin version: " + asset.name);
        int boneCount = reader.ReadUInt16();
        var skin = new Skin { names = new string[boneCount], parents = new int[boneCount], rest = new Vector3[boneCount] };
        var binds = new Matrix4x4[boneCount];
        for (int i=0; i<boneCount; ++i)
        {
            int len = reader.ReadByte();
            skin.names[i] = System.Text.Encoding.ASCII.GetString(reader.ReadBytes(len));
            skin.parents[i] = reader.ReadInt16();
            skin.rest[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            binds[i] = Matrix4x4.Translate(-skin.rest[i]);
        }
        int count=reader.ReadInt32(), indexCount=reader.ReadInt32();
        var pos = new Vector3[count]; var normals = new Vector3[count];
        var projection = new List<Vector3>(count);
        var colors = new Color32[count]; var surface = new Vector2[count]; var weights = new BoneWeight[count];
        for (int i=0; i<count; ++i)
        {
            pos[i] = new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            normals[i] = new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            colors[i] = new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),255);
            surface[i] = new Vector2(reader.ReadByte()/255f, reader.ReadByte()/255f);
            int b0=reader.ReadByte(), b1=reader.ReadByte();
            float w=reader.ReadByte()/255f;
            weights[i] = new BoneWeight {boneIndex0=b0, boneIndex1=b1, weight0=w, weight1=1f-w};
            projection.Add(hasPlate ? new Vector3(reader.ReadUInt16()/65535f, reader.ReadUInt16()/65535f, reader.ReadByte()/255f) : Vector3.zero);
        }
        var tris = new int[indexCount];
        for (int i=0;i<indexCount;++i) tris[i]=reader.ReadUInt16();
        var mesh = new Mesh { name = asset.name + " rest mesh" };
        mesh.vertices=pos; mesh.normals=normals; mesh.colors32=colors; mesh.uv=surface;
        mesh.SetUVs(1, new List<Vector3>(pos));
        mesh.SetUVs(2, projection);
        mesh.boneWeights=weights; mesh.bindposes=binds; mesh.triangles=tris;
        mesh.RecalculateBounds(); mesh.UploadMeshData(false); skin.mesh=mesh;
        return skin;
    }

    /// <summary>Absolute incident time and two normalized controls. Re-evaluation is deterministic.</summary>
    public void Pose(float seconds, float activity = .8f, float impact = 0f)
    {
        if (bones.Length == 0) return;
        float a=Mathf.Clamp01(activity), h=Mathf.Clamp01(impact);
        if (Kind == Species.Bellback) PoseBell(seconds,a,h); else PoseRay(seconds,a,h);
        properties.SetFloat(SignalId, .36f+.26f*Mathf.Sin(seconds*1.8f)+.38f*h);
        skinRenderer.SetPropertyBlock(properties);
    }

    private const float Tau = Mathf.PI * 2f;

    private void Rotate(int bone, float roll, float yaw, float pitch)
    {
        bones[bone].localRotation = Quaternion.Euler(roll, yaw, pitch);
    }

    private void PoseBell(float t, float a, float h)
    {
        // The hips see a continuous absolute clock. Activity changes stride length,
        // allowing the director to ramp an incident without resetting foot phase.
        float cycle = t * (Juvenile ? .38f : .275f);
        float step = cycle * Tau;
        float breath = Mathf.Sin(t * (Juvenile ? 1.48f : .99f));
        float heave = (.002f + .005f * a) * Mathf.Cos(step * 2f - .7f)
                    + .0028f * breath - .017f * h;
        bones[body].localPosition = restLocal[body] + new Vector3(-.006f*h, heave, .006f*a*Mathf.Sin(step));
        Rotate(body, (1.5f + .8f*a)*Mathf.Sin(step + .3f), .65f*a*Mathf.Cos(step), .45f*breath);
        Rotate(shell, -2.15f*a*Mathf.Sin(step-.8f), .5f*Mathf.Cos(.62f*t), 1.7f*Mathf.Cos(step*2f-1.1f) + 7.2f*h);
        Rotate(neck, 1.6f*Mathf.Sin(step+.4f), 6.5f*Mathf.Sin(.39f*t+.8f), 2.8f*breath+3.9f*a*Mathf.Sin(step)-13f*h);
        Rotate(head, -2f*Mathf.Sin(.42f*t), 4.75f*Mathf.Sin(t*.57f+1.2f), 1.9f*Mathf.Sin(step-.9f)+8f*h);
        Rotate(jaw, 0, 0, -2.2f-2.5f*(.5f+.5f*breath)-15f*h);
        for (int i = 0; i < 3; i++)
            Rotate(tail[i], 0, (6f + i*2f)*Mathf.Sin(t*.94f-i*.66f), 3.2f*Mathf.Sin(step-i*.55f)+h*(3f+i));
        for (int i = 0; i < 4; i++)
            PoseLeg(i, Mathf.Repeat(cycle+LegPhase[i], 1f), a, heave);
    }

    private void PoseLeg(int leg, float phase, float activity, float heave)
    {
        const float stance = .645f;
        float stride = (.012f + activity*.054f) * (leg < 2 ? 1f : .90f);
        float swing = Mathf.Clamp01((phase-stance)/(1f-stance));
        float arc = Mathf.Sin(Mathf.PI*swing);
        float stepX = phase < stance
            ? Mathf.Lerp(stride,-stride,phase/stance)
            : Mathf.SmoothStep(-stride,stride,swing);
        Vector2 upper = restLocal[knees[leg]], lower = restLocal[feet[leg]];
        Vector2 target = upper + lower + new Vector2(stepX, -heave + arc*(.011f+.040f*activity));
        float l1=upper.magnitude, l2=lower.magnitude;
        float d = Mathf.Clamp(target.magnitude, Mathf.Abs(l1-l2)+.0001f, l1+l2-.0001f);
        target = target.normalized*d;
        float bend = Mathf.Sign(upper.x*lower.y - upper.y*lower.x);
        float q = Mathf.Atan2(target.y,target.x)
                - bend*Mathf.Acos(Mathf.Clamp((l1*l1+d*d-l2*l2)/(2f*l1*d), -1f, 1f));
        Vector2 lowerDir = target - l1*new Vector2(Mathf.Cos(q),Mathf.Sin(q));
        float upperAngle = Mathf.DeltaAngle(Mathf.Atan2(upper.y, upper.x)*Mathf.Rad2Deg, q*Mathf.Rad2Deg);
        float lowerAngle = Mathf.DeltaAngle(Mathf.Atan2(lower.y, lower.x)*Mathf.Rad2Deg,
                                             Mathf.Atan2(lowerDir.y,lowerDir.x)*Mathf.Rad2Deg);
        Rotate(hips[leg], 0, 0, upperAngle);
        Rotate(knees[leg], 0, 0, lowerAngle-upperAngle);
        Rotate(feet[leg], 0, 0, -lowerAngle + arc*(10f-17f*swing)*activity);
    }

    private void PoseRay(float t, float a, float h)
    {
        float beat = t * 1.76f;
        float bank = 16f*Mathf.Sin(.37f*t+.26f) + 4.1f*Mathf.Sin(.83f*t);
        bones[body].localPosition = restLocal[body] + new Vector3(0, .016f*Mathf.Sin(beat-.82f), 0);
        Rotate(body, bank + 16f*h, 4.3f*Mathf.Sin(.55f*t+.7f), 4.2f*Mathf.Sin(beat-.57f) + 7f*h);
        Rotate(head, -2f*Mathf.Sin(.66f*t), 4.8f*Mathf.Sin(.57f*t), -3.2f*Mathf.Sin(beat-.66f));
        Rotate(jaw, 0, 0, -2.4f-2.5f*Mathf.Sin(t*1.2f)-9f*h);
        for (int i = 0; i < 8; i++)
        {
            float side = i < 4 ? -1f : 1f;
            int j = i % 4;
            float wave = Mathf.Sin(beat-.55f*j+.10f*side);
            // Incoming lift starts at the shoulders and travels down each flexible spar.
            float flex = (j == 0 ? 13f : -2f) + wave*(j==0 ? 21f : 13f)*(.68f+.53f*a)-h*(j==0 ? 28f : 5f);
            Rotate(wings[i], -side*flex, side*(j==0 ? 2.8f : 1.1f)*Mathf.Sin(beat-.71f*j), 2.3f*Mathf.Sin(beat-.41f*j));
        }
        for (int j=0; j<5; j++)
            Rotate(tail[j], (4.5f+j)*Mathf.Sin(t*.91f-.72f*j),
                   (6f+1.5f*j)*Mathf.Sin(t*1.26f-.61f*j)+4f*h,
                   (5.6f+.8f*j)*Mathf.Sin(beat-.8f*j+.59f)+(.8f+j)*h);
    }
}
