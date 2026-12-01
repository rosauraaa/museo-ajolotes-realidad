/* Componentes visuales del Micromuseo del Ajolote.
 * Los textos se dibujan en un <canvas> y se usan como textura: así se ven nítidos
 * en el visor y admiten acentos, ñ y signos de apertura sin fuentes especiales. */

const PX_POR_METRO = 1000;           // resolución del texto dibujado
const FUENTE = '"Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif';

function rectRedondeado(ctx, x, y, w, h, r) {
  ctx.beginPath();
  ctx.moveTo(x + r, y);
  ctx.arcTo(x + w, y, x + w, y + h, r);
  ctx.arcTo(x + w, y + h, x, y + h, r);
  ctx.arcTo(x, y + h, x, y, r);
  ctx.arcTo(x, y, x + w, y, r);
  ctx.closePath();
}

/* Divide el texto en líneas que caben en `ancho` píxeles. */
function partirLineas(ctx, texto, ancho) {
  const lineas = [];
  for (const parrafo of String(texto).split('\n')) {
    let linea = '';
    for (const palabra of parrafo.split(' ')) {
      const prueba = linea ? linea + ' ' + palabra : palabra;
      if (ctx.measureText(prueba).width > ancho && linea) {
        lineas.push(linea);
        linea = palabra;
      } else {
        linea = prueba;
      }
    }
    lineas.push(linea);
  }
  return lineas;
}

/* Crea un plano con textura de canvas y devuelve {canvas, ctx, textura, mesh}. */
function planoCanvas(el, ancho, alto) {
  const escala = Math.min(PX_POR_METRO, 2048 / ancho, 2048 / alto);
  const canvas = document.createElement('canvas');
  canvas.width = Math.round(ancho * escala);
  canvas.height = Math.round(alto * escala);
  const textura = new THREE.CanvasTexture(canvas);
  textura.colorSpace = THREE.SRGBColorSpace;
  textura.anisotropy = 4;
  const material = new THREE.MeshBasicMaterial({ map: textura, transparent: true, depthWrite: true });
  const mesh = new THREE.Mesh(new THREE.PlaneGeometry(ancho, alto), material);
  el.setObject3D('mesh', mesh);
  return { canvas, ctx: canvas.getContext('2d'), textura, mesh, escala: escala / PX_POR_METRO };
}

/* Panel de información: título, subtítulo y cuerpo de texto. */
AFRAME.registerComponent('panel', {
  schema: {
    ancho: { default: 1.2 },
    alto: { default: 0.6 },
    titulo: { default: '' },
    subtitulo: { default: '' },
    texto: { default: '' },
    fondo: { default: '#10302F' },
    acento: { default: '#F6B3C2' },
    colorTitulo: { default: '#FFFFFF' },
    colorTexto: { default: '#E3F1EE' },
    tamTitulo: { default: 62 },
    tamTexto: { default: 42 },
    alinear: { default: 'left', oneOf: ['left', 'center'] }
  },

  update(anterior) {
    const d = this.data;
    if (!this.lienzo || anterior.ancho !== d.ancho || anterior.alto !== d.alto) {
      this.lienzo = planoCanvas(this.el, d.ancho, d.alto);
    }
    const { canvas, ctx, textura, escala } = this.lienzo;
    const W = canvas.width, H = canvas.height;
    const pad = 56 * escala;
    ctx.clearRect(0, 0, W, H);

    if (d.fondo !== 'transparente') {
      ctx.fillStyle = d.fondo;
      ctx.globalAlpha = 0.94;
      rectRedondeado(ctx, 0, 0, W, H, 36 * escala);
      ctx.fill();
      ctx.globalAlpha = 1;
      ctx.fillStyle = d.acento;
      rectRedondeado(ctx, 0, 0, 14 * escala, H, 7 * escala);
      ctx.fill();
    }

    const centrado = d.alinear === 'center';
    ctx.textAlign = centrado ? 'center' : 'left';
    ctx.textBaseline = 'top';
    const x = centrado ? W / 2 : pad + 10 * escala;
    const anchoUtil = W - 2 * pad - (centrado ? 0 : 10 * escala);
    let y = d.fondo === 'transparente' ? (H - d.tamTitulo * escala) / 2 : pad * 0.8;

    if (d.titulo) {
      ctx.fillStyle = d.colorTitulo;
      ctx.font = `700 ${d.tamTitulo * escala}px ${FUENTE}`;
      for (const l of partirLineas(ctx, d.titulo, anchoUtil)) {
        ctx.fillText(l, x, y);
        y += d.tamTitulo * escala * 1.15;
      }
    }
    if (d.subtitulo) {
      ctx.fillStyle = d.acento;
      ctx.font = `italic 500 ${d.tamTexto * 0.9 * escala}px ${FUENTE}`;
      ctx.fillText(d.subtitulo, x, y + 2 * escala);
      y += d.tamTexto * escala * 1.35;
    }
    if (d.texto) {
      y += 10 * escala;
      ctx.fillStyle = d.colorTexto;
      ctx.font = `400 ${d.tamTexto * escala}px ${FUENTE}`;
      for (const l of partirLineas(ctx, d.texto, anchoUtil)) {
        ctx.fillText(l, x, y);
        y += d.tamTexto * escala * 1.32;
      }
    }
    textura.needsUpdate = true;
  }
});

/* Botón que se puede apuntar con el rayo; cambia de color al pasar encima. */
AFRAME.registerComponent('boton', {
  schema: {
    texto: { default: 'Botón' },
    ancho: { default: 0.4 },
    alto: { default: 0.12 },
    color: { default: '#F6B3C2' },
    colorTexto: { default: '#10302F' }
  },

  init() {
    this.encima = false;
    this.el.addEventListener('mouseenter', () => { this.encima = true; this.dibujar(); });
    this.el.addEventListener('mouseleave', () => { this.encima = false; this.dibujar(); });
  },

  update() {
    const d = this.data;
    this.lienzo = planoCanvas(this.el, d.ancho, d.alto);
    this.dibujar();
  },

  dibujar() {
    const d = this.data;
    const { canvas, ctx, textura, escala } = this.lienzo;
    const W = canvas.width, H = canvas.height;
    ctx.clearRect(0, 0, W, H);
    ctx.fillStyle = this.encima ? '#FFFFFF' : d.color;
    rectRedondeado(ctx, 4, 4, W - 8, H - 8, H / 2 - 4);
    ctx.fill();
    ctx.lineWidth = 6 * escala;
    ctx.strokeStyle = this.encima ? d.color : 'rgba(16,48,47,0.35)';
    ctx.stroke();
    ctx.fillStyle = d.colorTexto;
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    ctx.font = `700 ${H * 0.42}px ${FUENTE}`;
    ctx.fillText(d.texto, W / 2, H / 2 + 2);
    textura.needsUpdate = true;
  }
});

/* Vibración breve del control al seleccionar algo con el gatillo. */
AFRAME.registerComponent('vibrar', {
  init() {
    this.el.addEventListener('triggerdown', () => {
      const rc = this.el.components.raycaster;
      if (!rc || rc.intersectedEls.length === 0) return;
      try {
        const tc = this.el.components['tracked-controls'];
        const gamepad = tc && tc.controller && tc.controller.gamepad;
        const act = gamepad && gamepad.hapticActuators && gamepad.hapticActuators[0];
        if (act) act.pulse(0.35, 50);
      } catch (e) { /* no todos los navegadores exponen vibración */ }
    });
  }
});


/* Crea un elemento A-Frame con atributos y lo agrega al padre. */
function crearEl(padre, tag, attrs) {
  const e = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs)) e.setAttribute(k, v);
  padre.appendChild(e);
  return e;
}

/* La sala: piso de duela, muros de aplanado con cenefa de talavera, vigas de madera,
 * ventana a Xochimilco, cuadros informativos y plantas. Todo con texturas repetibles. */
AFRAME.registerComponent('sala', {
  schema: {
    ancho: { default: 10 },
    fondo: { default: 10 },
    alto: { default: 4 },
    zFrente: { default: 3 }
  },

  init() {
    const { ancho: W, fondo: D, alto: H, zFrente: zf } = this.data;
    const el = this.el;
    const zc = zf - D / 2, zAtras = zf - D;
    const muro = (w, h) => `src: #t-muro; normalMap: #t-muro-n; repeat: ${w / 2} ${h / 2}; normalTextureRepeat: ${w / 2} ${h / 2}; normalScale: 0.6 0.6; roughness: 0.95`;
    const madera = (u, v) => `src: #t-piso; repeat: ${u} ${v}; color: #C9A27E; roughness: 0.7`;

    // Piso y alfombra bajo las piezas
    crearEl(el, 'a-plane', { width: W, height: D, rotation: '-90 0 0', position: `0 0 ${zc}`,
      material: `src: #t-piso; normalMap: #t-piso-n; repeat: ${W / 2.5} ${D / 2.5}; normalTextureRepeat: ${W / 2.5} ${D / 2.5}; roughness: 0.65` });
    crearEl(el, 'a-plane', { width: 6.2, height: 3.6, rotation: '-90 0 0', position: '0 0.004 -2.1',
      material: 'src: #t-alfombra; normalMap: #t-alfombra-n; repeat: 3 1.8; normalTextureRepeat: 3 1.8; roughness: 1' });

    // Techo con vigas
    crearEl(el, 'a-plane', { width: W, height: D, rotation: '90 0 0', position: `0 ${H} ${zc}`, material: 'color: #F3EEE4; roughness: 1' });
    for (let z = zf - 0.7; z > zAtras; z -= 1.4) {
      crearEl(el, 'a-box', { width: W, height: 0.22, depth: 0.16, position: `0 ${H - 0.11} ${z}`, material: madera(W / 2, 0.2) });
    }

    // Muros con cenefa de talavera (1 m) y moldura
    const paredes = [
      { pos: `0 ${H / 2} ${zAtras}`, rot: '0 0 0', largo: W },
      { pos: `0 ${H / 2} ${zf}`, rot: '0 180 0', largo: W },
      { pos: `${-W / 2} ${H / 2} ${zc}`, rot: '0 90 0', largo: D },
      { pos: `${W / 2} ${H / 2} ${zc}`, rot: '0 -90 0', largo: D }
    ];
    for (const p of paredes) {
      const pared = crearEl(el, 'a-entity', { position: p.pos, rotation: p.rot });
      crearEl(pared, 'a-plane', { width: p.largo, height: H, material: muro(p.largo, H) });
      crearEl(pared, 'a-plane', { width: p.largo, height: 1.0, position: `0 ${0.5 - H / 2} 0.01`,
        material: `src: #t-talavera; repeat: ${p.largo / 0.5} 2; roughness: 0.35` });
      crearEl(pared, 'a-box', { width: p.largo, height: 0.06, depth: 0.05, position: `0 ${1.03 - H / 2} 0.025`, material: 'color: #1F4E8C; roughness: 0.5' });
      crearEl(pared, 'a-box', { width: p.largo, height: 0.12, depth: 0.04, position: `0 ${0.06 - H / 2} 0.02`, material: madera(p.largo / 2, 0.1) });
    }

    // Ventana a los canales de Xochimilco (foto) con marco y parteluces de madera
    const ventana = crearEl(el, 'a-entity', { position: `0 2.3 ${zAtras + 0.02}` });
    const vw = 4.45, vh = 2.5;
    crearEl(ventana, 'a-image', { src: '#t-ventana', width: vw, height: vh, material: 'shader: flat' });
    const marco = 'color: #6B4A33; roughness: 0.6';
    crearEl(ventana, 'a-box', { width: vw + 0.24, height: 0.12, depth: 0.12, position: `0 ${vh / 2 + 0.06} 0.04`, material: marco });
    crearEl(ventana, 'a-box', { width: vw + 0.4, height: 0.1, depth: 0.22, position: `0 ${-vh / 2 - 0.05} 0.09`, material: marco });
    for (const s of [-1, 1]) {
      crearEl(ventana, 'a-box', { width: 0.12, height: vh + 0.12, depth: 0.12, position: `${s * (vw / 2 + 0.06)} 0 0.04`, material: marco });
    }
    crearEl(ventana, 'a-box', { width: 0.05, height: vh, depth: 0.05, position: '0 0 0.02', material: marco });
    crearEl(ventana, 'a-box', { width: vw, height: 0.05, depth: 0.05, position: `0 ${vh / 6} 0.02`, material: marco });
    crearEl(el, 'a-entity', { position: `0 3.8 ${zAtras + 0.03}`,
      panel: 'ancho: 4.6; alto: 0.3; titulo: MICROMUSEO DEL AJOLOTE; fondo: transparente; colorTitulo: #1F4E8C; tamTitulo: 200; alinear: center' });

    // Cuadros informativos en los muros laterales
    crearEl(el, 'a-entity', { position: `${-W / 2 + 0.03} 2.25 -2.6`, rotation: '0 90 0',
      panel: 'ancho: 1.7; alto: 0.95; titulo: Axolotl; subtitulo: «monstruo de agua» en náhuatl; tamTitulo: 90; tamTexto: 48; acento: #F6B3C2; texto: Endémico del Valle de México; hoy sobrevive en Xochimilco. Vive de 10 a 15 años y mide hasta 30 cm.' });
    crearEl(el, 'a-entity', { position: `${W / 2 - 0.03} 2.25 -2.6`, rotation: '0 -90 0',
      panel: 'ancho: 1.7; alto: 0.95; titulo: En peligro crítico; subtitulo: Lista Roja de la UICN; tamTitulo: 80; tamTexto: 48; acento: #F2C14E; texto: En 1998 había unos 6000 por km²; en 2014, menos de 36. Cuidar el agua es la clave.' });

    // Plantas en macetas de barro
    for (const [x, z, s] of [[-4.2, -5.2, 1.2], [4.2, -5.2, 1.2], [-2.9, -5.5, 0.9], [2.9, -5.5, 0.9], [-4.3, 1.9, 1.1], [4.3, 1.9, 1.1], [-4.3, -1.0, 0.8], [4.3, -1.0, 0.8]]) {
      crearEl(el, 'a-entity', { planta: '', position: `${x} 0 ${z}`, scale: `${s} ${s} ${s}`, rotation: `0 ${(x * 37 + z * 11) % 360} 0` });
    }
  }
});

/* Planta de interior en maceta de barro (geometría sencilla para VR móvil). */
AFRAME.registerComponent('planta', {
  init() {
    const el = this.el;
    crearEl(el, 'a-cylinder', { radius: 0.22, 'radius-bottom': 0.16, height: 0.42, position: '0 0.21 0', 'segments-radial': 16, material: 'color: #B5562E; roughness: 0.9' });
    crearEl(el, 'a-torus', { radius: 0.215, 'radius-tubular': 0.025, rotation: '90 0 0', position: '0 0.42 0', 'segments-radial': 6, 'segments-tubular': 24, material: 'color: #A04A27; roughness: 0.9' });
    crearEl(el, 'a-cylinder', { radius: 0.2, height: 0.02, position: '0 0.4 0', material: 'color: #3B2A1E; roughness: 1' });
    const hojas = ['#2E7D32', '#388E3C', '#43A047', '#2F6B2F'];
    for (let i = 0; i < 9; i++) {
      const ang = i * 40, incl = 18 + (i % 3) * 14, largo = 0.55 + (i % 4) * 0.12;
      const h = crearEl(el, 'a-entity', { position: '0 0.42 0', rotation: `0 ${ang} ${incl}` });
      crearEl(h, 'a-sphere', { radius: 0.5, position: `0 ${largo / 2} 0`, scale: `0.11 ${largo} 0.03`, 'segments-width': 8, 'segments-height': 6,
        material: `color: ${hojas[i % 4]}; roughness: 0.7; side: double` });
    }
  }
});

/* Una pieza del museo: pedestal de mármol, aro indicador, placa, modelo con sonido espacial.
 * Al activarse, el modelo vuela en arco al escenario central, se agranda y gira lento. */
AFRAME.registerComponent('pieza', {
  schema: {
    id: { type: 'string' },
    modelo: { type: 'string' },
    sonido: { type: 'string' },
    escala: { default: 0.5 },
    escalaCentro: { default: 1.5 },
    giro: { default: 0 },
    color: { default: '#F6B3C2' },
    numero: { default: 1 }
  },

  init() {
    const d = this.data;
    const el = this.el;
    this.visitada = false;
    this.encima = false;
    this.enCentro = false;
    this.vuelo = null;

    // Pedestal de mármol con base y aro luminoso
    crearEl(el, 'a-cylinder', { radius: 0.3, height: 0.86, position: '0 0.47 0', 'segments-radial': 32, 'open-ended': true,
      material: 'src: #t-marmol; normalMap: #t-marmol-n; repeat: 2 1; normalTextureRepeat: 2 1; roughness: 0.3; metalness: 0.05' });
    crearEl(el, 'a-cylinder', { radius: 0.36, height: 0.04, position: '0 0.02 0', 'segments-radial': 32, material: 'color: #2B2D42; roughness: 0.5; metalness: 0.3' });
    crearEl(el, 'a-cylinder', { radius: 0.34, height: 0.04, position: '0 0.88 0', 'segments-radial': 32, material: 'color: #2B2D42; roughness: 0.5; metalness: 0.3' });
    this.aro = crearEl(el, 'a-torus', {
      radius: 0.34, 'radius-tubular': 0.012, position: '0 0.9 0', rotation: '90 0 0',
      'segments-tubular': 48, material: 'color: #9AA5A8; emissive: #000000; roughness: 0.4'
    });
    crearEl(el, 'a-plane', { width: 0.62, height: 0.62, rotation: '-90 0 0', position: '0 0.902 0',
      material: 'src: #t-sombra; transparent: true; depthWrite: false; shader: flat; color: #000' });
    this.placa = crearEl(el, 'a-entity', { position: '0 0.62 0.305' });

    // Modelo: un contenedor que vuela (posición y escala) y otro interior que gira
    this.modelo = crearEl(el, 'a-entity', {
      position: '0 0.9 0', scale: `${d.escala} ${d.escala} ${d.escala}`,
      sound: `src: ${d.sonido}; positional: true; refDistance: 1.2; rolloffFactor: 1.2; volume: 1`
    });
    this.giro = crearEl(this.modelo, 'a-entity', { rotation: `0 ${d.giro} 0`, 'gltf-model': d.modelo });

    // Zona de selección amplia e invisible sobre el pedestal
    this.zona = crearEl(el, 'a-cylinder', {
      radius: 0.42, height: 1.6, position: '0 0.85 0',
      material: 'transparent: true; opacity: 0; depthWrite: false'
    });
    this.zona.addEventListener('mouseenter', () => { this.encima = true; this.pintarAro(); });
    this.zona.addEventListener('mouseleave', () => { this.encima = false; this.pintarAro(); });
    this.zona.addEventListener('click', () => el.emit('pieza-seleccionada', { id: d.id }));

    this.reposo = { pos: new THREE.Vector3(0, 0.9, 0), escala: d.escala, yaw: THREE.MathUtils.degToRad(d.giro) };
  },

  configurar(info) {
    this.info = info;
    this.pintarPlaca();
  },

  pintarPlaca() {
    this.placa.setAttribute('panel', {
      ancho: 0.52, alto: 0.1, titulo: `${this.visitada ? '✓' : this.data.numero} · ${this.info.titulo}`,
      tamTitulo: 40, alinear: 'center', acento: this.data.color, fondo: this.visitada ? '#2E7D7A' : '#10302F'
    });
  },

  pintarAro() {
    const d = this.data;
    let color = '#9AA5A8', emisivo = '#000000';
    if (this.visitada) { color = d.color; emisivo = d.color; }
    if (this.encima) { color = '#FFFFFF'; emisivo = d.color; }
    this.aro.setAttribute('material', { color, emissive: emisivo, emissiveIntensity: this.encima ? 0.9 : 0.5 });
  },

  seleccionable(si) {
    this.zona.classList.toggle('clickable', si);
    if (!si) { this.encima = false; this.pintarAro(); }
  },

  /* Vuela al punto `destinoMundo` (Vector3 en coordenadas del mundo), mirando hacia la persona. */
  volarAlCentro(destinoMundo) {
    this.visitada = true;
    this.pintarAro();
    this.pintarPlaca();
    this.enCentro = true;
    const destino = this.el.object3D.worldToLocal(destinoMundo.clone());
    // la raíz de la pieza está girada hacia la persona; se compensa para que el modelo mire al frente (+Z)
    const yawRaiz = this.el.object3D.rotation.y;
    this.iniciarVuelo(destino, this.data.escala * this.data.escalaCentro, -yawRaiz + this.reposo.yaw * 0.3, 1.3);
    const sonido = this.modelo.components.sound;
    if (sonido) { sonido.stopSound(); sonido.playSound(); }
  },

  regresar(inmediato = false) {
    if (!this.enCentro && !this.vuelo) return;
    this.enCentro = false;
    this.iniciarVuelo(this.reposo.pos, this.reposo.escala, this.reposo.yaw, inmediato ? 0.001 : 1.0);
  },

  iniciarVuelo(pos, escala, yaw, dur) {
    const o = this.modelo.object3D, g = this.giro.object3D;
    // el giro acumulado se normaliza para que el regreso tome el camino corto
    const actual = Math.atan2(Math.sin(g.rotation.y), Math.cos(g.rotation.y));
    this.vuelo = {
      t: 0, dur,
      p0: o.position.clone(), p1: pos.clone(),
      s0: o.scale.x, s1: escala,
      y0: actual, y1: actual + Math.atan2(Math.sin(yaw - actual), Math.cos(yaw - actual))
    };
  },

  restablecer() {
    this.visitada = false;
    this.regresar(true);
    this.pintarAro();
    this.pintarPlaca();
  },

  tick(_, dtMs) {
    const dt = Math.min(dtMs / 1000, 0.1);
    const o = this.modelo.object3D, g = this.giro.object3D;
    if (this.vuelo) {
      const v = this.vuelo;
      v.t = Math.min(1, v.t + dt / v.dur);
      const k = v.t < 0.5 ? 4 * v.t ** 3 : 1 - (-2 * v.t + 2) ** 3 / 2; // suave al salir y al llegar
      o.position.lerpVectors(v.p0, v.p1, k);
      o.position.y += Math.sin(Math.PI * k) * 0.35; // arco
      o.scale.setScalar(v.s0 + (v.s1 - v.s0) * k);
      g.rotation.y = v.y0 + (v.y1 - v.y0) * k;
      if (v.t >= 1) this.vuelo = null;
    } else if (this.enCentro) {
      g.rotation.y += dt * (2 * Math.PI / 16); // una vuelta cada 16 s
    }
  }
});
