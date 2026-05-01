// AI Baba — chat.js (auth-aware + voice in/out)
(function () {
  var cfg = window.AIBABA;
  if (!cfg) return;

  var form = document.getElementById('chatForm');
  var input = document.getElementById('chatInput');
  var sendBtn = document.getElementById('chatSend');
  var messages = document.getElementById('messages');
  var suggestions = document.querySelectorAll('.chat-suggestions button');
  var shareBtn = document.getElementById('shareBtn');
  var micBtn = document.getElementById('micBtn');
  var autoSpeak = document.getElementById('autoSpeak');

  if (!form || !messages) return;

  function scrollToBottom() { messages.scrollTop = messages.scrollHeight; }
  scrollToBottom();

  function append(role, text, opts) {
    opts = opts || {};
    var wrap = document.createElement('div');
    wrap.className = 'msg ' + role + (opts.thinking ? ' thinking' : '');
    var bubble = document.createElement('div');
    bubble.className = 'bubble';
    bubble.textContent = text;
    wrap.appendChild(bubble);
    messages.appendChild(wrap);
    scrollToBottom();
    return wrap;
  }

  function setBusy(busy) {
    sendBtn.disabled = busy;
    input.disabled = busy;
    if (micBtn) micBtn.disabled = busy;
    sendBtn.querySelector('.send-text').textContent = busy ? '…' : 'Send';
  }

  function maybeSpeak(text) {
    if (!autoSpeak || !autoSpeak.checked) return;
    if (window.AIBABA_VOICE && window.AIBABA_VOICE.isSupported) {
      window.AIBABA_VOICE.speak(text);
    }
  }

  async function send(message) {
    if (!message || !message.trim()) return;
    if (window.AIBABA_VOICE) window.AIBABA_VOICE.stop();
    append('user', message);
    input.value = '';
    setBusy(true);

    var thinking = append('baba', 'Baba is consulting the stars', { thinking: true });

    try {
      var fd = new FormData();
      fd.append('Message', message);
      fd.append('__RequestVerificationToken', cfg.antiForgery);

      var resp = await fetch('/Chat/send', { method: 'POST', body: fd, credentials: 'same-origin' });
      if (!resp.ok) throw new Error('HTTP ' + resp.status);
      var data = await resp.json();

      thinking.remove();
      var reply = data.reply || '🪔 Baba whispered something the stars swallowed.';
      append('baba', reply);
      maybeSpeak(reply);
    } catch (err) {
      thinking.remove();
      var err1 = '🪔 Baba lost cosmic signal. Try again, beta.';
      append('baba', err1);
      console.error(err);
    } finally {
      setBusy(false);
      input.focus();
    }
  }

  form.addEventListener('submit', function (e) {
    e.preventDefault();
    send(input.value);
  });

  suggestions.forEach(function (b) {
    b.addEventListener('click', function () {
      var q = b.getAttribute('data-q');
      input.value = q;
      send(q);
    });
  });

  // Mic / push-to-talk
  if (micBtn) {
    var listening = false;
    micBtn.addEventListener('click', function () {
      if (!window.AIBABA_VOICE || !window.AIBABA_VOICE.listen) {
        alert("Voice input isn't supported in this browser. Try Chrome or Edge.");
        return;
      }
      if (listening) return;
      listening = true;
      micBtn.classList.add('listening');
      window.AIBABA_VOICE.listen(
        function (text) {
          input.value = text;
          send(text);
        },
        function () {
          listening = false;
          micBtn.classList.remove('listening');
        }
      );
    });
  }

  if (shareBtn) {
    shareBtn.addEventListener('click', async function () {
      var summary =
        '🔮 AI Baba read my stars on aibabag.com\n' +
        'I am a ' + cfg.zodiac + '. Try yours: https://aibabag.com';
      try {
        if (navigator.share) {
          await navigator.share({ title: 'AI Baba', text: summary, url: 'https://aibabag.com' });
        } else {
          await navigator.clipboard.writeText(summary);
          window.AiBabaUI && window.AiBabaUI.toast('Copied to clipboard 📋');
        }
      } catch (e) { /* user cancelled */ }
    });
  }
})();
