using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Micromuseo
{
    /// <summary>
    /// Recorrido del museo: bienvenida → tres piezas (cada una cuenta una sola vez) → cierre → reinicio.
    /// Al seleccionar una pieza, vuela al escenario central, su ficha aparece debajo y una voz la narra.
    /// </summary>
    public class GestorMuseo : MonoBehaviour
    {
        [Header("Contenido compartido con la versión web")]
        public TextAsset contenidoJson;

        [Header("Piezas y escenario central")]
        public Pieza[] piezas;
        public Transform escenario;
        public GameObject aroEscenario;

        [Header("Ficha bajo el modelo")]
        public GameObject ficha;
        public TMP_Text fichaTitulo;
        public TMP_Text fichaSubtitulo;
        public TMP_Text fichaTexto;
        public Renderer fichaAcento;

        [Header("Paneles")]
        public GameObject bienvenida;
        public TMP_Text bienvenidaTitulo;
        public TMP_Text bienvenidaTexto;
        public GameObject cierre;
        public TMP_Text cierreTitulo;
        public TMP_Text cierreTexto;
        public TMP_Text progresoTitulo;
        public TMP_Text progresoPuntos;

        [Header("Botones")]
        public BotonVR btnComenzar;
        public BotonVR btnOtraVez;
        public BotonVR btnReiniciar;
        public BotonVR btnSonido;

        [Header("Audio")]
        public AudioSource ambiente;
        public AudioSource sfxCierre;
        public AudioSource sfxClic;
        public AudioSource narrador;
        public AudioClip vozBienvenida;
        public AudioClip vozCierre;

        readonly HashSet<string> visitados = new HashSet<string>();
        ContenidoMuseo contenido;
        bool iniciado, silencio, cierreMostrado;
        Pieza activa;
        Coroutine secuencia;

        void Start()
        {
            AplicarContenido();
            foreach (var p in piezas) p.Seleccionada += Seleccionar;

            btnComenzar.alPulsar.AddListener(Comenzar);
            btnOtraVez.alPulsar.AddListener(Reiniciar);
            btnReiniciar.alPulsar.AddListener(Reiniciar);
            btnSonido.alPulsar.AddListener(AlternarSonido);

            AudioListener.volume = 1f;
            ambiente.Play();
            MostrarBienvenida();
            Narrar(vozBienvenida, 1f);
        }

        /// <summary>Vuelca los textos de contenido.json en piezas, paneles y botones.</summary>
        public void AplicarContenido()
        {
            contenido = ContenidoMuseo.Desde(contenidoJson);
            for (int i = 0; i < piezas.Length; i++)
                piezas[i].Configurar(contenido.Buscar(piezas[i].id), i + 1);

            bienvenidaTitulo.text = contenido.bienvenida.titulo;
            bienvenidaTexto.text = contenido.bienvenida.texto;
            btnComenzar.Texto = contenido.bienvenida.boton;
            cierreTitulo.text = contenido.cierre.titulo;
            cierreTexto.text = contenido.cierre.texto;
            btnOtraVez.Texto = contenido.cierre.boton;
            btnReiniciar.Texto = contenido.controles.reiniciar;
            btnSonido.Texto = contenido.controles.silenciar;
            ActualizarProgreso();
        }

        /// <summary>Llena la ficha central con la información de una pieza (también se usa para capturas).</summary>
        public void MostrarFicha(Pieza p)
        {
            fichaTitulo.text = p.Info.titulo;
            fichaSubtitulo.text = p.Info.subtitulo;
            fichaSubtitulo.color = p.Acento;
            fichaTexto.text = p.Info.texto;
            Colores.Pintar(fichaAcento, p.Acento, Color.black);
            ficha.SetActive(true);
        }

        void MostrarBienvenida()
        {
            iniciado = false;
            cierreMostrado = false;
            bienvenida.SetActive(true);
            btnComenzar.Activo(true);
            cierre.SetActive(false);
            btnOtraVez.Activo(false);
            ficha.SetActive(false);
            aroEscenario.SetActive(false);
            foreach (var p in piezas) p.Seleccionable(false);
            ActualizarProgreso();
        }

        public void Comenzar()
        {
            Callar();
            sfxClic.Play();
            iniciado = true;
            bienvenida.SetActive(false);
            btnComenzar.Activo(false);
            foreach (var p in piezas) p.Seleccionable(true);
        }

        void Seleccionar(Pieza pieza)
        {
            if (!iniciado || cierreMostrado || pieza == activa) return;
            if (activa) activa.Regresar();
            activa = pieza;

            pieza.VolarAlCentro(escenario.position + Vector3.down * 0.2f);
            Colores.Pintar(aroEscenario.GetComponent<Renderer>(), pieza.Acento, pieza.Acento * 0.8f);
            aroEscenario.SetActive(true);
            ficha.SetActive(false);

            if (secuencia != null) StopCoroutine(secuencia);
            secuencia = StartCoroutine(PresentarPieza(pieza));

            // Cada pieza cuenta una sola vez: HashSet.Add devuelve false si ya estaba
            if (visitados.Add(pieza.id)) ActualizarProgreso();
        }

        IEnumerator PresentarPieza(Pieza pieza)
        {
            Callar();
            yield return new WaitForSeconds(1.1f); // el modelo termina de llegar
            MostrarFicha(pieza);
            yield return new WaitForSeconds(0.2f);
            narrador.clip = pieza.voz;
            narrador.Play();
            // al terminar la narración de la última pieza nueva aparece el cierre
            yield return new WaitWhile(() => narrador.isPlaying);
            secuencia = null;
            if (visitados.Count == piezas.Length)
            {
                yield return new WaitForSeconds(0.7f);
                MostrarCierre();
            }
        }

        void MostrarCierre()
        {
            if (cierreMostrado) return;
            cierreMostrado = true;
            if (activa) activa.Regresar();
            activa = null;
            ficha.SetActive(false);
            aroEscenario.SetActive(false);
            foreach (var p in piezas) p.Seleccionable(false);
            cierre.SetActive(true);
            btnOtraVez.Activo(true);
            sfxCierre.Play();
            Narrar(vozCierre, 1.8f);
        }

        public void Reiniciar()
        {
            if (secuencia != null) { StopCoroutine(secuencia); secuencia = null; }
            Callar();
            sfxClic.Play();
            visitados.Clear();
            activa = null;
            foreach (var p in piezas) p.Restablecer();
            MostrarBienvenida();
            Narrar(vozBienvenida, 0.6f);
        }

        void Callar()
        {
            narrador.Stop();
        }

        void Narrar(AudioClip clip, float retraso)
        {
            narrador.Stop();
            narrador.clip = clip;
            narrador.PlayDelayed(retraso);
        }

        public void AlternarSonido()
        {
            silencio = !silencio;
            AudioListener.volume = silencio ? 0f : 1f;
            btnSonido.Texto = silencio ? contenido.controles.activarSonido : contenido.controles.silenciar;
            if (!silencio) sfxClic.Play();
        }

        void ActualizarProgreso()
        {
            int n = visitados.Count, total = piezas.Length;
            progresoTitulo.text = $"{contenido.controles.progreso}: {n} / {total}";
            progresoPuntos.text = string.Join("  ", piezas.Select(p => visitados.Contains(p.id) ? "●" : "○"));
        }
    }
}
