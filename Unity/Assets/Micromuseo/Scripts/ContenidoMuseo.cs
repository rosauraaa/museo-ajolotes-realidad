using System;
using UnityEngine;

namespace Micromuseo
{
    /// <summary>
    /// Textos del museo. Se leen del mismo contenido.json que usa la versión web,
    /// así ambas implementaciones comparten exactamente el mismo concepto.
    /// </summary>
    [Serializable]
    public class ContenidoMuseo
    {
        public string titulo;
        public Bloque bienvenida;
        public InfoPieza[] piezas;
        public Bloque cierre;
        public Controles controles;

        public static ContenidoMuseo Desde(TextAsset json) => JsonUtility.FromJson<ContenidoMuseo>(json.text);

        public InfoPieza Buscar(string id) => Array.Find(piezas, p => p.id == id);
    }

    [Serializable]
    public class Bloque
    {
        public string titulo;
        public string texto;
        public string boton;
    }

    [Serializable]
    public class InfoPieza
    {
        public string id;
        public string titulo;
        public string subtitulo;
        public string texto;
        public string color;

        public Color Color => ColorUtility.TryParseHtmlString(color, out var c) ? c : Color.white;
    }

    [Serializable]
    public class Controles
    {
        public string progreso;
        public string reiniciar;
        public string silenciar;
        public string activarSonido;
    }
}
