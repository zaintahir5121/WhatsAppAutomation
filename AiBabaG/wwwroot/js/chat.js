// AI Baba — chat.js
// Handles the conversational chat with the crystal ball.

(function () {
  var cfg = window.AIBABA;
  if (!cfg) return;

  var form = document.getElementById('chatForm');
  var input = document.getElementById('chatInput');
  var sendBtn = document.getElementById('chatSend');
  var messages = document.getElementById('messages');
  var suggestions = document.querySelectorAll('.chat-suggestions button');
  var shareBtn = document.getElementById('shareBtn');

  if (!form || !messages) return;

  function scrollToBottom() {
    messages.scrollTop = messages.scrollHeight;
  }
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
    sendBtn.querySelector('.send-text').textContent = busy ? '…' : 'Send';
  }

  async function send(message) {
    if (!message || !message.trim()) return;
    append('user', message);
    input.value = '';
    setBusy(true);

    var thinking = append('baba', 'Baba is consulting the stars', { thinking: true });

    try {
      var fd = new FormData();
      fd.append('UserProfileId', cfg.userId);
      fd.append('Message', message);
      fd.append('__RequestVerificationToken', cfg.antiForgery);

      var resp = await fetch('/Chat/send', { method: 'POST', body: fd });
      if (!resp.ok) throw new Error('HTTP ' + resp.status);
      var data = await resp.json();

      thinking.remove();
      append('baba', data.reply || '🪔 Baba whispered something the stars swallowed.');
    } catch (err) {
      thinking.remove();
      append('baba', '🪔 Baba lost cosmic signal. Try again, beta.');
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
