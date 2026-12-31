// Android Chrome Add to Home Screen helpers.
window.minmaxPwa = (function () {
  let deferredPrompt = null;
  let changeHandler = null;

  window.addEventListener("beforeinstallprompt", (event) => {
    event.preventDefault();
    deferredPrompt = event;
    notify(true);
  });

  window.addEventListener("appinstalled", () => {
    deferredPrompt = null;
    notify(false);
  });

  function notify(canInstall) {
    if (changeHandler && changeHandler.invokeMethodAsync) {
      changeHandler.invokeMethodAsync("OnInstallAvailabilityChanged", !!canInstall);
    }
  }

  function subscribe(dotNetRef) {
    changeHandler = dotNetRef;
    notify(!!deferredPrompt && !isStandalone());
    return {
      ok: true,
      canInstall: !!deferredPrompt,
      standalone: isStandalone()
    };
  }

  function unsubscribe() {
    changeHandler = null;
  }

  function isStandalone() {
    return window.matchMedia("(display-mode: standalone)").matches
      || window.navigator.standalone === true;
  }

  async function promptInstall() {
    if (!deferredPrompt) {
      return { ok: false, reason: isStandalone() ? "already-installed" : "unavailable" };
    }
    deferredPrompt.prompt();
    const choice = await deferredPrompt.userChoice;
    deferredPrompt = null;
    notify(false);
    return { ok: true, outcome: choice && choice.outcome };
  }

  return {
    subscribe,
    unsubscribe,
    promptInstall,
    isStandalone
  };
})();
