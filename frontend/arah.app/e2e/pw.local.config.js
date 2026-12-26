const base = require('./playwright.config.js');
base.projects[0].use.launchOptions = { args: ['--font-render-hinting=none'], executablePath: '/opt/pw-browsers/chromium-1243/chrome-linux64/chrome' };
module.exports = { ...base, webServer: undefined, reporter: [['list']], use: { ...base.use, baseURL: 'http://127.0.0.1:4173', video: 'off', trace: 'off' } };
