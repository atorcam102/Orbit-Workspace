// Run from the repository root with @resvg/resvg-js 2.6.2.
// The adaptive layers share their geometry with the desktop badge.
const { Resvg } = require('@resvg/resvg-js');
const fs = require('node:fs');
const folder = 'Assets/Orbit/Brand';
fs.mkdirSync(folder, { recursive: true });

const palette = `
<defs>
 <linearGradient id="glass" x2=".28" y2="1">
  <stop stop-color="#293965"/><stop offset="1" stop-color="#0C1022"/>
 </linearGradient>
 <radialGradient id="light" cx=".28" cy=".2" r=".75">
  <stop stop-color="#5a90af" stop-opacity=".5"/><stop offset="1" stop-color="#4846ac" stop-opacity="0"/>
 </radialGradient>
 <linearGradient id="paper" x2=".28" y2="1">
  <stop stop-color="#fff5c3"/><stop offset=".55" stop-color="#FFDD80"/><stop offset="1" stop-color="#ffab49"/>
 </linearGradient>
 <linearGradient id="ring" x2="1" y2=".1">
  <stop stop-color="#53f7d6"/><stop offset=".45" stop-color="#bbfff5"/><stop offset="1" stop-color="#55d5fe"/>
 </linearGradient>
 <linearGradient id="lip" x2=".3" y2="1">
  <stop stop-color="#dfffff" stop-opacity=".48"/><stop offset="1" stop-color="#accfff" stop-opacity=".11"/>
 </linearGradient>
</defs>`;

function backdrop(radius, margin) {
    const rect = `x="${margin}" y="${margin}" width="${1024-2*margin}" height="${1024-2*margin}" rx="${radius}"`;
    return `<rect ${rect} fill="url(#glass)"/><rect ${rect} fill="url(#light)"/>` +
        (radius ? `<rect ${rect} fill="none" stroke="url(#lip)" stroke-width="10"/>` : '');
}
const note = `
<g transform="rotate(-27 512 512)" fill="none">
 <ellipse cx="512" cy="512" rx="418" ry="127" stroke="#52c0ee" stroke-width="40"/>
</g>
<g transform="rotate(-10 512 512)">
 <path d="M358 302H660Q736 302 736 378V614L594 756H358Q282 756 282 680V378Q282 302 358 302Z" fill="#121434" opacity=".58"/>
 <path d="M358 280H660Q736 280 736 356V592L594 734H358Q282 734 282 658V356Q282 280 358 280Z" fill="url(#paper)"/>
 <path d="M585 734V652Q585 584 653 584H736L594 734Z" fill="#f29738"/>
 <path d="M594 734V654Q594 592 656 592H736Z" fill="#fff4c9"/>
 <path d="M370 387H585 M370 468H492" stroke="#774319" stroke-width="36" stroke-linecap="round"/>
</g>
<g transform="rotate(-27 512 512)" fill="none">
 <path d="M94 512C94 682 930 682 930 512" transform="translate(0 11)" stroke="#08132b" opacity=".24" stroke-width="46"/>
 <path d="M94 512C94 682 930 682 930 512" stroke="url(#ring)" stroke-width="42" stroke-linecap="round"/>
</g>
<circle cx="805" cy="292" r="52" fill="#182342"/>
<circle cx="805" cy="292" r="40" fill="#a2fbfd"/>`;

function write(name, layers) {
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024">${palette}${layers}</svg>`;
    fs.writeFileSync(`${folder}/${name}.png`, new Resvg(svg).render().asPng());
}
write('Orbit', backdrop(232, 24) + note);
write('OrbitBackground', backdrop(0, 0));
write('OrbitForeground', `<g transform="translate(512 512) scale(.70) translate(-512 -512)">${note}</g>`);
