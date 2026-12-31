// Run from the repository root with @resvg/resvg-js 2.6.2 available to Node.
// Unity uses the committed PNGs. Rebuild only when the original vector artwork changes.
const { Resvg } = require('@resvg/resvg-js');
const fs = require('node:fs');
const path = require('node:path');
for (const file of fs.readdirSync(__dirname).filter(n => n.endsWith('.svg'))) {
    const source = fs.readFileSync(path.join(__dirname, file), 'utf8');
    const renderer = new Resvg(source, { fitTo: { mode: 'zoom', value: 2 } });
    fs.writeFileSync(path.join('Assets/Orbit/Resources/Artwork', file.replace('.svg', '.png')), renderer.render().asPng());
}
