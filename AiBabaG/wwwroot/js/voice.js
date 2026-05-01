// AI Baba — voice.js
// Wraps the browser's SpeechSynthesis (TTS) and SpeechRecognition (STT) APIs
// to give AI Baba an "old guru" voice and let users talk back via mic.

(function () {
  const synth = window.speechSynthesis;
  if (!synth) {
    window.AIBABA_VOICE = { speak: () => {}, stop: () => {}, isSupported: false, listen: null };
    return;
  }

  let cachedVoices = [];
  function loadVoices() {
    cachedVoices = synth.getVoices() || [];
  }
  loadVoices();
  if (typeof speechSynthesis !== "undefined") {
    speechSynthesis.onvoiceschanged = loadVoices;
  }

  function pickBabaVoice() {
    const voices = cachedVoices.length ? cachedVoices : synth.getVoices();
    if (!voices || !voices.length) return null;

    const score = v => {
      let s = 0;
      const lang = (v.lang || "").toLowerCase();
      const name = (v.name || "").toLowerCase();
      if (lang.startsWith("en-in") || lang === "hi-in") s += 100;
      else if (lang.startsWith("en-gb")) s += 60;
      else if (lang.startsWith("en")) s += 30;
      if (/india|hindi|ravi|veena|lekha|sangeeta/.test(name)) s += 50;
      if (/google/.test(name)) s += 10;
      if (/male|man|deep|david|daniel/.test(name)) s += 20;
      if (/female|woman/.test(name)) s -= 5;
      return s;
    };

    const sorted = [...voices].sort((a, b) => score(b) - score(a));
    return sorted[0] || voices[0];
  }

  function speak(text, opts = {}) {
    if (!text || !synth) return;
    try { synth.cancel(); } catch {}
    const u = new SpeechSynthesisUtterance(String(text).trim().slice(0, 600));
    const v = pickBabaVoice();
    if (v) u.voice = v;
    u.rate = opts.rate ?? 0.92;     // a touch slower → guru cadence
    u.pitch = opts.pitch ?? 0.85;   // lower pitch → "old baba" feel
    u.volume = 1;
    synth.speak(u);
  }

  function stop() {
    try { synth.cancel(); } catch {}
  }

  function chunkSpeak(parts, gapMs = 250) {
    if (!Array.isArray(parts)) parts = [parts];
    parts = parts.map(p => String(p || "").trim()).filter(Boolean);
    if (!parts.length) return;
    try { synth.cancel(); } catch {}
    parts.forEach((p, i) => {
      const u = new SpeechSynthesisUtterance(p);
      const v = pickBabaVoice();
      if (v) u.voice = v;
      u.rate = 0.92;
      u.pitch = 0.85;
      // Tiny pause between chunks via empty utterance
      if (i > 0) {
        const pause = new SpeechSynthesisUtterance(" ");
        pause.rate = 1;
        synth.speak(pause);
      }
      synth.speak(u);
    });
  }

  // Speech recognition (best-effort; not all browsers support it).
  const SR = window.SpeechRecognition || window.webkitSpeechRecognition;

  function listen(onResult, onEnd) {
    if (!SR) {
      alert("Voice input isn't supported in this browser. Try Chrome / Edge.");
      return null;
    }
    const r = new SR();
    r.lang = "en-IN";
    r.interimResults = false;
    r.maxAlternatives = 1;
    r.continuous = false;
    r.onresult = ev => {
      const transcript = Array.from(ev.results)
        .map(res => res[0].transcript).join(" ").trim();
      if (transcript && onResult) onResult(transcript);
    };
    r.onend = () => onEnd && onEnd();
    r.onerror = () => onEnd && onEnd();
    try { r.start(); } catch { onEnd && onEnd(); return null; }
    return r;
  }

  window.AIBABA_VOICE = { speak, stop, chunkSpeak, listen, isSupported: true };

  // --- Wire up dashboard buttons ---
  document.addEventListener("DOMContentLoaded", function () {
    const readAll = document.getElementById("readAllBtn");
    const stopBtn = document.getElementById("stopSpeakBtn");

    if (readAll) {
      readAll.addEventListener("click", function () {
        const cards = document.querySelectorAll("[data-speak]");
        const parts = [];
        const greet = (window.AIBABA && window.AIBABA.name)
          ? `Pranam ${window.AIBABA.name} ji. Today's reading from AI Baba.`
          : "Today's reading from AI Baba.";
        parts.push(greet);
        cards.forEach(el => {
          const t = el.getAttribute("data-speak");
          if (t && t.trim()) parts.push(t.trim());
        });
        parts.push("That's all for today, beta. Tomorrow Baba will read fresh stars for you.");
        chunkSpeak(parts);
      });
    }

    if (stopBtn) stopBtn.addEventListener("click", stop);

    document.querySelectorAll(".speak-btn").forEach(btn => {
      btn.addEventListener("click", function (e) {
        e.preventDefault();
        e.stopPropagation();
        const card = btn.closest("[data-speak]");
        if (card) speak(card.getAttribute("data-speak"));
      });
    });
  });
})();
