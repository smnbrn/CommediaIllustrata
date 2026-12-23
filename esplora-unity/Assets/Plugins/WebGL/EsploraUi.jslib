// Ponte verso la pagina: Unity manda lo stato (JSON) all'interfaccia HTML di esplora/index.html.
mergeInto(LibraryManager.library, {
  EsploraUiAggiorna: function (json) {
    if (typeof window !== "undefined" && window.esploraUi) window.esploraUi(UTF8ToString(json));
  },
  // nomi dei luoghi da scrivere sopra la scena, a ogni fotogramma in cui cambiano
  EsploraEtichette: function (json) {
    if (typeof window !== "undefined" && window.esploraEtichette) window.esploraEtichette(UTF8ToString(json));
  },
  // quota dei punti dello schermo da disegnare, sui dispositivi lenti
  EsploraRisoluzione: function (quanto) {
    if (typeof window !== "undefined" && window.esploraRisoluzione) window.esploraRisoluzione(quanto);
  }
});
