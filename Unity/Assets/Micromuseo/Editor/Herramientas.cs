using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Micromuseo.EditorMuseo
{
    /// <summary>Utilidades para preparar el proyecto y revisar la escena desde la línea de comandos.</summary>
    public static class Herramientas
    {
        /// <summary>Importa TMP Essential Resources si faltan (fuente con acentos para los textos 3D).</summary>
        public static void PrepararRecursos()
        {
            if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                Debug.Log("[Micromuseo] TMP Essential Resources ya estaba importado.");
                return;
            }
            var ruta = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
            AssetDatabase.ImportPackage(ruta, false);
            AssetDatabase.Refresh();
            Debug.Log("[Micromuseo] TMP Essential Resources importado desde " + ruta);
        }

        /// <summary>
        /// Renderiza la escena desde la posición de la persona (1.3 m, sentada) a PNG,
        /// para revisar la composición sin visor. Uso: -executeMethod ...Herramientas.Capturas
        /// </summary>
        public static void Capturas()
        {
            EditorSceneManager.OpenScene(ConstructorMicromuseo.RutaEscena);
            var gestor = Object.FindAnyObjectByType<GestorMuseo>();
            Directory.CreateDirectory("Capturas");
            gestor.AplicarContenido();

            var go = new GameObject("Cámara de captura");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.81f, 0.91f, 0.9f);
            cam.fieldOfView = 75f;
            cam.nearClipPlane = 0.05f;
            go.transform.SetPositionAndRotation(new Vector3(0, 1.3f, 0), Quaternion.Euler(8f, 0, 0));

            Guardar(cam, "Capturas/1_bienvenida.png");

            // Simula cada pieza en el escenario central con su ficha debajo
            gestor.bienvenida.SetActive(false);
            gestor.btnComenzar.gameObject.SetActive(false);
            gestor.aroEscenario.SetActive(true);
            foreach (var p in gestor.piezas)
            {
                var pos = p.modelo.localPosition;
                var esc = p.modelo.localScale;
                var rot = p.giro.localRotation;
                p.modelo.position = gestor.escenario.position + Vector3.down * 0.2f;
                p.modelo.localScale = esc * p.escalaCentro;
                p.giro.localRotation = Quaternion.Euler(0, 180f - p.transform.eulerAngles.y + 25f, 0);
                gestor.MostrarFicha(p);
                Guardar(cam, $"Capturas/2_centro_{p.id}.png");
                p.modelo.localPosition = pos;
                p.modelo.localScale = esc;
                p.giro.localRotation = rot;
            }
            gestor.ficha.SetActive(false);
            gestor.aroEscenario.SetActive(false);
            gestor.cierre.SetActive(true);
            Guardar(cam, "Capturas/3_cierre.png");
            gestor.cierre.SetActive(false);

            // Vistas laterales de la sala
            foreach (var (nombre, yaw) in new[] { ("izq", -60f), ("der", 60f) })
            {
                go.transform.SetPositionAndRotation(new Vector3(0, 1.3f, 0), Quaternion.Euler(5f, yaw, 0));
                Guardar(cam, $"Capturas/4_lado_{nombre}.png");
            }
            Object.DestroyImmediate(go);
            Debug.Log("[Micromuseo] Capturas guardadas en Unity/Capturas/");
        }

        /// <summary>Construye la escena y genera las capturas en una sola ejecución.</summary>
        public static void ConstruirYCapturar()
        {
            PrepararRecursos();
            ConstructorMicromuseo.ConstruirEscena();
            Capturas();
        }

        static void Guardar(Camera cam, string ruta)
        {
            const int w = 1280, h = 800;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            // TextMeshPro genera su malla al actualizarse; se fuerza antes de renderizar
            foreach (var t in Object.FindObjectsByType<TMP_Text>()) t.ForceMeshUpdate();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            File.WriteAllBytes(ruta, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
