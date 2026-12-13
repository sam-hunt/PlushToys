using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace PlushToys;

// One facing of an animal's body art, as a graphic of its own. It reuses the material the
// animal's own graphic already holds, so shader, tint, second colour and mask all come along
// with no texture paths to rebuild (several kinds share a texture and differ only by tint, and
// many use mask shaders). The same material answers every rotation, which is what lets the
// in-hand render node show the side view whichever way the holder faces.
//
// The material came out of MaterialPool, so Widgets.GetIconFor can swap in the UI shader for
// icons (MaterialPool.TryGetRequestForMat). With no GraphicData there is no shadow.
public class Graphic_ToyFace : Graphic
{
    private readonly Material mat;

    // True when the art has to be mirrored to face east (a kind that ships only a west
    // texture: Graphic_Multi.EastFlipped).
    public readonly bool mirrored;

    public Graphic_ToyFace(Material mat, Graphic source, Vector2 drawSize, bool mirrored)
    {
        this.mat = mat;
        this.mirrored = mirrored;
        this.drawSize = drawSize;
        path = source.path;
        color = source.color;
        colorTwo = source.colorTwo;
    }

    public override Material MatSingle => mat;

    public override Material MatAt(Rot4 rot, Thing thing = null) => mat;

    public override Mesh MeshAt(Rot4 rot) =>
        mirrored ? MeshPool.GridPlaneFlip(drawSize) : MeshPool.GridPlane(drawSize);

    public override Graphic GetColoredVersion(Shader newShader, Color newColor, Color newColorTwo) => this;
}

// Builds and caches the graphics a toy borrows from its animal. Main thread only: resolving a
// kind's GraphicData creates materials.
//
// The path mirrors PawnRenderNode_AnimalPart.GraphicFor (1.7.5028 rev893): the life stage's
// body graphic, replaced by an alternate skin when one is chosen (alternates take precedence
// over gender and are always built from the body data), else by the female graphic when asked
// for and present. AlternateGraphic.GetGraphic reuses one mutable GraphicData per alternate, so
// the material is taken from the result at once and nothing else of it is kept.
//
// A statue (Odyssey CompStatue) draws the same art as plain stone: StatueFaceFor swaps the
// material for a cutout one on the same texture in white, since the render node's property
// block supplies the statue colour and masks and second colours must not show through.
//
// Version goes up whenever a cached graphic may be stale: the pose setting changed, or play
// data was reloaded, which replaces defs and kills mod-shipped textures. Toys compare it
// against the version they resolved at, so every toy refreshes itself wherever it is.
public static class ToyGraphics
{
    // Ground size of the longer side, in cells.
    public const float GroundSize = 0.6f;

    private static readonly Dictionary<ToyLook, Graphic_ToyFace> faces = new Dictionary<ToyLook, Graphic_ToyFace>();

    private static readonly Dictionary<ToyLook, Graphic_ToyFace> statueFaces = new Dictionary<ToyLook, Graphic_ToyFace>();

    public static int Version { get; private set; }

    public static void Invalidate()
    {
        faces.Clear();
        statueFaces.Clear();
        Version++;
    }

    // The toy graphic for a look in the current pose, sized for the ground, or null when the
    // look cannot be resolved (no kind, or art that failed to load).
    public static Graphic_ToyFace FaceFor(ToyLook look)
    {
        if (!look.IsValid)
            return null;
        if (!faces.TryGetValue(look, out Graphic_ToyFace face))
        {
            face = Build(look, statue: false);
            faces[look] = face;
        }
        return face;
    }

    // The same art for a statue: same texture and proportions, cutout shader, white. Null when
    // the look cannot be resolved.
    public static Graphic_ToyFace StatueFaceFor(ToyLook look)
    {
        if (!look.IsValid)
            return null;
        if (!statueFaces.TryGetValue(look, out Graphic_ToyFace face))
        {
            face = Build(look, statue: true);
            statueFaces[look] = face;
        }
        return face;
    }

    // Draws a look as an icon, the way Widgets.ThingIcon would draw a toy of that look.
    public static void DrawIcon(Rect rect, ToyLook look)
    {
        Graphic_ToyFace face = FaceFor(look);
        if (face == null)
            return;
        Material mat = face.MatSingle;
        Material uiMat = null;
        Color color = mat.color;
        if (ShaderDatabase.TryGetUIShader(mat.shader, out Shader uiShader)
            && MaterialPool.TryGetRequestForMat(mat, out MaterialRequest request))
        {
            request.shader = uiShader;
            uiMat = MaterialPool.MatFrom(request);
            color = Color.white;
        }
        Color old = GUI.color;
        GUI.color = color;
        Rect texCoords = face.mirrored ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f);
        Widgets.DrawTextureFitted(rect, mat.mainTexture, 1f, face.drawSize, texCoords, 0f, uiMat);
        GUI.color = old;
    }

    private static Graphic_ToyFace Build(ToyLook look, bool statue)
    {
        PawnKindDef kind = look.kind;
        if (kind.lifeStages.NullOrEmpty())
            return null;
        PawnKindLifeStage stage = kind.lifeStages[Mathf.Clamp(look.lifeStageIndex, 0, kind.lifeStages.Count - 1)];
        Graphic source = stage.bodyGraphicData?.Graphic;
        if (source == null)
            return null;
        if (look.altIndex >= 0 && kind.alternateGraphics != null && look.altIndex < kind.alternateGraphics.Count)
            source = kind.alternateGraphics[look.altIndex].GetGraphic(source);
        else if (look.female && stage.femaleGraphicData != null)
            source = stage.femaleGraphicData.Graphic;
        if (source == null)
            return null;

        bool side = PlushToysMod.Settings.pose == ToyPose.Side;
        Material mat = side ? source.MatEast : source.MatSouth;
        if (mat == null || mat == BaseContent.BadMat)
            return null;

        if (statue)
        {
            mat = MaterialPool.MatFrom(new MaterialRequest(mat.mainTexture, ShaderDatabase.Cutout)
            {
                color = Color.white,
            });
        }

        // Keep the art's proportions; the longer side is GroundSize.
        Vector2 size = source.drawSize;
        float longest = Mathf.Max(size.x, size.y);
        size = longest > 0f ? size / longest * GroundSize : new Vector2(GroundSize, GroundSize);
        return new Graphic_ToyFace(mat, source, size, mirrored: side && source.EastFlipped);
    }
}
