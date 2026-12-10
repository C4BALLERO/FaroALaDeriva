using UnityEngine;
using UnityEngine.UI;

namespace FaroALaDeriva.Network
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HarborButtonIcon : MaskableGraphic
    {
        public enum Symbol { Beacon, Board, Sound, Mute, Controls }
        private Symbol symbol;

        public void SetSymbol(Symbol value)
        {
            symbol = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            float scale = Mathf.Min(rect.width, rect.height) / 32f;
            void Stroke(float ax, float ay, float bx, float by, float width, Color32 tint)
            {
                var a = rect.center + new Vector2(ax, ay) * scale;
                var b = rect.center + new Vector2(bx, by) * scale;
                var dir = (b - a).normalized;
                var side = new Vector2(-dir.y, dir.x) * (width * scale / 2);
                var cap = dir * (width * scale / 2);
                int n = mesh.currentVertCount;
                mesh.AddVert(a - cap - side, tint, Vector2.zero);
                mesh.AddVert(a - cap + side, tint, Vector2.zero);
                mesh.AddVert(b + cap + side, tint, Vector2.zero);
                mesh.AddVert(b + cap - side, tint, Vector2.zero);
                mesh.AddTriangle(n, n + 1, n + 2);
                mesh.AddTriangle(n, n + 2, n + 3);
            }

            for (int pass = 0; pass < 2; pass++)
            {
                Color32 tint = pass == 0 ? new Color32(40, 24, 36, 255) : new Color32(255, 221, 151, 255);
                void Line(float x, float y, float u, float v) => Stroke(x, y, u, v, pass == 0 ? 4.6f : 2.3f, tint);
                switch (symbol)
                {
                    case Symbol.Beacon:
                        Line(-8,-11,8,-11); Line(-6,-10,-3,5); Line(6,-10,3,5);
                        Line(-5,5,5,5); Line(-4,6,-4,10); Line(4,6,4,10);
                        Line(-6,10,0,14); Line(0,14,6,10); Line(-9,8,-13,7); Line(9,8,13,7);
                        break;
                    case Symbol.Board:
                        Line(3,10,11,10); Line(11,10,11,-10); Line(11,-10,3,-10);
                        Line(-12,0,4,0); Line(-2,6,4,0); Line(4,0,-2,-6);
                        break;
                    case Symbol.Controls:
                        Line(-10,6,10,6); Line(-10,6,-13,-6); Line(10,6,13,-6);
                        Line(-13,-6,-9,-8); Line(-9,-8,-4,-3); Line(-4,-3,4,-3);
                        Line(4,-3,9,-8); Line(9,-8,13,-6);
                        Line(-8,1,-4,1); Line(-6,-1,-6,3); Line(5,1,5,1.5f); Line(9,3,9,3.5f);
                        break;
                    default:
                        Line(-12,4,-7,4); Line(-12,-4,-7,-4); Line(-12,4,-12,-4);
                        Line(-7,4,0,10); Line(-7,-4,0,-10); Line(0,10,0,-10);
                        if (symbol == Symbol.Mute) { Line(5,4,12,-4); Line(5,-4,12,4); }
                        else { Line(5,4,7,0); Line(7,0,5,-4); Line(9,8,13,0); Line(13,0,9,-8); }
                        break;
                }
            }
        }
    }
}
