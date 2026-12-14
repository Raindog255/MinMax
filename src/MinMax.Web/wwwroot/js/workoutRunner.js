// MinMax Phase 2 phone runner helpers (Android Chrome first).
// Limits documented in README / runner UI:
// - Screen Wake Lock: Chromium; iOS Safari support is limited/absent depending on version.
// - Fullscreen: requires a user gesture; iOS Safari has partial support and may ignore.
// - Brightness: browsers do NOT expose a real brightness API. "Blank mode" is a full-viewport
//   near-black UI overlay only — it cannot dim the backlight.
// - Device orientation / flat detection: needs secure context; iOS may require permission.

window.minmaxRunner = (function () {
  let wakeLock = null;
  let orientationHandler = null;
  let flatCallback = null;
  let audioCtx = null;

  async function requestWakeLock() {
    try {
      if (!("wakeLock" in navigator)) {
        return { ok: false, reason: "unsupported" };
      }
      wakeLock = await navigator.wakeLock.request("screen");
      wakeLock.addEventListener("release", () => {
        wakeLock = null;
      });
      return { ok: true };
    } catch (err) {
      return { ok: false, reason: String(err && err.message ? err.message : err) };
    }
  }

  async function releaseWakeLock() {
    try {
      if (wakeLock) {
        await wakeLock.release();
        wakeLock = null;
      }
      return { ok: true };
    } catch (err) {
      return { ok: false, reason: String(err && err.message ? err.message : err) };
    }
  }

  async function enterFullscreen(elementId) {
    try {
      const el = elementId ? document.getElementById(elementId) : document.documentElement;
      if (!el) {
        return { ok: false, reason: "element-missing" };
      }
      if (document.fullscreenElement) {
        return { ok: true, already: true };
      }
      if (el.requestFullscreen) {
        await el.requestFullscreen();
        return { ok: true };
      }
      if (el.webkitRequestFullscreen) {
        el.webkitRequestFullscreen();
        return { ok: true, vendor: "webkit" };
      }
      return { ok: false, reason: "unsupported" };
    } catch (err) {
      return { ok: false, reason: String(err && err.message ? err.message : err) };
    }
  }

  async function exitFullscreen() {
    try {
      if (document.fullscreenElement && document.exitFullscreen) {
        await document.exitFullscreen();
      } else if (document.webkitFullscreenElement && document.webkitExitFullscreen) {
        document.webkitExitFullscreen();
      }
      return { ok: true };
    } catch (err) {
      return { ok: false, reason: String(err && err.message ? err.message : err) };
    }
  }

  function isFlatFromAngles(beta, gamma) {
    // beta ~0 when flat face-up; gamma also near 0. Allow a generous tolerance for phone on floor.
    const b = Math.abs(beta ?? 90);
    const g = Math.abs(gamma ?? 90);
    return b < 25 && g < 25;
  }

  async function startFlatDetection(dotNetRef) {
    flatCallback = dotNetRef;
    stopFlatDetection();

    if (typeof DeviceOrientationEvent !== "undefined"
        && typeof DeviceOrientationEvent.requestPermission === "function") {
      try {
        const state = await DeviceOrientationEvent.requestPermission();
        if (state !== "granted") {
          return { ok: false, reason: "permission-denied" };
        }
      } catch (err) {
        return { ok: false, reason: String(err && err.message ? err.message : err) };
      }
    }

    orientationHandler = (event) => {
      const flat = isFlatFromAngles(event.beta, event.gamma);
      if (flatCallback && flatCallback.invokeMethodAsync) {
        flatCallback.invokeMethodAsync("OnFlatChanged", flat);
      }
    };

    window.addEventListener("deviceorientation", orientationHandler, true);

    // Fallback heuristic using screen.orientation when absolute angles unavailable.
    if (screen.orientation) {
      const sync = () => {
        // type "landscape-primary" etc. does not mean flat; only useful as absence of portrait upright.
        // Keep wake lock path separate; flat blank relies on deviceorientation when available.
      };
      screen.orientation.addEventListener("change", sync);
    }

    return { ok: true };
  }

  function stopFlatDetection() {
    if (orientationHandler) {
      window.removeEventListener("deviceorientation", orientationHandler, true);
      orientationHandler = null;
    }
    flatCallback = null;
  }

  function vibrate(pattern) {
    try {
      if (!navigator.vibrate) {
        return { ok: false, reason: "unsupported" };
      }
      navigator.vibrate(pattern || [200, 80, 200]);
      return { ok: true };
    } catch (err) {
      return { ok: false, reason: String(err && err.message ? err.message : err) };
    }
  }

  function playBeep() {
    try {
      const AudioContextCtor = window.AudioContext || window.webkitAudioContext;
      if (!AudioContextCtor) {
        return { ok: false, reason: "unsupported" };
      }
      if (!audioCtx) {
        audioCtx = new AudioContextCtor();
      }
      if (audioCtx.state === "suspended") {
        audioCtx.resume();
      }
      const osc = audioCtx.createOscillator();
      const gain = audioCtx.createGain();
      osc.type = "sine";
      osc.frequency.value = 880;
      gain.gain.value = 0.08;
      osc.connect(gain);
      gain.connect(audioCtx.destination);
      const now = audioCtx.currentTime;
      osc.start(now);
      osc.stop(now + 0.18);
      setTimeout(() => {
        const osc2 = audioCtx.createOscillator();
        const gain2 = audioCtx.createGain();
        osc2.type = "sine";
        osc2.frequency.value = 1175;
        gain2.gain.value = 0.08;
        osc2.connect(gain2);
        gain2.connect(audioCtx.destination);
        const t = audioCtx.currentTime;
        osc2.start(t);
        osc2.stop(t + 0.22);
      }, 200);
      return { ok: true };
    } catch (err) {
      return { ok: false, reason: String(err && err.message ? err.message : err) };
    }
  }

  function restEndCue(mode) {
    const normalized = (mode || "both").toLowerCase();
    const results = {};
    if (normalized === "silent") {
      return { ok: true, mode: normalized };
    }
    if (normalized === "vibrate" || normalized === "both") {
      results.vibrate = vibrate([180, 70, 180, 70, 260]);
    }
    if (normalized === "sound" || normalized === "both") {
      results.sound = playBeep();
    }
    return { ok: true, mode: normalized, results };
  }

  function setBlankMode(enabled) {
    document.documentElement.classList.toggle("minmax-blank", !!enabled);
    document.body.classList.toggle("minmax-blank", !!enabled);
    return { ok: true, brightnessNote: "Browsers cannot set backlight brightness; blank mode is a near-black UI overlay only." };
  }

  function persistSessionId(id) {
    try {
      if (id) {
        localStorage.setItem("minmax.activeSessionId", id);
      } else {
        localStorage.removeItem("minmax.activeSessionId");
      }
      return { ok: true };
    } catch (err) {
      return { ok: false, reason: String(err && err.message ? err.message : err) };
    }
  }

  function loadSessionId() {
    try {
      return localStorage.getItem("minmax.activeSessionId");
    } catch {
      return null;
    }
  }

  document.addEventListener("visibilitychange", async () => {
    if (document.visibilityState === "visible" && wakeLock === null && document.documentElement.classList.contains("minmax-workout-active")) {
      await requestWakeLock();
    }
  });

  function setWorkoutActive(active) {
    document.documentElement.classList.toggle("minmax-workout-active", !!active);
  }

  return {
    requestWakeLock,
    releaseWakeLock,
    enterFullscreen,
    exitFullscreen,
    startFlatDetection,
    stopFlatDetection,
    vibrate,
    playBeep,
    restEndCue,
    setBlankMode,
    persistSessionId,
    loadSessionId,
    setWorkoutActive
  };
})();
