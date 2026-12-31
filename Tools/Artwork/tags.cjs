// Regenerate the three printable targets and the matching Unity textures from one source.
// PICO's V1 image tracking backend accepts up to 640 pixels per side.
const { Resvg } = require('@resvg/resvg-js');
const fs = require('node:fs');
const out = 'Assets/Orbit/Resources/Tags';
fs.mkdirSync(out, { recursive: true });
const dark = '#151e38', paper = '#fffbee';
const scenes = {
    A: {
        color: '#ffac48', seed: 3197,
        letter: 'M49 103L69 48H85L106 103H91L87 91H67L63 103ZM71 79H83L77 61Z',
        art: `<circle cx="187" cy="147" r="95" fill="#ffac48"/>
        <path d="M92 187Q124 178 140 194L217 194Q235 153 276 173Q296 140 325 159Q364 126 411 190H562V309H32V224L119 224Z" fill="#ed6043"/>
        <path fill="#fffbee" d="M40 172L109 172L146 165L180 164L208 172H272L304 178H40ZM380 116L419 111L469 114L503 106H552V120H388Z"/>
        <path d="M0 316L125 226L174 244L337 62L393 125L430 118L600 286V600H0Z" fill="#fffbee"/>
        <path d="M0 354L126 241L100 300L195 252L337 82L282 203L321 187L260 285L369 209L332 176L352 157L340 110L388 164L414 140L540 280L503 212L600 293V600H0Z" fill="#405481"/>
        <path d="M0 424L197 302L338 337L468 265L600 305V600H0Z" fill="#192540"/>
        <path d="M364 338L257 385L389 394L151 442L345 458L90 600H297L473 447L257 440L467 394L335 380Z" fill="#ffc969"/>
        <path fill="#fffbee" d="M83 379L121 366L147 374L196 341L180 365L116 388ZM385 523L427 493L452 501L500 468L529 472L450 515L419 514Z"/>
        ${[[-4,402,1.3],[57,411,.72],[103,423,.4],[453,349,.6],[515,351,1.13],[563,336,1.6],[376,546,.6]].map(([x,y,s])=>`<path transform="translate(${x} ${y}) scale(${s})" d="M0 0L-25 46H-14L-41 89H-22L-51 136H-5V156H7V136H50L22 89H42L15 46H26Z" fill="#5186a5"/>`).join('')}`
    },
    O: {
        color: '#bc9fff', seed: 8951,
        letter: 'M77 46A29 29 0 1 1 76.9 46ZM77 59A16 16 0 1 0 77.1 59Z',
        art: `<g transform="rotate(-27 304 303)">
        <ellipse cx="303" cy="310" rx="291" ry="81" fill="none" stroke="#fffbee" stroke-width="16"/>
        <circle cx="306" cy="291" r="157" fill="#a38bfc"/>
        <path d="M157 242Q283 290 449 226Q433 188 384 156Q305 199 188 187Z" fill="#f3b4cf"/>
        <path d="M194 181Q288 214 411 176M151 258Q329 327 459 256" stroke="#fffbee" stroke-width="11" fill="none"/>
        <path d="M150 306Q278 382 461 306A156 156 0 0 1 150 306" fill="#5941b9"/>
        <path d="M18 311C18 418 593 418 593 311" stroke="#fffbee" fill="none" stroke-width="20"/>
        <path d="M50 352Q248 476 574 354" stroke="#e986a2" fill="none" stroke-width="7"/>
        </g><circle cx="452" cy="486" r="47" fill="#ffc558"/><path d="M448 437A46 46 0 0 1 424 520Q457 557 499 502Q518 449 448 437Z" fill="#d4575b"/>
        <circle cx="237" cy="93" r="23" fill="#fffbee"/><circle cx="249" cy="88" r="20" fill="#6476ab"/>
        <path d="M57 216L131 163L99 229L101 263L91 264L77 231L46 224Z" fill="#8ad6ec"/><path d="M63 238L30 272L70 255Z" fill="#f7834f"/>`
    },
    B: {
        color: '#66dbc8', seed: 6227,
        letter: 'M55 47H82C109 47 108 69 98 75C115 87 101 104 85 104H55ZM69 58V70H81C93 70 93 58 81 58ZM69 82V93H85C96 93 96 82 85 82Z',
        art: `<circle cx="425" cy="198" r="115" fill="#ffb751"/>
        <path d="M270 253L325 239L382 251L419 237L469 248L580 238V330H267Z" fill="#fffbee"/>
        <path d="M284 46V308H99Q240 175 284 46Z" fill="#6bdacc"/><path d="M297 108V304H415Q330 243 297 108Z" fill="#fffbee"/>
        <path d="M160 264L277 197V231L150 286ZM241 157L278 125V149Z" fill="#267895"/>
        <path d="M300 37L359 61L300 79ZM78 316L447 317L384 378H144Z" fill="#f96545"/>
        <path d="M0 353Q105 311 209 364T410 339T600 320V600H0Z" fill="#1387a9"/>
        <path d="M0 392Q125 359 244 403T456 378T600 327V426Q444 531 340 471T126 476T0 505Z" fill="#76e3cc"/>
        <path d="M0 486Q187 389 317 488T600 422V600H0Z" fill="#142544"/>
        <g fill="none" stroke="#fffbee" stroke-width="10"><path d="M18 430Q125 393 212 429M423 426L478 410L504 387M48 526L143 500L196 517M282 390L321 404L387 372M425 530L500 504"/></g>
        <path d="M432 145L470 163L503 128L474 182ZM312 112L344 119L362 102L350 133Z" fill="#162445"/>`
    }
};

for (const [letter, scene] of Object.entries(scenes)) {
    let v = scene.seed;
    const random = () => (v = (v * 16807) % 2147483647) / 2147483647;
    // Asymmetrical landmarks around the illustration help distinguish rotations.
    let stars = '';
    for (let i=0; i<128; ++i) {
        const x = Math.round(32 + random() * 536), y = Math.round(30 + random() * 540);
        if (x < 140 && y < 140) continue;
        const r = Math.round(3 + random() * 8);
        const color = i%4 === 0 ? scene.color : paper;
        stars += i%5 === 0
            ? `<path d="M${x} ${y-r}l${r} ${r} -${r} ${r} -${r} -${r}Z" fill="${color}"/>`
            : `<circle cx="${x}" cy="${y}" r="${r*.64}" fill="${color}"/>`;
    }
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="600" height="600" viewBox="0 0 600 600">
    <rect width="600" height="600" fill="${dark}"/>${stars}${scene.art}
    <rect x="22" y="22" width="108" height="108" rx="24" fill="${paper}"/>
    <path d="${scene.letter}" fill-rule="evenodd" fill="${dark}"/>
    <rect x="6" y="6" width="588" height="588" fill="none" stroke="${dark}" stroke-width="12"/>
    </svg>`;
    fs.writeFileSync(out + '/Orbit-' + letter + '.png', new Resvg(svg).render().asPng());
}
