using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Micromuseo
{
    /// <summary>Botón 3D que se apunta con el rayo y se pulsa con el gatillo.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class BotonVR : MonoBehaviour
    {
        public Renderer fondo;
        public TMP_Text etiqueta;
        public Color color = new Color32(0xF6, 0xB3, 0xC2, 0xFF);
        public Color colorEncima = Color.white;
        public UnityEvent alPulsar = new UnityEvent();

        XRSimpleInteractable zona;

        void Awake()
        {
            zona = GetComponent<XRSimpleInteractable>();
            zona.selectEntered.AddListener(_ => alPulsar.Invoke());
            zona.hoverEntered.AddListener(_ => Colores.Pintar(fondo, colorEncima, color * 0.3f));
            zona.hoverExited.AddListener(_ => Colores.Pintar(fondo, color, Color.black));
            Colores.Pintar(fondo, color, Color.black);
        }

        public string Texto
        {
            set => etiqueta.text = value;
        }

        /// <summary>Muestra u oculta el botón; oculto no recibe el rayo.</summary>
        public void Activo(bool si)
        {
            gameObject.SetActive(si);
            if (si) Colores.Pintar(fondo, color, Color.black);
        }
    }
}
