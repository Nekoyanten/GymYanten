// Mejoras que no son indispensables: sin este archivo las páginas siguen funcionando.

// ── Gráficas: se dibujan con los datos de la tabla que ya está en la página ──
const SVG = 'http://www.w3.org/2000/svg';
const numero = new Intl.NumberFormat('es-CO', { maximumFractionDigits: 1 });

function pieza(padre, nombre, atributos, texto) {
    const nueva = document.createElementNS(SVG, nombre);
    for (const [clave, valor] of Object.entries(atributos)) nueva.setAttribute(clave, valor);
    if (texto) nueva.textContent = texto;
    padre.append(nueva);
    return nueva;
}

// Divisiones redondas para el eje: 0, 50, 100…
function divisiones(minimo, maximo) {
    const bruto = (maximo - minimo || maximo || 1) / 4;
    const base = 10 ** Math.floor(Math.log10(bruto));
    const paso = [1, 2, 2.5, 5, 10].map(n => n * base).find(n => n >= bruto);
    const lista = [];
    for (let i = Math.floor(minimo / paso); i <= Math.ceil(maximo / paso - 1e-9); i++) lista.push(+(i * paso).toFixed(6));
    return lista;
}

function dibujar(figura) {
    const puntos = [...figura.querySelectorAll('tr[data-valor]')].map(fila => ({ valor: +fila.dataset.valor, fecha: Date.parse(fila.dataset.fecha), eje: fila.cells[0].textContent, detalle: fila.cells[1].textContent }));
    const linea = figura.dataset.forma === 'linea';
    const unidad = figura.dataset.unidad;
    const valores = puntos.map(p => p.valor);
    const ancho = figura.clientWidth, alto = 240, abajo = alto - 28, arriba = 28;
    if (!ancho) return;

    figura.querySelector('svg')?.remove();
    figura.querySelector('output')?.remove();
    const svg = document.createElementNS(SVG, 'svg');
    svg.setAttribute('height', alto);
    svg.setAttribute('viewBox', `0 0 ${ancho} ${alto}`);
    svg.setAttribute('role', 'img');
    svg.setAttribute('aria-label', `Gráfica de ${figura.dataset.titulo}. Los datos están en la tabla que sigue.`);
    figura.prepend(svg);

    // Las barras parten de cero; la línea se acerca a los datos para que se note el cambio
    const marcas = divisiones(linea ? Math.min(...valores) : 0, Math.max(...valores));
    const [piso, techo] = [marcas[0], marcas.at(-1) === marcas[0] ? marcas[0] + 1 : marcas.at(-1)];
    const izquierda = Math.max(...marcas.map(m => numero.format(m).length)) * 7 + 12;
    const paso = (ancho - izquierda) / puntos.length;
    // En la línea cada punto va según su fecha, así las pausas se notan
    const [inicio, fin] = [puntos[0].fecha, puntos.at(-1).fecha];
    const x = i => linea && fin > inicio ? izquierda + 12 + (puntos[i].fecha - inicio) / (fin - inicio) * (ancho - izquierda - 24) : izquierda + paso * (i + .5);
    const y = v => abajo - (v - piso) / (techo - piso) * (abajo - arriba);

    for (const m of marcas) {
        pieza(svg, 'line', { class: 'guia', x1: izquierda, x2: ancho, y1: y(m), y2: y(m) });
        pieza(svg, 'text', { x: izquierda - 8, y: y(m) + 4, 'text-anchor': 'end' }, numero.format(m));
    }
    let libre = Infinity; // de derecha a izquierda, solo las fechas que caben
    for (let i = puntos.length - 1; i >= 0; i--) {
        if (x(i) > libre) continue;
        pieza(svg, 'text', { x: Math.min(x(i), ancho - 20), y: alto - 6, 'text-anchor': 'middle' }, puntos[i].eje);
        libre = x(i) - 60;
    }

    const cursor = pieza(svg, 'line', { class: 'cursor', y1: arriba, y2: abajo, visibility: 'hidden' });
    let barras = [];
    if (linea) {
        pieza(svg, 'polyline', { class: 'trazo', points: puntos.map((p, i) => `${x(i)},${y(p.valor)}`).join(' ') });
    } else {
        const grosor = Math.min(28, Math.max(1, paso - 2));
        barras = puntos.map((p, i) => {
            const altura = abajo - y(p.valor), radio = Math.min(4, altura, grosor / 2);
            return pieza(svg, 'path', { class: 'barra-dato', d: `M${x(i) - grosor / 2} ${abajo}v${radio - altura}q0 ${-radio} ${radio} ${-radio}h${grosor - 2 * radio}q${radio} 0 ${radio} ${radio}v${altura - radio}z` });
        });
    }
    const punto = pieza(svg, 'circle', { class: 'punto', r: 5, visibility: linea ? 'visible' : 'hidden' });
    const ultimo = puntos.length - 1;
    const alFinal = () => { punto.setAttribute('cx', x(ultimo)); punto.setAttribute('cy', y(valores[ultimo])); };
    alFinal();
    // Por encima de los puntos vecinos, para no taparlos
    const techoCerca = Math.min(...valores.filter((_, i) => x(i) > x(ultimo) - 75).map(y));
    pieza(svg, 'text', { class: 'ultimo', x: Math.min(x(ultimo) + 8, ancho), y: Math.max(14, techoCerca - 12), 'text-anchor': 'end' }, `${numero.format(valores[ultimo])} ${unidad}`.trim());

    const globo = document.createElement('output');
    globo.hidden = true;
    figura.append(globo);
    const mostrar = evento => {
        const aqui = evento.clientX - svg.getBoundingClientRect().left;
        const i = puntos.reduce((cerca, _, j) => Math.abs(x(j) - aqui) < Math.abs(x(cerca) - aqui) ? j : cerca, 0);
        globo.textContent = puntos[i].detalle + (linea ? ` → ${numero.format(valores[i])} ${unidad}` : '');
        globo.hidden = false;
        const lugar = Math.max(0, Math.min(x(i) - globo.offsetWidth / 2, ancho - globo.offsetWidth));
        globo.style.transform = `translate(${lugar}px, ${Math.max(0, y(valores[i]) - globo.offsetHeight - 14)}px)`;
        barras.forEach((b, j) => b.classList.toggle('otra', j !== i));
        if (linea) {
            cursor.setAttribute('x1', x(i)); cursor.setAttribute('x2', x(i)); cursor.setAttribute('visibility', 'visible');
            punto.setAttribute('cx', x(i)); punto.setAttribute('cy', y(valores[i]));
        }
    };
    const ocultar = () => {
        globo.hidden = true;
        cursor.setAttribute('visibility', 'hidden');
        barras.forEach(b => b.classList.remove('otra'));
        alFinal();
    };
    svg.addEventListener('pointermove', mostrar);
    svg.addEventListener('pointerdown', mostrar);
    svg.addEventListener('pointerleave', ocultar);
}

for (const figura of document.querySelectorAll('.grafica')) {
    figura.querySelector('details').open = false;
    let anterior = 0;
    new ResizeObserver(() => {
        if (figura.clientWidth !== anterior) {
            anterior = figura.clientWidth;
            dibujar(figura);
        }
    }).observe(figura);
}

// ── Formularios ──
document.addEventListener('submit', evento => {
    const pregunta = evento.submitter?.dataset.confirmar;
    if (pregunta && !confirm(pregunta)) evento.preventDefault();
});

for (const lista of document.querySelectorAll('[data-enviar]')) {
    lista.form.querySelector('button').hidden = true;
    lista.addEventListener('change', () => lista.form.submit());
}

// Al cambiar un número se entiende que el ejercicio se hizo
for (const ejercicio of document.querySelectorAll('.sesion li')) {
    ejercicio.addEventListener('input', evento => {
        if (evento.target.type === 'number') ejercicio.querySelector('.hecho input').checked = true;
    });
}

const agregar = document.querySelector('[data-agregar]');
if (agregar) {
    const lista = document.querySelector('.renglones');
    const revisar = () => { agregar.hidden = lista.children.length >= 20; };
    revisar();
    agregar.addEventListener('click', () => {
        const i = lista.children.length;
        const nuevo = lista.lastElementChild.cloneNode(true);
        for (const campo of nuevo.querySelectorAll('select, input')) {
            campo.name = campo.name.replace(/\[\d+\]/, `[${i}]`);
            campo.id = campo.id[0] + i;
            campo.previousElementSibling.htmlFor = campo.id;
        }
        nuevo.querySelector('select').value = '';
        lista.append(nuevo);
        nuevo.querySelector('select').focus();
        revisar();
    });
}
