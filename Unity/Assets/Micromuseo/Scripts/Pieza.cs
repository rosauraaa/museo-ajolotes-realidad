using System;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Micromuseo
{
    /// <summary>
    /// Una pieza del museo: se apunta con el rayo y se selecciona con el gatillo.
    /// Al activarse, su modelo vuela en arco al escenario central, se agranda y gira despacio;
    /// al elegir otra pieza regresa a su pedestal. El sonido del modelo es espacial.
    /// </summary>
    public class Pieza : MonoBehaviour
    {
        public string id;
        public XRSimpleInteractable zona;
        public Renderer aro;
        public TMP_Text placa;
        public Renderer placaFondo;
        [Tooltip("Contenedor que vuela (posición y escala)")]
        public Transform modelo;
        [Tooltip("Contenedor interior que gira")]
        public Transform giro;
        public AudioSource sonido;
        public AudioClip voz;
        public float escalaCentro = 1.5f;
        public float segundosPorVuelta = 16f;

        public event Action<Pieza> Seleccionada;
        public InfoPieza Info { get; private set; }
        public Color Acento { get; private set; } = Color.white;

        static readonly Color Gris = new Color(0.6f, 0.65f, 0.66f);
        static readonly Color FondoPlaca = new Color32(0x10, 0x30, 0x2F, 0xFF);
        static readonly Color FondoPlacaVisitada = new Color32(0x2E, 0x7D, 0x7A, 0xFF);

        int numero;
        bool visitada, encima, enCentro;
        Vector3 posReposo, escalaReposo;
        float yawReposo;
        Vuelo vuelo;

        class Vuelo
        {
            public float t, dur;
            public Vector3 p0, p1;
            public float s0, s1, y0, y1;
        }

        void Awake()
        {
            GuardarReposo();
            zona.selectEntered.AddListener(_ => Seleccionada?.Invoke(this));
            zona.hoverEntered.AddListener(_ => { encima = true; PintarAro(); });
            zona.hoverExited.AddListener(_ => { encima = false; PintarAro(); });
        }

        void GuardarReposo()
        {
            if (escalaReposo != Vector3.zero) return;
            posReposo = modelo.localPosition;
            escalaReposo = modelo.localScale;
            yawReposo = giro.localEulerAngles.y;
        }

        public void Configurar(InfoPieza info, int numeroPieza)
        {
            GuardarReposo();
            Info = info;
            Acento = info.Color;
            numero = numeroPieza;
            Restablecer();
        }

        public void Seleccionable(bool si)
        {
            zona.enabled = si;
            if (!si) { encima = false; PintarAro(); }
        }

        /// <summary>Vuela al punto <paramref name="destinoMundo"/> y queda mirando hacia la persona.</summary>
        public void VolarAlCentro(Vector3 destinoMundo)
        {
            visitada = true;
            enCentro = true;
            PintarAro();
            PintarPlaca();
            var destino = transform.InverseTransformPoint(destinoMundo);
            // la raíz está girada hacia la persona: se compensa para que el modelo quede de frente
            float yaw = 180f - transform.eulerAngles.y;
            IniciarVuelo(destino, escalaReposo.x * escalaCentro, yaw, 1.3f);
            sonido.Stop();
            sonido.Play();
        }

        public void Regresar(bool inmediato = false)
        {
            if (!enCentro && vuelo == null) return;
            enCentro = false;
            IniciarVuelo(posReposo, escalaReposo.x, yawReposo, inmediato ? 0.001f : 1f);
        }

        void IniciarVuelo(Vector3 pos, float escala, float yaw, float dur)
        {
            float actual = giro.localEulerAngles.y;
            vuelo = new Vuelo
            {
                dur = dur,
                p0 = modelo.localPosition, p1 = pos,
                s0 = modelo.localScale.x, s1 = escala,
                y0 = actual, y1 = actual + Mathf.DeltaAngle(actual, yaw) // camino corto
            };
        }

        public void Restablecer()
        {
            visitada = false;
            Regresar(true);
            PintarAro();
            PintarPlaca();
        }

        void Update()
        {
            if (vuelo != null)
            {
                vuelo.t = Mathf.Min(1f, vuelo.t + Time.deltaTime / vuelo.dur);
                float t = vuelo.t;
                float k = t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f; // suave al salir y al llegar
                var p = Vector3.Lerp(vuelo.p0, vuelo.p1, k);
                p.y += Mathf.Sin(Mathf.PI * k) * 0.35f; // arco
                modelo.localPosition = p;
                modelo.localScale = Vector3.one * Mathf.Lerp(vuelo.s0, vuelo.s1, k);
                giro.localRotation = Quaternion.Euler(0f, Mathf.Lerp(vuelo.y0, vuelo.y1, k), 0f);
                if (vuelo.t >= 1f) vuelo = null;
            }
            else if (enCentro)
            {
                // giro lento y constante: sin destellos ni movimientos bruscos
                giro.Rotate(0f, 360f / segundosPorVuelta * Time.deltaTime, 0f, Space.Self);
            }
        }

        void PintarAro()
        {
            Color color = Gris, emision = Color.black;
            if (visitada) { color = Acento; emision = Acento * 0.5f; }
            if (encima) { color = Color.white; emision = Acento * 0.9f; }
            Colores.Pintar(aro, color, emision);
        }

        void PintarPlaca()
        {
            if (Info == null) return;
            // la fuente LiberationSans no trae ✓; se marca con ● (sí incluido)
            placa.text = $"{numero} · {Info.titulo}{(visitada ? "  ●" : "")}";
            if (placaFondo) Colores.Pintar(placaFondo, visitada ? FondoPlacaVisitada : FondoPlaca, Color.black);
        }
    }
}
