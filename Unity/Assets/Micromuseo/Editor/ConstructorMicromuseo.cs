using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Micromuseo.EditorMuseo
{
    /// <summary>
    /// Construye la escena completa del micromuseo con el mismo diseño que la versión web.
    /// Menú: Micromuseo → 2. Construir escena. Se puede volver a ejecutar sin perder nada:
    /// regenera la escena a partir de los modelos, texturas, sonidos y contenido.json.
    /// Convención: la persona está en el origen mirando hacia +Z (en la web es -Z).
    /// </summary>
    public static class ConstructorMicromuseo
    {
        const string Raiz = "Assets/Micromuseo";
        public const string RutaEscena = Raiz + "/Escenas/Micromuseo.unity";
        const string RutaMateriales = Raiz + "/Materiales";
        const string RutaTexturas = Raiz + "/Texturas";

        // Sala: 10 m de ancho (x), 9 m de fondo (z de -3 a 6), 4 m de alto
        const float Ancho = 10f, ZFrente = -3f, ZFondo = 6f, Alto = 4f;
        static readonly Vector3 PosEscenario = new Vector3(0, 1.42f, 1.5f);

        static TMP_FontAsset fuente;

        struct DefPieza
        {
            public string id;
            public Vector3 posicion;
            public float escala, escalaCentro, giro;
            public Color color;
        }

        // El giro de 180° hace que el frente del modelo (glTF +Z) mire hacia la persona
        static readonly DefPieza[] Piezas =
        {
            new DefPieza { id = "ajolote", posicion = new Vector3(-1.87f, 0, 2.08f), escala = 0.52f, escalaCentro = 1.55f, giro = 160f, color = Hex("#F6B3C2") },
            new DefPieza { id = "adn", posicion = new Vector3(0, 0, 2.8f), escala = 0.58f, escalaCentro = 1.2f, giro = 180f, color = Hex("#3FC1C9") },
            new DefPieza { id = "trajinera", posicion = new Vector3(1.87f, 0, 2.08f), escala = 0.62f, escalaCentro = 1.45f, giro = 210f, color = Hex("#F2C14E") },
        };

        [MenuItem("Micromuseo/2. Construir escena")]
        public static void ConstruirEscena()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RutaEscena));
            Directory.CreateDirectory(RutaMateriales);
            fuente = TMP_Settings.defaultFontAsset;
            if (fuente == null)
                throw new System.Exception("Falta TMP Essential Resources: Window → TextMeshPro → Import TMP Essential Resources.");
            PrepararTexturas();

            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Iluminacion();
            var rig = VisitanteXR();
            Sala();

            var gestorGO = new GameObject("Gestor del museo");
            var gestor = gestorGO.AddComponent<GestorMuseo>();
            gestor.contenidoJson = AssetDatabase.LoadAssetAtPath<TextAsset>(Raiz + "/Datos/contenido.json");

            var padrePiezas = new GameObject("Piezas").transform;
            gestor.piezas = Piezas.Select((d, i) => CrearPieza(d, i + 1, padrePiezas)).ToArray();

            EscenarioYFicha(gestor);
            PanelesYBotones(gestor);
            Audio(gestor);

            EditorSceneManager.SaveScene(escena, RutaEscena);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(RutaEscena, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[Micromuseo] Escena construida en {RutaEscena} (rig: {(rig ? rig.name : "FALTA")})");
        }

        // ------------------------------------------------------------------ escena

        static void Iluminacion()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#C9D3D0");
            RenderSettings.ambientEquatorColor = Hex("#A39A8C");
            RenderSettings.ambientGroundColor = Hex("#6E5A48");
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            // Sol que entra por la ventana del fondo
            var sol = new GameObject("Luz de la ventana").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.color = Hex("#FFE9CC");
            sol.intensity = 0.95f;
            sol.shadows = LightShadows.None; // sin sombras en tiempo real: el Quest 2 va más fluido
            sol.transform.rotation = Quaternion.LookRotation(new Vector3(0.35f, -0.8f, -0.5f));

            // Foco sobre el escenario central
            var foco = new GameObject("Foco del escenario").AddComponent<Light>();
            foco.type = LightType.Spot;
            foco.color = Hex("#FFF6E8");
            foco.intensity = 2.2f;
            foco.range = 6f;
            foco.spotAngle = 42f;
            foco.shadows = LightShadows.None;
            foco.transform.position = new Vector3(0, 3.9f, 0.6f);
            foco.transform.rotation = Quaternion.LookRotation(PosEscenario - foco.transform.position);
        }

        static GameObject VisitanteXR()
        {
            // XR Origin de los Starter Assets del XR Interaction Toolkit: cámara + dos controles con rayo
            var guid = AssetDatabase.FindAssets("\"XR Origin (XR Rig)\" t:Prefab").FirstOrDefault();
            if (guid == null)
            {
                Debug.LogError("[Micromuseo] No encuentro el prefab XR Origin (XR Rig). Importa el sample Starter Assets del XR Interaction Toolkit.");
                return null;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            // Posición fija: se desactiva todo desplazamiento (mover, teletransporte, escalar, girar)
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Locomotion" || t.name.Contains("Teleport"))
                    t.gameObject.SetActive(false);
            }

            // Altura fija a 1.40 m (modo Device): no depende del piso guardado en el límite del Quest,
            // que si está mal calibrado deja a la persona debajo del piso. Recentrar: mantener el botón Meta.
            foreach (var c in rig.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (c == null || c.GetType().Name != "XROrigin") continue;
                var so = new SerializedObject(c);
                so.FindProperty("m_RequestedTrackingOriginMode").enumValueIndex = 1; // Device
                so.FindProperty("m_CameraYOffset").floatValue = 1.4f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var cam = rig.GetComponentInChildren<Camera>(true);
            if (cam)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Hex("#CFE8E6");
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 50f;
            }
            return rig;
        }

        static void Sala()
        {
            var sala = new GameObject("Sala").transform;
            float fondo = ZFondo - ZFrente, zc = (ZFondo + ZFrente) / 2;

            // Piso de duela y alfombra bajo las piezas
            Plano("Piso", sala, new Vector3(0, 0, zc), Quaternion.Euler(90, 0, 0), new Vector2(Ancho, fondo),
                  MatTex($"Piso {Ancho}x{fondo}", "piso", new Vector2(Ancho / 2.5f, fondo / 2.5f), Color.white, 0.35f));
            Plano("Alfombra", sala, new Vector3(0, 0.004f, 2.1f), Quaternion.Euler(90, 0, 0), new Vector2(6.2f, 3.6f),
                  MatTex("Alfombra", "alfombra", new Vector2(3, 1.8f), Color.white, 0f));

            // Techo con vigas de madera
            Plano("Techo", sala, new Vector3(0, Alto, zc), Quaternion.Euler(-90, 0, 0), new Vector2(Ancho, fondo), Mat("Techo", Hex("#F3EEE4")));
            var viga = MatTex("Viga", "piso", new Vector2(Ancho / 2, 0.2f), Hex("#C9A27E"), 0.2f, normal: false);
            for (float z = ZFondo - 0.7f; z > ZFrente; z -= 1.4f)
                Caja("Viga", sala, new Vector3(0, Alto - 0.11f, z), new Vector3(Ancho, 0.22f, 0.16f), viga);

            // Muros con cenefa de talavera (1 m), moldura azul y zoclo
            Pared("Muro del fondo", sala, new Vector3(0, 0, ZFondo), 0f, Ancho);
            Pared("Muro de la entrada", sala, new Vector3(0, 0, ZFrente), 180f, Ancho);
            Pared("Muro izquierdo", sala, new Vector3(-Ancho / 2, 0, zc), -90f, fondo);
            Pared("Muro derecho", sala, new Vector3(Ancho / 2, 0, zc), 90f, fondo);

            // Ventana a los canales de Xochimilco con marco y parteluces
            const float vw = 4.45f, vh = 2.5f, vy = 2.3f;
            var foto = AssetDatabase.LoadAssetAtPath<Texture2D>($"{RutaTexturas}/ventana_xochimilco.jpg");
            var mFoto = MatSinLuz("Ventana Xochimilco", foto);
            Plano("Ventana", sala, new Vector3(0, vy, ZFondo - 0.02f), Quaternion.identity, new Vector2(vw, vh), mFoto);
            var marco = Mat("Marco", Hex("#6B4A33"));
            Caja("Marco superior", sala, new Vector3(0, vy + vh / 2 + 0.06f, ZFondo - 0.06f), new Vector3(vw + 0.24f, 0.12f, 0.12f), marco);
            Caja("Repisa", sala, new Vector3(0, vy - vh / 2 - 0.05f, ZFondo - 0.11f), new Vector3(vw + 0.4f, 0.1f, 0.22f), marco);
            foreach (var s in new[] { -1, 1 })
                Caja("Marco lateral", sala, new Vector3(s * (vw / 2 + 0.06f), vy, ZFondo - 0.06f), new Vector3(0.12f, vh + 0.12f, 0.12f), marco);
            Caja("Parteluz", sala, new Vector3(0, vy, ZFondo - 0.04f), new Vector3(0.05f, vh, 0.05f), marco);
            Caja("Travesaño", sala, new Vector3(0, vy + vh / 6, ZFondo - 0.04f), new Vector3(vw, 0.05f, 0.05f), marco);
            Texto("Título", sala, "MICROMUSEO DEL AJOLOTE", new Vector3(0, 3.8f, ZFondo - 0.03f), Quaternion.identity,
                  new Vector2(4.6f, 0.3f), 0.2f, Hex("#1F4E8C"), TextAlignmentOptions.Center, FontStyles.Bold);

            // Cuadros informativos en los muros laterales
            Cuadro("Cuadro axolotl", sala, new Vector3(-Ancho / 2 + 0.03f, 2.25f, 2.6f), -90f, Hex("#F6B3C2"),
                   "Axolotl", "«monstruo de agua» en náhuatl",
                   "Endémico del Valle de México; hoy sobrevive en Xochimilco. Vive de 10 a 15 años y mide hasta 30 cm.");
            Cuadro("Cuadro peligro", sala, new Vector3(Ancho / 2 - 0.03f, 2.25f, 2.6f), 90f, Hex("#F2C14E"),
                   "En peligro crítico", "Lista Roja de la UICN",
                   "En 1998 había unos 6000 por km²; en 2014, menos de 36. Cuidar el agua es la clave.");

            // Plantas en macetas de barro
            var plantas = new GameObject("Plantas").transform;
            plantas.SetParent(sala);
            foreach (var (x, z, s) in new[] { (-4.2f, 5.2f, 1.2f), (4.2f, 5.2f, 1.2f), (-2.9f, 5.5f, 0.9f), (2.9f, 5.5f, 0.9f),
                                              (-4.3f, -1.9f, 1.1f), (4.3f, -1.9f, 1.1f), (-4.3f, 1f, 0.8f), (4.3f, 1f, 0.8f) })
                Planta(plantas, new Vector3(x, 0, z), s);
        }

        static void Pared(string nombre, Transform padre, Vector3 basePos, float yaw, float largo)
        {
            // Contenedor en la base del muro; su -Z local apunta hacia dentro de la sala
            var p = new GameObject(nombre).transform;
            p.SetParent(padre);
            p.SetPositionAndRotation(basePos, Quaternion.Euler(0, yaw, 0));
            var muro = MatTex($"Muro {largo}", "muro", new Vector2(largo / 2, Alto / 2), Color.white, 0.05f);
            Plano("Aplanado", p, new Vector3(0, Alto / 2, 0), Quaternion.identity, new Vector2(largo, Alto), muro, local: true);
            var talavera = MatTex($"Talavera {largo}", "talavera", new Vector2(largo / 0.5f, 2), Color.white, 0.6f, normal: false);
            Plano("Cenefa de talavera", p, new Vector3(0, 0.5f, -0.01f), Quaternion.identity, new Vector2(largo, 1f), talavera, local: true);
            Caja("Moldura", p, new Vector3(0, 1.03f, -0.025f), new Vector3(largo, 0.06f, 0.05f), Mat("Moldura", Hex("#1F4E8C")), local: true);
            Caja("Zoclo", p, new Vector3(0, 0.06f, -0.02f), new Vector3(largo, 0.12f, 0.04f), MatTex($"Zoclo {largo}", "piso", new Vector2(largo / 2, 0.1f), Hex("#C9A27E"), 0.2f, normal: false), local: true);
        }

        static void Cuadro(string nombre, Transform padre, Vector3 pos, float yaw, Color acento, string titulo, string subtitulo, string texto)
        {
            var c = Panel(nombre, padre, pos, new Vector2(1.7f, 0.95f), acento, out _);
            c.rotation = Quaternion.Euler(0, yaw, 0);
            Texto("Título", c, titulo, new Vector3(-0.78f, 0.4f, -0.012f), Quaternion.identity, new Vector2(1.56f, 0.12f), 0.085f,
                  Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold, local: true, pivote: new Vector2(0, 1));
            Texto("Subtítulo", c, subtitulo, new Vector3(-0.78f, 0.28f, -0.012f), Quaternion.identity, new Vector2(1.56f, 0.07f), 0.045f,
                  acento, TextAlignmentOptions.TopLeft, FontStyles.Italic, local: true, pivote: new Vector2(0, 1));
            Texto("Texto", c, texto, new Vector3(-0.78f, 0.18f, -0.012f), Quaternion.identity, new Vector2(1.56f, 0.5f), 0.05f,
                  Hex("#E3F1EE"), TextAlignmentOptions.TopLeft, FontStyles.Normal, local: true, pivote: new Vector2(0, 1));
        }

        static void Planta(Transform padre, Vector3 pos, float escala)
        {
            var p = new GameObject("Planta").transform;
            p.SetParent(padre);
            p.SetPositionAndRotation(pos, Quaternion.Euler(0, (pos.x * 37 + pos.z * 11) % 360, 0));
            p.localScale = Vector3.one * escala;
            Cilindro("Maceta", p, new Vector3(0, 0.21f, 0), 0.2f, 0.42f, Mat("Barro", Hex("#B5562E")));
            Cilindro("Borde", p, new Vector3(0, 0.42f, 0), 0.23f, 0.05f, Mat("Barro oscuro", Hex("#A04A27")));
            Cilindro("Tierra", p, new Vector3(0, 0.445f, 0), 0.2f, 0.01f, Mat("Tierra", Hex("#3B2A1E")));
            string[] verdes = { "#2E7D32", "#388E3C", "#43A047", "#2F6B2F" };
            for (int i = 0; i < 9; i++)
            {
                float largo = 0.55f + (i % 4) * 0.12f;
                var eje = new GameObject("Hoja").transform;
                eje.SetParent(p, false);
                eje.localPosition = new Vector3(0, 0.42f, 0);
                eje.localRotation = Quaternion.Euler(0, i * 40, -(18 + (i % 3) * 14));
                var hoja = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(hoja.GetComponent<Collider>());
                hoja.name = "Lámina";
                hoja.transform.SetParent(eje, false);
                hoja.transform.localPosition = new Vector3(0, largo / 2, 0);
                hoja.transform.localScale = new Vector3(0.11f, largo, 0.03f);
                hoja.GetComponent<Renderer>().sharedMaterial = Mat("Hoja " + (i % 4), Hex(verdes[i % 4]));
            }
        }

        static Pieza CrearPieza(DefPieza d, int numero, Transform padre)
        {
            var raiz = new GameObject($"Pieza {numero} · {d.id}").transform;
            raiz.SetParent(padre);
            raiz.position = d.posicion;
            // la pieza "mira" en la misma dirección que la persona, así sus textos se leen de frente
            raiz.rotation = Quaternion.LookRotation(new Vector3(d.posicion.x, 0, d.posicion.z));

            var pieza = raiz.gameObject.AddComponent<Pieza>();
            pieza.id = d.id;
            pieza.escalaCentro = d.escalaCentro;

            // Pedestal de mármol con base, tapa y aro luminoso
            Cilindro("Pedestal", raiz, new Vector3(0, 0.47f, 0), 0.3f, 0.86f, MatTex("Mármol", "marmol", new Vector2(2, 1), Color.white, 0.55f));
            var metal = Mat("Metal oscuro", Hex("#2B2D42"));
            Cilindro("Base", raiz, new Vector3(0, 0.02f, 0), 0.36f, 0.04f, metal);
            Cilindro("Tapa", raiz, new Vector3(0, 0.88f, 0), 0.34f, 0.04f, metal);
            var aro = Cilindro("Aro", raiz, new Vector3(0, 0.885f, 0), 0.355f, 0.012f, Mat("Aro " + d.id, Hex("#9AA5A8")));
            pieza.aro = aro.GetComponent<Renderer>();
            var sombra = Plano("Sombra", raiz, new Vector3(0, 0.902f, 0), Quaternion.Euler(90, 0, 0), new Vector2(0.62f, 0.62f), MatSombra(), local: true);
            sombra.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Placa al frente del pedestal
            var placa = new GameObject("Placa").transform;
            placa.SetParent(raiz, false);
            placa.localPosition = new Vector3(0, 0.62f, -0.31f);
            pieza.placaFondo = Caja("Fondo", placa, Vector3.zero, new Vector3(0.52f, 0.1f, 0.01f), Mat("Placa " + d.id, Hex("#10302F")), local: true).GetComponent<Renderer>();
            pieza.placa = Texto("Texto", placa, $"{numero} · {d.id}", new Vector3(0, 0, -0.008f), Quaternion.identity,
                                new Vector2(0.5f, 0.09f), 0.04f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, local: true);

            // Modelo glTF (el mismo .glb que la web): un contenedor que vuela y otro interior que gira
            pieza.modelo = new GameObject("Modelo").transform;
            pieza.modelo.SetParent(raiz, false);
            pieza.modelo.localPosition = new Vector3(0, 0.9f, 0);
            pieza.modelo.localScale = Vector3.one * d.escala;
            pieza.giro = new GameObject("Giro").transform;
            pieza.giro.SetParent(pieza.modelo, false);
            pieza.giro.localRotation = Quaternion.Euler(0, d.giro, 0);
            var glb = AssetDatabase.LoadAssetAtPath<GameObject>($"{Raiz}/Modelos/{d.id}.glb");
            if (glb == null) throw new System.Exception($"No se pudo importar {d.id}.glb (¿falta el paquete glTFast?)");
            var instancia = (GameObject)PrefabUtility.InstantiatePrefab(glb) ?? Object.Instantiate(glb);
            instancia.name = d.id;
            instancia.transform.SetParent(pieza.giro, false);
            foreach (var c in instancia.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            ApoyarSobre(instancia.transform, pieza.modelo.position);

            // Sonido espacial: sale del propio modelo
            var fuenteAudio = pieza.modelo.gameObject.AddComponent<AudioSource>();
            fuenteAudio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Raiz}/Audio/{d.id}.ogg");
            fuenteAudio.playOnAwake = false;
            fuenteAudio.spatialBlend = 1f;
            fuenteAudio.rolloffMode = AudioRolloffMode.Logarithmic;
            fuenteAudio.minDistance = 1.2f;
            fuenteAudio.maxDistance = 15f;
            fuenteAudio.volume = 0.9f;
            pieza.sonido = fuenteAudio;
            pieza.voz = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Raiz}/Voz/voz_{d.id}.ogg");

            // Zona de selección amplia e invisible sobre el pedestal
            var zona = new GameObject("Zona de selección");
            zona.transform.SetParent(raiz, false);
            var capsula = zona.AddComponent<CapsuleCollider>();
            capsula.center = new Vector3(0, 0.85f, 0);
            capsula.radius = 0.42f;
            capsula.height = 1.6f;
            pieza.zona = zona.AddComponent<XRSimpleInteractable>();
            return pieza;
        }

        static void EscenarioYFicha(GestorMuseo g)
        {
            g.escenario = new GameObject("Escenario central").transform;
            g.escenario.position = PosEscenario;
            var plataforma = Cilindro("Plataforma luminosa", g.escenario, new Vector3(0, -0.2f, 0), 0.37f, 0.006f, Mat("Plataforma", Hex("#F6B3C2")));
            g.aroEscenario = plataforma;
            plataforma.SetActive(false);

            // Ficha de la pieza activa: debajo del modelo, inclinada hacia la persona
            var ficha = Panel("Ficha", null, new Vector3(0, 0.86f, 1.34f), new Vector2(1.15f, 0.5f), Hex("#F6B3C2"), out var acento);
            ficha.rotation = Quaternion.Euler(24f, 0, 0);
            g.ficha = ficha.gameObject;
            g.fichaAcento = acento;
            g.fichaTitulo = Texto("Título", ficha, "", new Vector3(-0.52f, 0.2f, -0.012f), Quaternion.identity,
                                  new Vector2(1.04f, 0.07f), 0.056f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold, local: true, pivote: new Vector2(0, 1));
            g.fichaSubtitulo = Texto("Subtítulo", ficha, "", new Vector3(-0.52f, 0.125f, -0.012f), Quaternion.identity,
                                     new Vector2(1.04f, 0.045f), 0.032f, Hex("#F6B3C2"), TextAlignmentOptions.TopLeft, FontStyles.Italic, local: true, pivote: new Vector2(0, 1));
            g.fichaTexto = Texto("Texto", ficha, "", new Vector3(-0.52f, 0.075f, -0.012f), Quaternion.identity,
                                 new Vector2(1.04f, 0.3f), 0.036f, Hex("#E3F1EE"), TextAlignmentOptions.TopLeft, FontStyles.Normal, local: true, pivote: new Vector2(0, 1));
            ficha.gameObject.SetActive(false);
        }

        static void PanelesYBotones(GestorMuseo g)
        {
            // Bienvenida y cierre ocupan el escenario central
            var bienvenida = Panel("Bienvenida", null, new Vector3(0, 1.45f, 1.55f), new Vector2(1.3f, 0.48f), Hex("#F6B3C2"), out _);
            g.bienvenida = bienvenida.gameObject;
            g.bienvenidaTitulo = Texto("Título", bienvenida, "", new Vector3(-0.58f, 0.19f, -0.012f), Quaternion.identity,
                                       new Vector2(1.16f, 0.08f), 0.062f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold, local: true, pivote: new Vector2(0, 1));
            g.bienvenidaTexto = Texto("Texto", bienvenida, "", new Vector3(-0.58f, 0.1f, -0.012f), Quaternion.identity,
                                      new Vector2(1.16f, 0.3f), 0.044f, Hex("#E3F1EE"), TextAlignmentOptions.TopLeft, FontStyles.Normal, local: true, pivote: new Vector2(0, 1));
            g.btnComenzar = Boton("Botón comenzar", null, new Vector3(0, 1.12f, 1.54f), Quaternion.identity, new Vector2(0.42f, 0.12f));

            var cierre = Panel("Cierre", null, new Vector3(0, 1.45f, 1.55f), new Vector2(1.3f, 0.5f), Hex("#F2C14E"), out _);
            g.cierre = cierre.gameObject;
            g.cierreTitulo = Texto("Título", cierre, "", new Vector3(-0.58f, 0.2f, -0.012f), Quaternion.identity,
                                   new Vector2(1.16f, 0.08f), 0.062f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold, local: true, pivote: new Vector2(0, 1));
            g.cierreTexto = Texto("Texto", cierre, "", new Vector3(-0.58f, 0.11f, -0.012f), Quaternion.identity,
                                  new Vector2(1.16f, 0.3f), 0.044f, Hex("#E3F1EE"), TextAlignmentOptions.TopLeft, FontStyles.Normal, local: true, pivote: new Vector2(0, 1));
            g.btnOtraVez = Boton("Botón volver a empezar", cierre, new Vector3(0, -0.34f, -0.01f), Quaternion.identity, new Vector2(0.5f, 0.12f), local: true);

            // Atril de control a la derecha: progreso, reinicio y sonido
            var atril = new GameObject("Atril de control").transform;
            atril.SetPositionAndRotation(new Vector3(1.2f, 0, 0.6f), Quaternion.Euler(0, 52f, 0));
            var metal = Mat("Metal oscuro", Hex("#2B2D42"));
            Cilindro("Poste", atril, new Vector3(0, 0.41f, 0), 0.04f, 0.82f, metal);
            Cilindro("Pie", atril, new Vector3(0, 0.015f, 0), 0.2f, 0.03f, metal);
            var cabeza = new GameObject("Tablero").transform;
            cabeza.SetParent(atril, false);
            cabeza.localPosition = new Vector3(0, 0.92f, 0);
            cabeza.localRotation = Quaternion.Euler(45f, 0, 0);
            cabeza.localScale = Vector3.one * 0.8f;
            Caja("Tablero", cabeza, new Vector3(0, 0, 0.02f), new Vector3(0.98f, 0.44f, 0.03f), metal, local: true);
            Caja("Pantalla", cabeza, new Vector3(0, 0.1f, 0.002f), new Vector3(0.92f, 0.2f, 0.004f), Mat("Panel", Hex("#10302F")), local: true);
            g.progresoTitulo = Texto("Progreso", cabeza, "", new Vector3(0, 0.14f, -0.004f), Quaternion.identity,
                                     new Vector2(0.9f, 0.07f), 0.046f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, local: true);
            g.progresoPuntos = Texto("Puntos", cabeza, "", new Vector3(0, 0.06f, -0.004f), Quaternion.identity,
                                     new Vector2(0.9f, 0.06f), 0.04f, Hex("#F6B3C2"), TextAlignmentOptions.Center, FontStyles.Normal, local: true);
            g.btnReiniciar = Boton("Botón reiniciar", cabeza, new Vector3(-0.22f, -0.1f, -0.01f), Quaternion.identity, new Vector2(0.38f, 0.11f), local: true);
            g.btnSonido = Boton("Botón sonido", cabeza, new Vector3(0.22f, -0.1f, -0.01f), Quaternion.identity, new Vector2(0.38f, 0.11f), local: true);

            cierre.gameObject.SetActive(false);
        }

        static void Audio(GestorMuseo g)
        {
            AudioSource Fuente(string nombre, string ruta, float volumen, bool bucle)
            {
                var a = new GameObject(nombre).AddComponent<AudioSource>();
                a.clip = ruta == null ? null : AssetDatabase.LoadAssetAtPath<AudioClip>($"{Raiz}/{ruta}.ogg");
                a.loop = bucle;
                a.playOnAwake = false;
                a.spatialBlend = 0f;
                a.volume = volumen;
                return a;
            }
            g.ambiente = Fuente("Ambiente sonoro", "Audio/ambiente", 0.3f, true);
            g.sfxCierre = Fuente("Sonido de cierre", "Audio/cierre", 0.6f, false);
            g.sfxClic = Fuente("Sonido de clic", "Audio/clic", 0.5f, false);
            g.narrador = Fuente("Narrador", null, 1f, false);
            g.vozBienvenida = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Raiz}/Voz/voz_bienvenida.ogg");
            g.vozCierre = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Raiz}/Voz/voz_cierre.ogg");
        }

        // --------------------------------------------------------------- utilidades

        /// <summary>Marca los mapas normales como tales y deja las texturas repetibles.</summary>
        static void PrepararTexturas()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { RutaTexturas }))
            {
                var ruta = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
                bool normal = ruta.Contains("_normal");
                bool cambio = false;
                if (normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; cambio = true; }
                var wrap = ruta.Contains("ventana") || ruta.Contains("sombra") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (imp.wrapMode != wrap) { imp.wrapMode = wrap; cambio = true; }
                if (ruta.Contains("sombra") && !imp.alphaIsTransparency) { imp.alphaIsTransparency = true; cambio = true; }
                if (imp.anisoLevel < 4) { imp.anisoLevel = 4; cambio = true; }
                if (cambio) imp.SaveAndReimport();
            }
        }

        static Transform Panel(string nombre, Transform padre, Vector3 pos, Vector2 tam, Color acento, out Renderer rAcento, bool local = false)
        {
            var p = new GameObject(nombre).transform;
            if (padre) p.SetParent(padre, false);
            if (local) p.localPosition = pos; else p.position = pos;
            Caja("Fondo", p, Vector3.zero, new Vector3(tam.x, tam.y, 0.01f), Mat("Panel", Hex("#10302F")), local: true);
            rAcento = Caja("Acento", p, new Vector3(-tam.x / 2 + 0.008f, 0, -0.006f), new Vector3(0.014f, tam.y - 0.04f, 0.002f),
                           Mat("Acento " + ColorUtility.ToHtmlStringRGB(acento), acento), local: true).GetComponent<Renderer>();
            return p;
        }

        static BotonVR Boton(string nombre, Transform padre, Vector3 pos, Quaternion rot, Vector2 tam, bool local = false)
        {
            var b = Caja(nombre, padre, pos, new Vector3(tam.x, tam.y, 0.02f), Mat("Botón", Hex("#F6B3C2")), local);
            b.transform.localRotation = rot;
            b.AddComponent<XRSimpleInteractable>();
            var boton = b.AddComponent<BotonVR>();
            boton.fondo = b.GetComponent<Renderer>();
            // el texto es hijo de un objeto escalado: se compensa la escala para no deformarlo
            var t = Texto("Etiqueta", b.transform, "Botón", new Vector3(0, 0, -0.6f), Quaternion.identity,
                          new Vector2(tam.x, tam.y), tam.y * 0.42f, Hex("#10302F"), TextAlignmentOptions.Center, FontStyles.Bold, local: true);
            t.transform.parent.localScale = new Vector3(1f / tam.x, 1f / tam.y, 1f / 0.02f);
            boton.etiqueta = t;
            return boton;
        }

        static TextMeshPro Texto(string nombre, Transform padre, string texto, Vector3 pos, Quaternion rot, Vector2 tam,
                                 float alturaLetra, Color color, TextAlignmentOptions alineacion, FontStyles estilo,
                                 bool local = false, Vector2? pivote = null)
        {
            // El TextMeshPro va dentro de un contenedor: la posición la lleva el contenedor
            // (el RectTransform del texto, sin un Canvas padre, no conserva su posición X/Y)
            var contenedor = new GameObject(nombre).transform;
            if (padre) contenedor.SetParent(padre, false);
            if (local) { contenedor.localPosition = pos; contenedor.localRotation = rot; }
            else contenedor.SetPositionAndRotation(pos, rot);
            var go = new GameObject("TMP");
            go.transform.SetParent(contenedor, false);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = fuente;
            tmp.text = texto;
            // En TextMeshPro 3D, fontSize 10 ≈ 1 m de altura de línea
            tmp.fontSize = alturaLetra * 10f;
            tmp.color = color;
            tmp.alignment = alineacion;
            tmp.fontStyle = estilo;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.rectTransform.pivot = pivote ?? new Vector2(0.5f, 0.5f);
            tmp.rectTransform.sizeDelta = tam;
            tmp.rectTransform.anchoredPosition3D = Vector3.zero;
            return tmp;
        }

        static GameObject Plano(string nombre, Transform padre, Vector3 pos, Quaternion rot, Vector2 tam, Material m, bool local = false)
        {
            // Quad: su cara visible mira hacia -Z local
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = nombre;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (padre) go.transform.SetParent(padre, false);
            if (local) { go.transform.localPosition = pos; go.transform.localRotation = rot; }
            else go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = new Vector3(tam.x, tam.y, 1);
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static GameObject Caja(string nombre, Transform padre, Vector3 pos, Vector3 escala, Material m, bool local = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            if (padre) go.transform.SetParent(padre, false);
            if (local) go.transform.localPosition = pos; else go.transform.position = pos;
            go.transform.localScale = escala;
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static GameObject Cilindro(string nombre, Transform padre, Vector3 pos, float radio, float alto, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = nombre;
            if (padre) go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(radio * 2, alto / 2, radio * 2);
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Sube o baja el modelo para que su parte inferior toque <paramref name="punto"/>.</summary>
        static void ApoyarSobre(Transform modelo, Vector3 punto)
        {
            var rs = modelo.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            modelo.position += new Vector3(punto.x - b.center.x, punto.y - b.min.y, punto.z - b.center.z);
            Debug.Log($"[Micromuseo] {modelo.name}: tamaño en pedestal {b.size:F2} m");
        }

        static Material Mat(string nombre, Color color)
        {
            var m = MaterialBase(nombre);
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.25f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Material con textura de color y, opcionalmente, mapa normal, repetidos <paramref name="repeticion"/> veces.</summary>
        static Material MatTex(string nombre, string textura, Vector2 repeticion, Color tinte, float brillo, bool normal = true)
        {
            var m = Mat(nombre, tinte);
            var color = AssetDatabase.LoadAssetAtPath<Texture2D>($"{RutaTexturas}/{textura}_color.jpg");
            m.mainTexture = color;
            m.mainTextureScale = repeticion;
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", color); m.SetTextureScale("_BaseMap", repeticion); }
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", brillo);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", brillo);
            var mapaNormal = normal ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{RutaTexturas}/{textura}_normal.jpg") : null;
            if (mapaNormal)
            {
                m.SetTexture("_BumpMap", mapaNormal);
                m.SetTextureScale("_BumpMap", repeticion);
                m.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MatSinLuz(string nombre, Texture2D tex)
        {
            var ruta = $"{RutaMateriales}/{nombre}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(Shader.Find("Unlit/Texture"));
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.mainTexture = tex;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MatSombra()
        {
            var ruta = $"{RutaMateriales}/Sombra de contacto.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(Shader.Find("Unlit/Transparent"));
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{RutaTexturas}/sombra.png");
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MaterialBase(string nombre)
        {
            var ruta = $"{RutaMateriales}/{nombre}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                bool urp = GraphicsSettings.currentRenderPipeline != null;
                m = new Material(Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard"));
                AssetDatabase.CreateAsset(m, ruta);
            }
            return m;
        }

        static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;
    }
}
