using UnityEngine;

namespace Micromuseo
{
    /// <summary>Cambia color y emisión de un material tanto en URP (Lit) como en Built-in (Standard).</summary>
    public static class Colores
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int ColorStd = Shader.PropertyToID("_Color");
        static readonly int Emision = Shader.PropertyToID("_EmissionColor");

        public static void Pintar(Renderer r, Color color, Color emision)
        {
            var m = r.material;
            if (m.HasProperty(BaseColor)) m.SetColor(BaseColor, color);
            if (m.HasProperty(ColorStd)) m.SetColor(ColorStd, color);
            if (m.HasProperty(Emision))
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor(Emision, emision);
            }
        }
    }
}
