// Starboard settings.
// Copy this file to config.js (same folder as index.html) and change what you need.
// Anything you leave out keeps its default. Address options (?style=, ?size= ...) still win over the look set here.
window.PIT_CONFIG = {
  // Default look: style holo | crt | mfd | glass | industrial | gantry; colour '' (style's own) or cyan, amber, green,
  // red, violet, white, orange, yellow, blue; size s | m | l | xl | xxl
  look: { style: 'holo', colour: '', size: 'm' },

  // Spoken callouts through Windows' default audio output (point it at your headset in Windows sound settings).
  // off: callout groups to silence: shields, hull, missile, fuel, quantum, o2, radiation, armistice, crime, contract, preflight
  // Easier: Edit layout.bat > Voice... sets all of this with a test button, and that wins over this file.
  // persona: standard | deadpanM | deadpanF | computer | testai | smug | pilot | butler
  // pack: a folder under voices\ holding your own recordings (see voices\README.txt); packExt: mp3 | wav | ogg
  // tone: a short attention chime before each callout; gauge: add 'gauge' to off to mute your gauges' callouts
  voice: { on: true, persona: 'standard', lang: 'en-GB', name: '', rate: 1, pitch: 1, volume: 1, tone: true, pack: '', packExt: 'mp3', off: [] },

  lights: {
    // WLED: the controller's address, or a list of them. Each panel state calls one WLED preset by number,
    // so make presets 1-9 in WLED first (for example 4 = slow red pulse, 3 = blue ramp).
    wled: {
      host: '',            // e.g. '192.168.1.60' or ['192.168.1.60', '192.168.1.61']
      presets: { idle: 1, landed: 2, quantum: 3, combat: 4, shields: 5, hit: 6, missile: 7, eva: 8, hazard: 9 }
    },
    // Philips Hue (local v1 API). Make a user once: press the bridge's link button, then POST
    // {"devicetype":"spacesimpit#panel"} to http://<bridge>/api and copy the "username" it returns.
    // states: Hue light-state objects per panel state; leave out to use the defaults.
    hue: { bridge: '', user: '', group: 0 }
  },

  // Auto-dim between these times (24-hour clock) to this brightness (5-100). from: '' turns it off.
  // pit-bridge can also send {"type":"dim","level":30} (e.g. from a key on the A7), and level null hands back to the clock.
  dim: { from: '22:30', to: '07:00', level: 45 },

  // Flight recorder: snapshots per second while live, and how many sessions to keep.
  record: { on: true, hz: 2, keep: 5 },

  // Show the pre-flight checklist when you sit in the pilot seat of a landed ship.
  preflight: { on: true },

  // Alerts: the MASTER WARNING / CAUTION banner across the top, the glowing screen edge, and flashing panels.
  // They show through auto-dim. Each gauge's own amber and red limits are set in the layout editor.
  alerts: { on: true, banner: true, edge: true, flash: true },

  // Layouts made in the editor ("Edit layout.bat" or index.html?edit) are kept in the panel's browser profile.
  // To share or back them up, press Export in the editor and paste the file's contents here, e.g.
  //   layouts: { "v": 2, "sets": [ ... ] }
  // Layouts saved in the editor win over this; Reset activity in the editor goes back to the built-in layout.
  layouts: null
};
