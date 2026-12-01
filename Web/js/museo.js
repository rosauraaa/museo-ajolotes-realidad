/* Lógica del recorrido: bienvenida → tres piezas (cada una cuenta una sola vez) → cierre → reinicio.
 * Al seleccionar una pieza, vuela al escenario central, su ficha aparece debajo y una voz la narra. */

AFRAME.registerComponent('museo', {
  init() {
    this.visitados = new Set();
    this.iniciado = false;
    this.silencio = false;
    this.audioListo = false;
    this.activa = null;
    this.cierreMostrado = false;

    const escena = this.el;
    const cargar = fetch('assets/contenido.json').then(r => r.json());
    const lista = new Promise(res => escena.hasLoaded ? res() : escena.addEventListener('loaded', res));
    Promise.all([cargar, lista]).then(([contenido]) => this.preparar(contenido));

    this.prepararPantallaInicio();
    escena.addEventListener('enter-vr', () => this.desbloquearAudio());
  },

  /* Botón «Iniciar experiencia» de la página: es la acción explícita que habilita el audio. */
  prepararPantallaInicio() {
    const estado = document.getElementById('estado-xr');
    const boton = document.getElementById('btn-iniciar');
    this.vrDisponible = false;
    if (navigator.xr && navigator.xr.isSessionSupported) {
      navigator.xr.isSessionSupported('immersive-vr').then(ok => {
        this.vrDisponible = ok;
        estado.textContent = ok
          ? 'Visor listo: al iniciar entrarás a realidad virtual.'
          : 'Este navegador no ofrece realidad virtual inmersiva; se abrirá la vista previa en pantalla.';
      }).catch(() => { estado.textContent = 'No se pudo comprobar WebXR; se abrirá la vista previa.'; });
    } else {
      estado.textContent = window.isSecureContext
        ? 'Este navegador no tiene WebXR; se abrirá la vista previa en pantalla.'
        : 'WebXR requiere HTTPS. Abre la dirección publicada con https://';
    }
    boton.addEventListener('click', () => {
      this.desbloquearAudio();
      document.getElementById('inicio').classList.add('oculto');
      if (this.vrDisponible) this.el.enterVR();
    });
  },

  desbloquearAudio() {
    const ctx = THREE.AudioContext.getContext();
    if (ctx.state === 'suspended') ctx.resume();
    if (this.audioListo) return;
    this.audioListo = true;
    document.getElementById('ambiente').components.sound.playSound();
    if (this.contenido && !this.iniciado) this.narrar('bienvenida');
  },

  preparar(c) {
    this.contenido = c;
    this.piezas = Array.from(document.querySelectorAll('[pieza]')).map(el => el.components.pieza);
    for (const p of this.piezas) {
      p.configurar(c.piezas.find(i => i.id === p.data.id));
      p.el.addEventListener('pieza-seleccionada', e => this.seleccionar(e.detail.id));
    }

    document.getElementById('panel-bienvenida').setAttribute('panel', { titulo: c.bienvenida.titulo, texto: c.bienvenida.texto });
    document.getElementById('btn-comenzar').setAttribute('boton', 'texto', c.bienvenida.boton);
    document.getElementById('panel-cierre').setAttribute('panel', { titulo: c.cierre.titulo, texto: c.cierre.texto });
    document.getElementById('btn-otra-vez').setAttribute('boton', 'texto', c.cierre.boton);
    document.getElementById('btn-reiniciar').setAttribute('boton', 'texto', c.controles.reiniciar);

    this.ficha = document.getElementById('ficha');
    this.aroEscenario = document.getElementById('aro-escenario');
    this.btnComenzar = document.getElementById('btn-comenzar');
    this.btnOtraVez = document.getElementById('btn-otra-vez');
    this.btnComenzar.addEventListener('click', () => this.comenzar());
    this.btnOtraVez.addEventListener('click', () => this.reiniciar());
    document.getElementById('btn-reiniciar').addEventListener('click', () => this.reiniciar());
    document.getElementById('btn-sonido').addEventListener('click', () => this.alternarSonido());

    // Al terminar la narración de la última pieza nueva aparece el cierre
    for (const v of document.querySelectorAll('.voz')) {
      v.addEventListener('sound-ended', () => this.revisarCierre());
    }

    this.clic(document.getElementById('btn-reiniciar'), true);
    this.clic(document.getElementById('btn-sonido'), true);
    this.mostrarBienvenida();
    if (this.audioListo) this.narrar('bienvenida');
  },

  /* Activa o desactiva que el rayo pueda seleccionar un elemento. */
  clic(el, si) {
    el.classList.toggle('clickable', si);
    for (const r of document.querySelectorAll('[raycaster]')) {
      if (r.components.raycaster) r.components.raycaster.refreshObjects();
    }
  },

  sonar(id) {
    const s = document.getElementById(id).components.sound;
    if (s) { s.stopSound(); s.playSound(); }
  },

  callar() {
    clearTimeout(this.temporizadorVoz);
    for (const v of document.querySelectorAll('.voz')) {
      const s = v.components.sound;
      if (s) s.stopSound();
    }
    this.narrando = null;
  },

  narrar(clave, retraso = 0) {
    this.callar();
    this.temporizadorVoz = setTimeout(() => {
      this.narrando = clave;
      this.sonar('voz-' + clave);
    }, retraso);
  },

  mostrarBienvenida() {
    this.iniciado = false;
    this.cierreMostrado = false;
    document.getElementById('bienvenida').object3D.visible = true;
    document.getElementById('cierre').object3D.visible = false;
    this.clic(this.btnComenzar, true);
    this.clic(this.btnOtraVez, false);
    for (const p of this.piezas) p.seleccionable(false);
    this.actualizarProgreso();
  },

  comenzar() {
    this.desbloquearAudio();
    this.callar();
    this.sonar('sfx-clic');
    this.iniciado = true;
    document.getElementById('bienvenida').object3D.visible = false;
    this.clic(this.btnComenzar, false);
    for (const p of this.piezas) p.seleccionable(true);
  },

  seleccionar(id) {
    if (!this.iniciado || this.cierreMostrado) return;
    const pieza = this.piezas.find(p => p.data.id === id);
    if (this.activa === pieza) return; // ya está en el centro
    if (this.activa) this.activa.regresar();
    this.activa = pieza;

    const destino = new THREE.Vector3();
    document.getElementById('escenario').object3D.getWorldPosition(destino);
    destino.y -= 0.2;
    pieza.volarAlCentro(destino);
    this.aroEscenario.setAttribute('material', { color: pieza.data.color, emissive: pieza.data.color });
    this.aroEscenario.object3D.visible = true;

    // La ficha aparece debajo del modelo cuando termina de llegar, y la voz la lee
    this.ficha.object3D.visible = false;
    clearTimeout(this.temporizadorFicha);
    this.temporizadorFicha = setTimeout(() => {
      this.ficha.setAttribute('panel', { titulo: pieza.info.titulo, subtitulo: pieza.info.subtitulo, texto: pieza.info.texto, acento: pieza.data.color });
      this.ficha.object3D.visible = true;
    }, 1100);
    this.narrar(id, 1300);

    // Cada pieza cuenta una sola vez: el Set ignora selecciones repetidas
    if (!this.visitados.has(id)) {
      this.visitados.add(id);
      this.actualizarProgreso();
    }
  },

  revisarCierre() {
    if (this.cierreMostrado || this.visitados.size !== this.piezas.length) return;
    if (!this.activa || this.narrando !== this.activa.data.id) return;
    this.narrando = null;
    setTimeout(() => this.mostrarCierre(), 700);
  },

  mostrarCierre() {
    if (this.cierreMostrado || this.visitados.size !== this.piezas.length) return;
    this.cierreMostrado = true;
    if (this.activa) this.activa.regresar();
    this.activa = null;
    this.ficha.object3D.visible = false;
    this.aroEscenario.object3D.visible = false;
    for (const p of this.piezas) p.seleccionable(false);
    document.getElementById('cierre').object3D.visible = true;
    this.clic(this.btnOtraVez, true);
    this.sonar('sfx-cierre');
    this.narrar('cierre', 1800);
  },

  reiniciar() {
    clearTimeout(this.temporizadorFicha);
    this.callar();
    this.sonar('sfx-clic');
    this.visitados.clear();
    this.activa = null;
    this.ficha.object3D.visible = false;
    this.aroEscenario.object3D.visible = false;
    for (const p of this.piezas) p.restablecer();
    this.mostrarBienvenida();
    this.narrar('bienvenida', 600);
  },

  alternarSonido() {
    this.silencio = !this.silencio;
    const escucha = this.el.audioListener;
    if (escucha) escucha.setMasterVolume(this.silencio ? 0 : 1);
    const c = this.contenido.controles;
    document.getElementById('btn-sonido').setAttribute('boton', 'texto', this.silencio ? c.activarSonido : c.silenciar);
    if (!this.silencio) this.sonar('sfx-clic');
  },

  actualizarProgreso() {
    const total = this.piezas.length;
    const n = this.visitados.size;
    const puntos = this.piezas.map(p => (this.visitados.has(p.data.id) ? '●' : '○')).join('  ');
    document.getElementById('panel-progreso').setAttribute('panel', {
      titulo: `${this.contenido.controles.progreso}: ${n} / ${total}`, texto: puntos,
      acento: n === total ? '#F2C14E' : '#F6B3C2'
    });
  }
});
