// Image viewer for the documentation site. A click on an image in a page (or
// on a link that wraps an image and points at an image file) opens it on top
// of the page instead of following the link, so nothing is downloaded and the
// reader stays on the page.
//
// The picture can be zoomed and moved, so large diagrams can be read:
// - PC: mouse wheel or trackpad pinch zooms around the pointer, drag moves,
//   double-click toggles between fit and zoomed in, + / - / 0 on the keyboard.
// - Phone: pinch zooms, one finger moves, double-tap toggles.
// - The buttons zoom out, zoom in and fit; Escape, the close button or a click
//   beside the picture closes it.
//
// A raster picture keeps the thumbnail's srcset, and "sizes" follows the zoom,
// so a phone fetches a small file and a larger one is only fetched when needed.
// An image inside a link to a page (not an image file) is left alone, and so
// is any image with the class "cc-no-zoom".
(function () {
  "use strict";

  var IMAGE_FILE = /\.(webp|png|jpe?g|gif|svg|avif)$/i;
  var MIN_SIZE = 48; // smaller pictures (icons, emoji) are not zoomable
  var PAD = 16; // space around the fitted picture, in CSS pixels
  var TOOLBAR = 56; // room kept free for the buttons at the top

  var dialog, stage, img, hint;
  var natW = 0, natH = 0; // the picture's own size
  var fitW = 0, fitH = 0; // its size when it fits the screen (scale 1)
  var fitRatio = 1; // fitW / natW
  var scale = 1, maxScale = 4, tx = 0, ty = 0;
  var pointers = new Map();
  var gesture = null;
  var lastTap = { time: 0, x: 0, y: 0 };

  // ---- Which images open in the viewer ------------------------------------

  function zoomTarget(image) {
    if (!image || image.tagName !== "IMG" || image.classList.contains("cc-no-zoom")) return null;
    if (!image.closest(".md-content") || image.closest(".twemoji, .emojione, .gemoji")) return null;
    var link = image.closest("a[href]");
    if (link && !IMAGE_FILE.test(link.pathname)) return null; // a link to a page
    var box = image.getBoundingClientRect();
    // A lazy image that has not loaded yet has no size, so only loaded ones are measured
    if (image.complete && box.width < MIN_SIZE && box.height < MIN_SIZE) return null;
    return { image: image, href: link ? link.href : image.currentSrc || image.src };
  }

  function markZoomable() {
    document.querySelectorAll(".md-content img").forEach(function (image) {
      if (zoomTarget(image)) image.classList.add("cc-zoomable");
    });
  }

  // ---- The viewer ---------------------------------------------------------

  function button(cls, label, text, action) {
    var b = document.createElement("button");
    b.type = "button";
    b.className = "cc-lightbox__button " + cls;
    b.setAttribute("aria-label", label);
    b.title = label;
    b.textContent = text;
    b.addEventListener("click", function (event) {
      event.stopPropagation();
      action();
    });
    return b;
  }

  function build() {
    dialog = document.createElement("dialog");
    dialog.className = "cc-lightbox";
    dialog.setAttribute("aria-label", "Enlarged image");

    stage = document.createElement("div");
    stage.className = "cc-lightbox__stage";
    img = document.createElement("img");
    img.className = "cc-lightbox__image";
    img.draggable = false;
    img.alt = "";
    stage.appendChild(img);

    var bar = document.createElement("div");
    bar.className = "cc-lightbox__toolbar";
    bar.appendChild(button("cc-lightbox__zoom-out", "Zoom out", "−", function () { zoomBy(1 / 1.5); }));
    bar.appendChild(button("cc-lightbox__zoom-in", "Zoom in", "+", function () { zoomBy(1.5); }));
    bar.appendChild(button("cc-lightbox__fit", "Fit to screen", "⤢", fit));
    bar.appendChild(button("cc-lightbox__close", "Close", "×", close));

    hint = document.createElement("p");
    hint.className = "cc-lightbox__hint";

    dialog.append(stage, bar, hint);
    document.body.appendChild(dialog);

    stage.addEventListener("pointerdown", onPointerDown);
    stage.addEventListener("pointermove", onPointerMove);
    stage.addEventListener("pointerup", onPointerUp);
    stage.addEventListener("pointercancel", onPointerUp);
    stage.addEventListener("wheel", onWheel, { passive: false });
    dialog.addEventListener("keydown", onKey);
    dialog.addEventListener("close", function () {
      document.documentElement.classList.remove("cc-lightbox-open");
      pointers.clear();
      gesture = null;
    });
    window.addEventListener("resize", function () {
      if (dialog.open && natW) layoutFit(true);
    });
  }

  function open(target) {
    if (!dialog) build();
    var thumb = target.image;
    // A new element for each picture: an element that already shows a picture keeps that
    // picture's size for a moment after its source changes, which stretched the next one.
    var fresh = document.createElement("img");
    fresh.className = "cc-lightbox__image";
    fresh.draggable = false;
    stage.replaceChild(fresh, img);
    img = fresh;
    natW = natH = 0;
    var shown = target.href;
    var ready = function () {
      if (img !== fresh || !dialog.open) return;
      natW = img.naturalWidth || thumb.naturalWidth || 1200;
      natH = img.naturalHeight || thumb.naturalHeight || 800;
      layoutFit(false);
      img.classList.add("cc-lightbox__image--ready");
    };
    img.addEventListener("load", ready, { once: true });
    img.addEventListener("error", ready, { once: true });
    if (thumb.srcset) {
      img.sizes = "100vw";
      img.srcset = thumb.srcset;
    }
    img.src = shown;
    img.alt = thumb.alt || "";
    hint.textContent = matchMedia("(pointer: coarse)").matches
      ? "Pinch to zoom, drag to move, double-tap to zoom in or out."
      : "Scroll to zoom, drag to move, double-click to zoom in or out.";
    document.documentElement.classList.add("cc-lightbox-open");
    dialog.showModal();
    stage.focus({ preventScroll: true });
  }

  function close() {
    if (dialog && dialog.open) dialog.close();
  }

  // ---- Zoom and pan -------------------------------------------------------

  function stageSize() {
    return { w: stage.clientWidth, h: stage.clientHeight };
  }

  // Fits the picture to the screen; keepZoom keeps the current zoom after a resize.
  function layoutFit(keepZoom) {
    var size = stageSize();
    var availW = Math.max(1, size.w - 2 * PAD);
    var availH = Math.max(1, size.h - TOOLBAR - 2 * PAD);
    fitRatio = Math.min(availW / natW, availH / natH);
    fitW = natW * fitRatio;
    fitH = natH * fitRatio;
    // At least 4 times the fit, and far enough to see the picture at 4 times its own size
    maxScale = Math.max(4, 4 / fitRatio);
    if (!keepZoom) scale = 1;
    scale = Math.min(scale, maxScale);
    if (!keepZoom || scale === 1) {
      tx = (size.w - fitW * scale) / 2;
      ty = TOOLBAR / 2 + (size.h - fitH * scale) / 2;
    }
    apply();
  }

  function fit() {
    scale = 1;
    layoutFit(false);
  }

  // Zooms to newScale, keeping the point (px, py) of the stage in place.
  function zoomAt(newScale, px, py) {
    newScale = Math.min(maxScale, Math.max(1, newScale));
    tx = px - ((px - tx) * newScale) / scale;
    ty = py - ((py - ty) * newScale) / scale;
    scale = newScale;
    apply();
  }

  function zoomBy(factor) {
    var size = stageSize();
    zoomAt(scale * factor, size.w / 2, size.h / 2);
  }

  // Keeps the picture on the screen: centred when it is smaller than the
  // screen, otherwise no empty space on a side it could fill.
  function clamp() {
    var size = stageSize();
    var w = fitW * scale, h = fitH * scale;
    var top = TOOLBAR, height = size.h - TOOLBAR;
    if (w <= size.w) tx = (size.w - w) / 2;
    else tx = Math.min(0, Math.max(size.w - w, tx));
    if (h <= height) ty = top + (height - h) / 2;
    else ty = Math.min(top, Math.max(size.h - h, ty));
  }

  function apply() {
    clamp();
    var w = fitW * scale, h = fitH * scale;
    // Width and height instead of a scale transform, so SVG stays sharp
    img.style.width = w + "px";
    img.style.height = h + "px";
    img.style.transform = "translate(" + tx + "px, " + ty + "px)";
    if (img.srcset) img.sizes = Math.ceil(w) + "px";
    dialog.classList.toggle("cc-lightbox--zoomed", scale > 1.001);
  }

  function toggleZoom(px, py) {
    if (scale > 1.001) fit();
    else zoomAt(Math.max(2.5, 1 / fitRatio), px, py);
  }

  // ---- Input --------------------------------------------------------------

  function point(event) {
    var box = stage.getBoundingClientRect();
    return { x: event.clientX - box.left, y: event.clientY - box.top };
  }

  // Whether a point of the stage is on the picture. Pointer capture makes the
  // stage the target of every pointer event, so the target cannot tell.
  function onPicture(p) {
    return p.x >= tx && p.x <= tx + fitW * scale && p.y >= ty && p.y <= ty + fitH * scale;
  }

  function onWheel(event) {
    event.preventDefault();
    var delta = event.deltaY * (event.deltaMode === 1 ? 40 : event.deltaMode === 2 ? 800 : 1);
    var p = point(event);
    zoomAt(scale * Math.exp(-delta * (event.ctrlKey ? 0.01 : 0.002)), p.x, p.y);
  }

  function startGesture() {
    var list = Array.from(pointers.values());
    if (list.length === 1) {
      gesture = { kind: "pan", start: list[0], tx: tx, ty: ty, moved: gesture ? gesture.moved : false };
    } else if (list.length >= 2) {
      var a = list[0], b = list[1];
      gesture = {
        kind: "pinch",
        dist: Math.hypot(a.x - b.x, a.y - b.y) || 1,
        mid: { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 },
        scale: scale, tx: tx, ty: ty, moved: true,
      };
    } else {
      gesture = null;
    }
  }

  function onPointerDown(event) {
    if (event.button !== 0) return;
    try {
      stage.setPointerCapture(event.pointerId);
    } catch (e) {
      // not a live pointer; the stage still gets its events
    }
    pointers.set(event.pointerId, point(event));
    if (pointers.size === 1) gesture = null;
    startGesture();
    hint.classList.add("cc-lightbox__hint--hidden");
  }

  function onPointerMove(event) {
    if (!pointers.has(event.pointerId) || !gesture) return;
    pointers.set(event.pointerId, point(event));
    var list = Array.from(pointers.values());
    if (gesture.kind === "pan" && list.length === 1) {
      var dx = list[0].x - gesture.start.x, dy = list[0].y - gesture.start.y;
      if (Math.abs(dx) + Math.abs(dy) > 6) gesture.moved = true;
      if (!gesture.moved) return;
      tx = gesture.tx + dx;
      ty = gesture.ty + dy;
      apply();
    } else if (gesture.kind === "pinch" && list.length >= 2) {
      var a = list[0], b = list[1];
      var mid = { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 };
      var s = Math.min(maxScale, Math.max(1, (gesture.scale * Math.hypot(a.x - b.x, a.y - b.y)) / gesture.dist));
      tx = mid.x - ((gesture.mid.x - gesture.tx) * s) / gesture.scale;
      ty = mid.y - ((gesture.mid.y - gesture.ty) * s) / gesture.scale;
      scale = s;
      apply();
    }
  }

  function onPointerUp(event) {
    if (!pointers.has(event.pointerId)) return;
    var p = point(event);
    var wasTap = gesture && !gesture.moved && pointers.size === 1;
    pointers.delete(event.pointerId);
    if (pointers.size > 0) {
      startGesture(); // a finger is still down: go on moving with it
      return;
    }
    gesture = null;
    if (!wasTap) return;

    var now = Date.now();
    var double = now - lastTap.time < 320 && Math.hypot(p.x - lastTap.x, p.y - lastTap.y) < 30;
    lastTap = { time: double ? 0 : now, x: p.x, y: p.y };
    if (double) toggleZoom(p.x, p.y);
    else if (!onPicture(p)) close(); // a click beside the picture
  }

  function onKey(event) {
    if (event.key === "+" || event.key === "=") zoomBy(1.5);
    else if (event.key === "-" || event.key === "_") zoomBy(1 / 1.5);
    else if (event.key === "0") fit();
    else return;
    event.preventDefault();
  }

  // ---- Clicks on the page -------------------------------------------------

  document.addEventListener("click", function (event) {
    if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    if (typeof HTMLDialogElement !== "function") return;
    var target = zoomTarget(event.target.closest && event.target.closest("img"));
    if (!target) return;
    event.preventDefault();
    open(target);
  });

  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", markZoomable);
  else markZoomable();
  window.addEventListener("load", markZoomable); // sizes are known once images have loaded
})();
