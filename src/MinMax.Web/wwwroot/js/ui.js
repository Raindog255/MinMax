// Small DOM helpers Blazor can't do on its own: dialogs, focus, clipboard, and sheet-style key navigation.
window.minmaxUi = (function () {
  function openDialog(id) {
    const dialog = document.getElementById(id);
    if (dialog && !dialog.open) {
      dialog.showModal();
    }
  }

  function closeDialog(id) {
    const dialog = document.getElementById(id);
    if (dialog && dialog.open) {
      dialog.close();
    }
  }

  function focus(id, scroll) {
    const el = document.getElementById(id);
    if (!el) {
      return;
    }
    el.focus({ preventScroll: true });
    if (el.select) {
      el.select();
    }
    if (scroll) {
      el.scrollIntoView({ block: "nearest" });
    }
  }

  async function copy(text) {
    try {
      await navigator.clipboard.writeText(text);
      return true;
    } catch {
      // The clipboard API needs HTTPS; fall back for plain HTTP on the home network.
      const area = document.createElement("textarea");
      area.value = text;
      area.style.position = "fixed";
      area.style.opacity = "0";
      document.body.appendChild(area);
      area.select();
      const ok = document.execCommand("copy");
      area.remove();
      return ok;
    }
  }

  function load(key) {
    try {
      return localStorage.getItem(key);
    } catch {
      return null;
    }
  }

  function store(key, value) {
    try {
      if (value === null || value === undefined) {
        localStorage.removeItem(key);
      } else {
        localStorage.setItem(key, value);
      }
    } catch {
      // Storage blocked: the value just won't survive a refresh.
    }
  }

  // Selecting the old number on focus means typing replaces it. A click places the cursor after
  // focus, so the click that brought focus here selects again. A frame callback would race typing.
  const selects = (el) => el.matches && el.matches("input[data-select]");
  let entering = null;
  document.addEventListener("pointerdown", (event) => {
    entering = selects(event.target) && document.activeElement !== event.target ? event.target : null;
  });
  document.addEventListener("focusin", (event) => {
    if (selects(event.target)) {
      event.target.select();
    }
  });
  document.addEventListener("click", (event) => {
    if (entering === event.target && entering.selectionStart === entering.selectionEnd) {
      entering.select();
    }
    entering = null;
  });

  // In the designer, Enter and the arrow keys move up and down a column, like a spreadsheet.
  document.addEventListener("keydown", (event) => {
    const cell = event.target;
    if (event.altKey || event.isComposing || !cell.matches || !cell.matches("[data-sheet] input[data-col]")) {
      return;
    }
    const step = event.key === "ArrowDown" || (event.key === "Enter" && !event.shiftKey) ? 1
      : event.key === "ArrowUp" || (event.key === "Enter" && event.shiftKey) ? -1
      : 0;
    if (!step) {
      return;
    }
    event.preventDefault();
    const sheet = cell.closest("[data-sheet]");
    const column = [...sheet.querySelectorAll(`input[data-col="${cell.dataset.col}"]`)];
    const next = column[column.indexOf(cell) + step] || (step > 0 ? sheet.querySelector("[data-add]") : null);
    if (next) {
      next.focus();
    } else {
      cell.blur();
    }
  });

  // Browsers refuse drops unless dragover is cancelled. Rows only move within their own day.
  document.addEventListener("dragstart", (event) => {
    if (event.target.matches && event.target.matches("[data-sheet] [draggable]")) {
      event.dataTransfer.effectAllowed = "move";
      event.dataTransfer.setData("text/plain", "");
    }
  });
  document.addEventListener("dragover", (event) => {
    const sheet = event.target.closest && event.target.closest("[data-sheet]");
    if (sheet && sheet.querySelector(".dragging")) {
      event.preventDefault();
    }
  });
  document.addEventListener("drop", (event) => {
    if (event.target.closest && event.target.closest("[data-sheet]")) {
      event.preventDefault();
    }
  });

  // Keep the highlighted option visible while arrowing through a long list.
  document.addEventListener("keyup", (event) => {
    if (event.target.getAttribute && event.target.getAttribute("role") === "combobox") {
      const active = document.getElementById(event.target.getAttribute("aria-activedescendant") || "");
      if (active) {
        active.scrollIntoView({ block: "nearest" });
      }
    }
  });

  return { openDialog, closeDialog, focus, copy, load, store };
})();
