mergeInto(LibraryManager.library, {
  // "Quit Game" returns to the game's website.
  LoopLeavePage: function () {
    window.location.href = '../';
  },
  LoopIsFullscreen: function () {
    return (document.fullscreenElement || document.webkitFullscreenElement) ? 1 : 0;
  },
  // The click that led here still counts as a user action, so the browser allows this.
  LoopSetFullscreen: function (on) {
    var canvas = Module['canvas'];
    var act = on ? (canvas.requestFullscreen || canvas.webkitRequestFullscreen)
                 : (document.exitFullscreen || document.webkitExitFullscreen);
    if (!act) return;
    var done = act.call(on ? canvas : document);
    if (done && done.catch) done.catch(function (error) { console.warn('Fullscreen: ' + error.message); });
  }
});
