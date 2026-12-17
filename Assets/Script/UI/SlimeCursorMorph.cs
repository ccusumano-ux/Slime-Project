using UnityEngine;
using UnityEngine.UI;

// Deform the two painted silhouettes around their faces. UVs follow the same
// contours so the eyes stay together while the brushwork changes over.
public sealed class SlimeCursorMorph : BaseMeshEffect
{
    // Radius to the alpha boundary at 64 clockwise angles, in 724px cell units.
    // Measured from (364,340) and (896,235) in LivingCursor.png respectively.
    static readonly int[] Rest = {
        201,216,231,242,254,260,257,252,242,229,216,206,198,192,188,184,
        182,183,186,190,197,207,220,234,250,264,273,277,274,264,251,234,
        214,199,188,181,175,171,166,162,158,154,151,148,145,143,142,141,
        141,141,141,141,142,143,144,146,147,150,153,155,160,165,172,185
    };
    static readonly int[] Flight = {
        214,231,259,457,497,406,357,331,311,292,271,252,233,217,205,194,
        186,178,172,167,162,158,155,151,148,144,140,136,132,128,124,120,
        116,112,108,105,102,101,99,96,95,95,94,94,94,94,95,98,
        99,103,106,110,114,119,124,131,139,147,156,164,173,182,191,201
    };
    static readonly Vector2[] Rays = Directions(0);
    static readonly Vector2[] Tilted = Directions(12);
    static Vector2[] Directions(float degrees)
    {
        var result = new Vector2[64];
        for (int i=0; i<64; i++)
        {
            float a = (degrees + i * 360f / 64) * Mathf.Deg2Rad;
            result[i] = new Vector2(Mathf.Cos(a), -Mathf.Sin(a));
        }
        return result;
    }

    float blend;
    bool mirrored;
    public void SetShape(float amount, bool right)
    {
        if (blend == amount && mirrored == right) return;
        blend = amount;
        mirrored = right;
        graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || blend <= 0 || blend >= 1) return;
        mesh.Clear();
        float paint = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,.75f,blend));
        if (paint < 1) Layer(mesh,false,1);
        if (paint > 0) Layer(mesh,true,paint);
    }

    void Layer(VertexHelper mesh, bool flight, float opacity)
    {
        int center = mesh.currentVertCount;
        float unit = graphic.rectTransform.rect.width / 724;
        var color = (Color32)new Color(1,1,1,opacity);
        var uv = flight ? new Vector2(896,489) : new Vector2(364,384);
        var origin = Vector2.Lerp(new Vector2((mirrored?-1:1)*9.24f,22), new Vector2(-15.66f,30.41f),blend);
        mesh.AddVert(origin*unit,color,new Vector2(uv.x/2172,uv.y/724));
        for (int i=0;i<64;i++)
        {
            int j = mirrored ? (32-i+64)%64 : i;
            for (int ring=0;ring<3;ring++)
            {
                float a = ring==0 ? 96 : Rest[j]+(ring==2 ? 38 : 0);
                float b = ring==0 ? 66 : Flight[i]+(ring==2 ? 38 : 0);
                Vector2 pos = origin + Rays[i]*Mathf.Lerp(a,b,blend);
                Vector2 tex = uv + (flight ? Tilted[i]*b : Rays[j]*a);
                mesh.AddVert(pos*unit,color,new Vector2(tex.x/2172,tex.y/724));
            }
        }
        for (int i=0;i<64;i++)
        {
            int p = center+1+i*3, q = center+1+((i+1)%64)*3;
            mesh.AddTriangle(center,p,q);
            for (int r=0;r<2;r++){
                mesh.AddTriangle(p+r,q+r,p+r+1);
                mesh.AddTriangle(p+r+1,q+r,q+r+1);
            }
        }
    }
}
