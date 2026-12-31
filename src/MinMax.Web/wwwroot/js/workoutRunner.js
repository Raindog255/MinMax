// MinMax phone runner helpers (Android Chrome first).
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

  // A phone held in the hand while logging is often close to level, so only treat it as put down
  // once it has stayed flat, untouched, for a moment.
  const FLAT_DWELL_MS = 2500;
  let isFlat = false;
  let flatReported = false;
  let flatTimer = 0;
  let lastTouch = 0;

  function reportFlat(flat) {
    if (flat === flatReported) {
      return;
    }
    flatReported = flat;
    if (flatCallback) {
      flatCallback.invokeMethodAsync("OnFlatChanged", flat);
    }
  }

  // Runs on a timer because browsers stop sending motion events while a phone lies perfectly still.
  function waitForRest() {
    clearTimeout(flatTimer);
    flatTimer = setTimeout(() => {
      if (!isFlat) {
        return;
      }
      if (Date.now() - lastTouch < FLAT_DWELL_MS) {
        waitForRest();
      } else {
        reportFlat(true);
      }
    }, FLAT_DWELL_MS);
  }

  async function startFlatDetection(dotNetRef) {
    stopFlatDetection();
    flatCallback = dotNetRef;

    orientationHandler = (event) => {
      if (event.beta === null && event.gamma === null) {
        return;
      }
      const flat = isFlatFromAngles(event.beta, event.gamma);
      if (flat && !isFlat) {
        waitForRest();
      }
      isFlat = flat;
      if (!flat) {
        reportFlat(false);
      }
    };

    window.addEventListener("deviceorientation", orientationHandler, true);

    // Browsers only show the motion prompt right after a tap. Opening a workout usually follows one;
    // after a refresh it doesn't, so ask again on the next tap.
    if (await askForMotion() !== "granted" && orientationHandler) {
      document.addEventListener("click", askForMotion, { capture: true, once: true });
    }
    return { ok: true };
  }

  async function askForMotion() {
    if (typeof DeviceOrientationEvent === "undefined"
        || typeof DeviceOrientationEvent.requestPermission !== "function") {
      return "granted";
    }
    try {
      return await DeviceOrientationEvent.requestPermission();
    } catch {
      return "prompt";
    }
  }

  function stopFlatDetection() {
    document.removeEventListener("click", askForMotion, { capture: true });
    if (orientationHandler) {
      window.removeEventListener("deviceorientation", orientationHandler, true);
      orientationHandler = null;
    }
    clearTimeout(flatTimer);
    flatCallback = null;
    isFlat = false;
    flatReported = false;
  }

  // Lets the phone blank again after it was woken by a tap while still lying flat.
  function resetFlat() {
    flatReported = false;
    if (isFlat) {
      waitForRest();
    }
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

  function audio() {
    const AudioContextCtor = window.AudioContext || window.webkitAudioContext;
    if (!AudioContextCtor) {
      return null;
    }
    audioCtx = audioCtx || new AudioContextCtor();
    if (audioCtx.state === "suspended") {
      audioCtx.resume();
    }
    return audioCtx;
  }

  // Browsers only allow sound after a touch. Unlock it on any touch during a workout, so the
  // rest-end beep still works after a page refresh.
  document.addEventListener("pointerdown", () => {
    lastTouch = Date.now();
    if (document.documentElement.classList.contains("minmax-workout-active")) {
      try {
        audio();
      } catch {
        // No audio on this device.
      }
    }
  }, true);

  function playBeep() {
    try {
      const ctx = audio();
      if (!ctx) {
        return { ok: false, reason: "unsupported" };
      }
      [[880, 0, 0.16], [880, 0.24, 0.16], [1320, 0.48, 0.4]].forEach(([frequency, offset, length]) => {
        const start = ctx.currentTime + offset;
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();
        osc.type = "triangle";
        osc.frequency.value = frequency;
        gain.gain.setValueAtTime(0.0001, start);
        gain.gain.exponentialRampToValueAtTime(0.7, start + 0.015);
        gain.gain.exponentialRampToValueAtTime(0.0001, start + length);
        osc.connect(gain);
        gain.connect(ctx.destination);
        osc.start(start);
        osc.stop(start + length);
      });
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

  // What this browser, over this connection, can really do. Shown in Settings.
  async function motionState() {
    if (!window.isSecureContext || !("DeviceOrientationEvent" in window) || !matchMedia("(pointer: coarse)").matches) {
      return "none";
    }
    if (typeof DeviceOrientationEvent.requestPermission !== "function") {
      return "granted";
    }
    try {
      return (await navigator.permissions.query({ name: "accelerometer" })).state;
    } catch {
      return "prompt";
    }
  }

  async function capabilities() {
    return {
      secureContext: window.isSecureContext,
      wakeLock: "wakeLock" in navigator,
      vibrate: "vibrate" in navigator && matchMedia("(pointer: coarse)").matches,
      motion: await motionState(),
      fullscreen: !!document.documentElement.requestFullscreen
    };
  }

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
    resetFlat,
    capabilities,
    vibrate,
    playBeep,
    restEndCue,
    setBlankMode,
    persistSessionId,
    loadSessionId,
    setWorkoutActive
  };
})();
